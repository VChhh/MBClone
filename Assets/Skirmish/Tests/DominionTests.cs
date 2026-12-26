using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        void Fight(Action<BattlePlan> setup)
        {
            setup(game.Plan);
            game.Begin(false);
        }

        [UnityTest]
        public IEnumerator EnemyArmiesFollowACommander()
        {
            foreach(var (foes,stance) in new[]{(new Roster(12,3),Stance.Line),(new Roster(8,8),Stance.Hold),(new Roster(8,2,5),Stance.Flank)})
            {
                Fight(p=>{p.friends=new Roster(20,4);p.enemies=foes;});
                Assert.IsTrue(game.Commanded);
                Assert.AreEqual(stance,game.Stance);
                Tick(120);
                Assert.AreEqual(Phase.Fighting,game.State);
                for(int i=0;i<45 && game.Stance!=Stance.Press;i++){Tick(60);game.Player.Heal(200);}
                Assert.AreEqual(Stance.Press,game.Stance,stance+" ends in an attack");
                yield return Reload();
            }
            // Heavy losses make it fall back once, and a hopeless rest withdraws.
            Fight(p=>{p.friends=new Roster(20,0);p.enemies=new Roster(12,0);});
            for(int i=0;i<30 && game.Stance!=Stance.Press;i++) Tick(60);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).Take(8).ToArray()) game.Damage(game.Player,u,9999);
            Tick(40);
            Assert.AreEqual(Stance.Regroup,game.Stance);
            for(int i=0;i<30 && game.Stance!=Stance.Withdraw && game.Playing;i++) Tick(30);
            Assert.IsTrue(game.Stance==Stance.Withdraw || !game.Playing);
            yield return Reload();
            Fight(p=>p.enemies=new Roster(4,2));
            Assert.IsFalse(game.Commanded,"Small bands simply attack");
        }

        [UnityTest]
        public IEnumerator WaterWeatherAndNightChangeTheFight()
        {
            Fight(p=>{p.region=Region.Ford;p.weather=Weather.Snow;});
            var f=game.Field;
            Assert.IsTrue(f.Wading(f.Point(9,0)));
            Assert.IsFalse(f.Wading(f.Point(0,0)),"The bridge is dry");
            Assert.AreEqual(.54f,f.Footing(f.Point(9,0)),.001f);
            Assert.AreEqual(.9f,f.Footing(f.Point(9,9)),.001f);
            float clear=game.Sight;
            game.Plan.weather=Weather.Fog;Assert.Less(game.Sight,clear);
            game.Plan.weather=Weather.Clear;game.Plan.hour=Hour.Night;Assert.Less(game.Sight,clear);
            foreach(Region region in Enum.GetValues(typeof(Region)))
                foreach(var goal in new[]{Goal.Rout,Goal.Siege,Goal.Hold,Goal.Control})
                {
                    yield return Reload();
                    Fight(p=>{p.region=region;p.goal=goal;p.weather=(Weather)((int)region%4);p.hour=(Hour)((int)goal%4);p.friends=new Roster(12,4,2,1);p.enemies=new Roster(12,4,2,1);});
                    Assert.IsTrue(game.Units.Where(u=>u!=game.Player && !u.Perched).All(u=>!game.Field.Blocked(u.Chest,u.Chest+Vector3.forward*.05f,.1f)),$"Nobody starts inside a wall at {region} {goal}");
                    Tick(60);
                }
        }

        [UnityTest]
        public IEnumerator ArrowsAndWeaponsCanBePickedUp()
        {
            Fight(p=>{p.enemies=new Roster(1,1);p.friends=new Roster(0,0);});
            var archer=game.Units.First(u=>u.Job==Role.Archer);
            var foot=game.Units.First(u=>u.Team==Company.Raider && u.Job==Role.Infantry);
            var kit=foot.Gear.Copy();kit.weapon=Weapon.Axe;
            foot.Equip(kit,game.Arsenal,House.Thorn);
            game.Horse.Root.position=game.Field.Point(-20,-10);
            game.Damage(game.Player,foot,9999);
            Assert.AreEqual(1,game.Drops.Count);
            var axe=game.Drops[0];
            game.Player.Teleport(axe.At,0);
            Physics.SyncTransforms();
            Tick(1);
            StringAssert.Contains("axe",game.Handy);
            game.Controls.Mount=true;Tick(1);
            Assert.AreEqual(Weapon.Axe,game.Player.Gear.weapon);
            Assert.AreEqual(1,game.Drops.Count,"The old weapon stays on the ground");
            Assert.AreEqual(Weapon.Sword,game.Drops[0].Arm);

            game.Controls.Bow=true;Tick(1);
            int ammo=game.Ammo;
            for(int i=0;i<2;i++){Tick(60);game.Controls.Attack=true;Tick(1);}
            Assert.Less(game.Ammo,ammo);
            int left=game.Ammo;
            game.Damage(game.Player,archer,9999);
            var arrows=game.Drops.First(d=>d.Arrows==5);
            game.Player.Teleport(arrows.At,0);
            Physics.SyncTransforms();
            Tick(1);
            Assert.AreEqual(ammo,game.Ammo,"The quiver never holds more than it started with");
            Assert.Greater(game.Ammo,left);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KeepsCanBeStormedWithoutEngines()
        {
            Fight(p=>{p.goal=Goal.Siege;p.engines=Engines.None;p.friends=new Roster(12,0);p.enemies=new Roster(2,0);});
            Assert.IsNull(game.Ram);
            Assert.IsNull(game.Engine);
            bool climbed=false;
            for(int i=0;i<120 && game.Playing && game.Field.GateHP>0;i++)
            {
                Tick(60);game.Player.Heal(200);
                climbed|=game.Units.Any(u=>u.Climbing);
            }
            Assert.IsTrue(climbed);
            Assert.AreEqual(0,game.Field.GateHP,"The gate is opened from inside");
            yield return Reload();
            Fight(p=>{p.goal=Goal.Siege;p.gate=1.3f;p.friends=new Roster(3,0);});
            Assert.AreEqual(Mathf.RoundToInt(Battlefield.GateMax*1.3f),game.Field.GateHP);
        }

        [UnityTest]
        public IEnumerator DifficultyChangesDamageToTheCaptain()
        {
            var taken=new int[2];
            for(int k=0;k<2;k++)
            {
                Fight(p=>{p.harm=k==0?.6f:1.25f;p.enemies=new Roster(1,0);p.friends=new Roster(0,0);});
                game.Damage(game.Units.First(u=>u.Team==Company.Raider),game.Player,60);
                taken[k]=game.Player.MaxHealth-game.Player.Health;
                yield return Reload();
            }
            Assert.Less(taken[0]*1.5f,taken[1]);
        }

        [UnityTest]
        public IEnumerator NewCampaignsAskWhoYouAre()
        {
            Press("Campaign");
            yield return null;
            Assert.IsNotNull(GameObject.Find("New campaign"));
            GameObject.Find("Name").GetComponent<UnityEngine.UI.InputField>().text="Aldis";
            var before=game.World.past;
            Press(before.ToString());
            Assert.AreNotEqual(before,game.World.past);
            Press("Begin");
            yield return null;
            Assert.IsNotNull(GameObject.Find("The Marches"));
            Assert.AreEqual("Aldis",game.World.captain);
            StringAssert.Contains("Aldis",game.Preview(1));
            foreach(string page in new[]{"Company","People","Market","Captain","Pack","Council","Holdings","Marches"}){Press(page);yield return null;}
            Press("Slot 1");
            yield return null;
            Press("Start over");Press("Really?");
            yield return null;
            Assert.IsNotNull(GameObject.Find("New campaign"));
            Assert.AreEqual("Captain",game.World.captain);
        }

        [UnityTest]
        public IEnumerator TheGameCanBeShownInAnotherLanguage()
        {
            int language=Options.Language;float size=Options.Text;
            string keys=PlayerPrefs.GetString(Options.Profile+"Keys","");
            // Every new scene chooses the language again, which clears the list, so collect it before each one.
            var missing=new SortedSet<string>();
            IEnumerator Fresh(){missing.UnionWith(Words.Missing);yield return Reload();}
            try
            {
                Options.Language=1;Options.Text=1.2f;
                yield return Reload();
                Assert.IsTrue(Words.On);
                Assert.AreNotEqual("Campaign",GameObject.Find("Campaign").GetComponentInChildren<Caption>().text);
                Assert.AreEqual(Words.Say("Saltmere"),Words.Say("Arrived at Saltmere.").Substring(2,Words.Say("Saltmere").Length));
                // Every screen, with the state that shows the most.
                void Open(params string[] names){foreach(string n in names) Press(n);}
                Open("Options","Controls","Done","Custom battle","Set formation","Use defaults","Camp");
                game.ChooseSlot(1);
                var w=game.World;
                Press("Campaign");Press("Begin");
                w.scout=w.marshal=true;w.renown=40;w.crowns=4000;w.captives=2;w.spouse=2;w.bounty[0]=20;
                for(int i=0;i<4;i++) w.Stow(new Item(i,i%3,(Grade)i));
                w.contracts.Add(new Contract{kind=Errand.Lair,giver=1,target=0,due=9,amount=1});
                w.contracts.Add(new Contract{kind=Errand.Rescue,giver=1,target=0,due=9,amount=1});
                w.Dispatch();
                foreach(string page in new[]{"Company","People","Market","Captain","Pack","Council","Holdings","Marches"}) Press(page);
                w.wounded.Add(new Patient{kind=0,tier=1,returns=w.day+2});
                Open("Company","Promotion tree   /   Infantry","Cavalry","Mages","Archers","Back","Field equipment",
                    "Item 1","Item 3","Empty","Spell 2","Infantry","Spell 1","Rank   /   ","Rank   /   ","Starbolt","Orin","Spell 2","Back","Captain","Weapon practice","Back","Market","Guild bank","Deposit","Take out","Borrow","Repay","Back","Price book","Back","Forge","Back");
                w.OpenShop(Shop.Weavery);w.feast=0;w.feastEnds=9;w.scout=false;w.grant[1]=0;
                Open("Market","Warehouse","Store","Collect","Make goods","Back","Council","Holdings","Clover","Marches","Company","Formation","Use defaults");
                w.here=5;w.Encamp();Press("Marches");w.sortie=true;Press("Marches");w.sortie=false;
                w.foe=3;Press("Marches");w.here=2;Press("Marches");w.foe=-1;w.prisoner=3;Press("Marches");w.prisoner=-1;w.ambush=9;Press("Marches");w.ambush=0;
                w.side=House.Free;w.renown=5;Open("Council","Holdings","Slot 1","Back","Camp");w.side=House.Tide;w.here=0;w.day=1;
                // The open map: every place, party and interruption, near and far.
                w.renown=140;w.here=4;w.peaceUntil=new[]{0,99,0};
                Press("Campaign");Open("Council","Swear to","Raise your","Really");
                Assert.AreEqual(House.Free,w.side,"The second press raises the banner");
                w.side=House.Tide;w.here=0;w.foe=w.prisoner=-1;w.ambush=0;w.sortie=false;
                w.healer=w.scout=w.warden=w.sage=true;
                for(int i=0;i<8;i++) w.explored[i]=1+i%2;
                for(int i=0;i<4;i++) w.bond[i]=i;
                foreach(var l in w.lords){l.held=0;l.men=20;l.seen=w.day;l.count=17;l.sx=l.x;l.sy=l.y;}
                w.bands.Add(new Band{x=-480,y=240,men=9});w.learned=Lesson.None;w.unguided=false;
                Open("Marches","Whole map","Eelbank","Halt","Help");
                foreach(string topic in new[]{"The map","The company","Raiders","Growing","Lords and","Taking","Ranks","Money"}) Press(topic);
                Open("Hide the first","Show the first","Back to the map","Close view","People","Sela","Tell me","Farewell","Orin","Farewell","Bram","Farewell","Vey","Farewell");
                w.quietUntil=99;w.bands.Clear();w.MarchTo(new Vector2(-300,-30));w.March(3);
                w.lords[4].At=w.Spot;Press("Marches");
                foreach(string page in new[]{"Company","People","Market","Captain","Pack","Council","Holdings","Marches"}) Press(page);
                w.Stop();
                w.foe=4;Press("Marches");w.foe=-1;w.ambush=9;w.hunted=true;Press("Marches");w.duty=1;Press("Marches");
                w.duty=-1;w.hunted=false;w.ambush=0;w.afield=false;w.here=0;w.day=1;w.bounty=new int[4];
                for(int i=0;i<9;i++){w.greet=Marches.LordBase+i;Hud.Chart();Press("Farewell");}
                for(int i=0;i<8;i++){w.greet=Marches.MarkBase+i;Hud.Chart();Press("Farewell");}
                foreach(var l in w.lords) l.at=5;
                foreach(int site in new[]{0,2,3,5,6}){w.here=site;w.peaceUntil=new[]{0,0,0};Press("Marches");w.peaceUntil=new[]{99,99,99};Press("Marches");}
                w.here=0;w.peaceUntil=new[]{0,0,0};
                Press("Camp");
                game.Visit();Tick(1);
                yield return null;
                foreach(string spot in new[]{"Smith","Tournament"})
                {
                    game.Player.transform.position=game.Spots.First(s=>s.Label==spot).At+Vector3.up*.04f;
                    Physics.SyncTransforms();
                    game.Controls.Mount=true;Tick(1);
                    yield return null;
                    Press("Leave");
                }
                foreach(var p in game.Folk) Words.Say(p.Name);
                foreach(var s in game.Spots) Words.Say(s.Label);
                game.TogglePause();
                yield return Fresh();
                foreach(var goal in new[]{Goal.Rout,Goal.Siege,Goal.Hold,Goal.Control,Goal.Defend,Goal.Duel})
                {
                    Fight(p=>{p.goal=goal;p.waves=goal==Goal.Rout?1:0;});
                    game.Controls.Tactics=true;Tick(1);
                    yield return null;
                    foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).Take(1).ToArray()) game.Damage(game.Player,u,9999);
                    Words.Say(game.Mission);
                    game.TogglePause();game.TogglePause();
                    game.Damage(game.Units.Last(),game.Player,9999);Tick(1);
                    yield return null;
                    if(goal!=Goal.Duel)
                    {
                        Tick(200);
                        yield return null;
                        game.TogglePause();game.TogglePause();
                        foreach(var u in game.Units.Where(u=>u.Team==Company.Guard).ToArray()) game.Damage(game.Units.Last(),u,9999);
                        Tick(1);
                    }
                    Assert.IsTrue(game.Finished);
                    yield return Fresh();
                }
                game.Learn();
                var lesson=typeof(Skirmish).GetField("lesson",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                for(int i=0;i<Skirmish.LessonCount;i++){lesson.SetValue(game,i);Words.Say(game.Lesson);}
                StringAssert.Contains("[",Words.Say(game.Lesson));
                missing.UnionWith(Words.Missing);
                File.WriteAllLines(Path.Combine(Application.temporaryCachePath,"briar-missing-screens.txt"),missing);
                Assert.IsEmpty(missing,string.Join("\n",missing.Take(150)));
                yield return Fresh();
                Press("Options");Press("Controls");
                yield return null;
                Assert.AreEqual(37,game.Controls.Binds.Count);
                Assert.IsTrue(game.Controls.Binds.Any(b=>b.Id=="Salvo"));
                Assert.IsTrue(game.Controls.Binds.Any(b=>b.Id=="RideThrough"));
                var charge=game.Controls.Binds.First(b=>b.Id=="Order0");
                game.Controls.Assign(charge,"<Keyboard>/y");
                Assert.AreEqual("Y",game.Controls.Name("Order0"));
            }
            finally
            {
                Options.Language=language;Options.Text=size;
                Words.Choose(language);
                PlayerPrefs.SetString(Options.Profile+"Keys",keys);
            }
        }
    }

    public sealed class DominionTests
    {
        static void Rest(Marches w,int days)
        {
            for(int i=0;i<days;i++)
            {
                w.foe=-1;w.ambush=0;w.sortie=false;w.quietUntil=w.day+9;w.cargo[0]=9;w.crowns=Mathf.Max(w.crowns,500);
                w.Travel(w.here);
            }
        }
        static void Say(Marches w,int who,string start)
        {
            var reply=w.Converse(who).Replies.FirstOrDefault(r=>r.text.StartsWith(start));
            Assert.IsNotNull(reply.act,"No reply "+start);
            reply.act();
        }

        [Test]
        public void OldLoopholesAreClosed()
        {
            var w=new Marches{crowns=9000};
            int prosperity=w.Site.prosperity;
            for(int i=0;i<30;i++) w.Fortify();
            Assert.AreEqual(prosperity,w.Site.prosperity,"Defenders do not create income");
            Assert.LessOrEqual(w.Site.troops,w.Quarters(0)+12);

            int first=w.TruceCost(House.Thorn);
            w.Diplomacy(House.Thorn);w.Diplomacy(House.Thorn);
            Assert.Greater(w.TruceCost(House.Thorn),first,"Repeated truces cost more");

            w.cargo[2]=5;
            Say(w,Marches.LordBase+2,"A gift");
            Assert.IsFalse(w.Converse(Marches.LordBase+2).Replies.Any(r=>r.text.StartsWith("A gift")),"One gift at a time");
            w.lords[2].favor=60;
            Say(w,Marches.LordBase+2,"Marry me");
            Assert.AreEqual(-1,w.spouse,"Marriage takes more than silk");
        }

        [Test]
        public void OriginsAndDifficultyShapeACampaign()
        {
            int foes=0;
            foreach(var trial in new[]{Temper.Recruit,Temper.Veteran,Temper.Elite})
            {
                var w=new Marches{trial=trial,level=3};
                var plan=new BattlePlan();
                Assert.IsTrue(w.Plan(Operation.Patrol,plan));
                Assert.Greater(plan.enemies.Total,foes);
                foes=plan.enemies.Total;
                Assert.AreEqual(trial,plan.difficulty);
                Assert.AreEqual(w.Harm,plan.harm);
            }
            foreach(Past past in Enum.GetValues(typeof(Past)))
            {
                var w=new Marches{past=past,captain="   A name that is far too long   "};
                Assert.IsTrue(w.Fresh);
                w.Begin();w.Begin();
                Assert.IsFalse(w.Fresh);
                Assert.LessOrEqual(w.captain.Length,16);
                if(past==Past.Merchant) Assert.AreEqual(360,w.crowns,"The bonus is given once");
            }
        }

        [Test]
        public void EveryKindOfContractCanBeFinished()
        {
            var plan=new BattlePlan();
            var none=new Roster(0,0);
            Contract Take(Marches w,Errand kind,int target,int giver=0)
            {
                var c=new Contract{kind=kind,giver=giver,target=target,amount=1,due=99,reward=50};
                w.contracts.Add(c);return c;
            }
            var w=new Marches{crowns=900};
            Take(w,Errand.Escort,1);
            w.quietUntil=99;
            w.Travel(1);
            if(w.ambush>0)
            {
                Assert.IsNotEmpty(w.contracts);
                w.Travel(0);Assert.AreEqual(1,w.here,"Raiders bar the road");
                Assert.IsTrue(w.Plan(Operation.Ambush,plan));
                w.Finish(Operation.Ambush,true,3,0,none);
            }
            Assert.IsEmpty(w.contracts,"The wagon arrived");

            foreach(var (kind,op,most) in new[]{(Errand.Lair,Operation.Lair,8),(Errand.Rescue,Operation.Rescue,4),(Errand.Fugitive,Operation.Manhunt,3)})
            {
                w=new Marches{here=3,troops=new Roster(20,5,3,1)};
                Assert.IsFalse(w.Plan(op,plan),"Needs a contract");
                var c=Take(w,kind,3,1);
                Assert.IsTrue(w.Plan(op,plan));
                Assert.AreEqual(most,plan.friends.Total);
                Assert.AreEqual(Hour.Night,plan.hour);
                w.Finish(op,true,3,0,none);
                Assert.IsTrue(c.done);
                Assert.AreEqual(1,w.Lead(c));
                Say(w,1,"The fighting is done");
                Assert.IsEmpty(w.contracts);
            }

            w=new Marches();
            Take(w,Errand.Letter,1,Marches.LordBase);
            Say(w,Marches.LordBase+1,"I carry a letter");
            Assert.AreEqual(1,w.lords[0].deeds);
            var hunt=Take(w,Errand.Rival,3,Marches.LordBase);
            w.foe=3;
            w.Finish(Operation.Meet,true,5,0,none);
            Assert.IsTrue(hunt.done);

            // Work without a battle: teaching, looking and asking for money.
            w=new Marches{here=9,quietUntil=99,crowns=900};
            var lessons=Take(w,Errand.Train,9,9);lessons.item=0;
            int guards=w.Site.troops;
            for(int i=0;i<3;i++){w.ambush=0;w.foe=-1;w.cargo[0]=20;Assert.IsFalse(lessons.done);w.Rest();}
            Assert.IsTrue(lessons.done);Assert.Greater(w.Site.troops,guards);
            w=new Marches{here=9,quietUntil=99};
            foreach(var l in w.lords){l.men=0;l.held=99;}
            w.bands.Clear();w.travelers.Clear();
            var look=Take(w,Errand.Scout,2,0);
            w.Travel(2);
            Assert.IsTrue(look.done);
            w=new Marches();
            var debt=Take(w,Errand.Debt,1,Marches.LordBase);
            w.lords[1].favor=-30;Say(w,Marches.LordBase+1,"Maren would");
            Assert.IsFalse(debt.done);

            var kinds=new System.Collections.Generic.HashSet<Errand>();
            w=new Marches();
            for(w.day=1;w.day<60;w.day++)
            {
                for(int s=0;s<Marches.Sites;s++) kinds.Add(w.Offer(s).kind);
                for(int l=0;l<w.lords.Length;l++){var c=w.Task(l);kinds.Add(c.kind);Assert.IsNotEmpty(w.Describe(c));}
            }
            Assert.AreEqual(Enum.GetValues(typeof(Errand)).Length,kinds.Count);
        }

        [Test]
        public void KeepsCanBeStarvedOut()
        {
            var w=new Marches{here=5,troops=new Roster(24,6,2,1),crowns=900};
            foreach(var l in w.lords) l.at=l.house==House.Tide?0:7;
            w.cargo[3]=5;
            w.Encamp();
            Assert.IsTrue(w.Besieging);
            Assert.AreEqual(Engines.None,w.Siegeworks);
            w.Make(Engines.Ram);
            int men=w.Site.troops;
            bool sortie=false;
            for(int i=0;i<14 && !w.WouldYield;i++)
            {
                w.foe=-1;w.quietUntil=99;w.cargo[0]=9;w.crowns=900;
                foreach(var l in w.lords) l.at=l.house==House.Tide?0:7;
                w.Travel(5);
                if(!w.sortie) continue;
                sortie=true;
                var plan=new BattlePlan();
                Assert.IsFalse(w.Plan(Operation.Claim,plan),"First the sally");
                Assert.IsTrue(w.Plan(Operation.Sortie,plan));
                Assert.AreEqual(Goal.Rout,plan.goal);
                w.Finish(Operation.Sortie,true,4,0,new Roster(0,0));
            }
            Debug.Log($"## siege day {w.campDays} garrison {men} to {w.Site.troops} sortie {sortie}");
            Assert.AreEqual(Engines.Ram,w.Siegeworks);
            Assert.Less(w.Site.troops,men);
            Assert.IsTrue(w.WouldYield);
            w.Demand();
            Assert.AreEqual(House.Tide,w.places[5].owner);
            Assert.AreEqual(-1,w.camp);

            w=new Marches{here=2,foe=3};
            var sally=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Sally,sally));
            Assert.AreEqual(Goal.Rout,sally.goal);
            Assert.IsTrue(w.Plan(Operation.Meet,sally));
            Assert.AreEqual(Goal.Hold,sally.goal);
        }

        [Test]
        public void RulersGovernTheirLand()
        {
            var w=new Marches{crowns=3000,here=1,marshal=true,healer=true};
            w.Build(1,Works.Granary);
            int before=w.Yield(1);
            Rest(w,6);
            Assert.IsTrue(w.Built(1,Works.Granary));
            Assert.Greater(w.Yield(1),before);
            Assert.IsFalse(w.Fits(1,Works.Walls),"Only keeps have walls");

            w.Appoint(1);
            Assert.AreEqual(0,w.governor[1]);
            Assert.IsFalse(w.Fit(0),"A governor stays at home");
            w.Appoint(1);
            Assert.AreEqual(-1,w.governor[1]);

            int favor=w.lords[0].favor;
            w.Grant(1,0);
            Assert.AreEqual(favor+25,w.lords[0].favor);
            Assert.AreEqual(0,w.grant[1]);
            w.Grant(0,1);
            Assert.AreEqual(-1,w.grant[0],"The capital is not given away");

            w.lawDay=0;
            w.Decree(Law.Levy);
            Assert.IsTrue(w.Stands(Law.Levy));
            w.Decree(Law.Levy);
            Assert.IsTrue(w.Stands(Law.Levy),"Laws last a while");

            w.here=0;w.hostDay=0;w.cargo[(int)TradeGood.Wine]=2;w.crowns=500;
            favor=w.lords.Sum(l=>l.favor);
            w.Host();
            Assert.Greater(w.lords.Sum(l=>l.favor),favor);

            w.lords[0].favor=-30;
            Rest(w,7);
            Assert.AreNotEqual(House.Tide,w.lords[0].house,"Neglected lords rebel");
            Assert.AreNotEqual(House.Tide,w.places[1].owner,"and take their land along");
            Assert.AreEqual(-1,w.grant[1]);
        }

        [Test]
        public void TradeWorkshopsAndCaravansEarn()
        {
            var w=new Marches{crowns=2000};
            w.Site.stock=12;
            w.cargo[(int)TradeGood.Wine]=8;
            int price=w.Price((int)TradeGood.Wine);
            for(int i=0;i<8;i++) w.Trade((int)TradeGood.Wine,false);
            Assert.AreEqual(price-4,w.Price((int)TradeGood.Wine),"Selling a lot lowers the price");
            for(int g=0;g<Marches.Goods;g++)
            {
                int crowns=w.crowns;
                w.Trade(g,true);w.Trade(g,false);
                Assert.LessOrEqual(w.crowns,crowns,"No profit without a journey");
            }
            int income=w.Income;
            w.OpenShop(Shop.Weavery);
            Assert.Greater(w.Income,income);

            w.peaceUntil=new[]{0,99,99};
            w.Outfit();
            Assert.AreEqual(1,w.convoys.Count);
            int trips=0;
            for(int i=0;i<30;i++){Rest(w,1);trips+=w.news.Any(n=>n.StartsWith($"Day {w.day} ") && n.Contains("caravan reached"))?1:0;}
            Assert.Greater(trips,2);

            w=new Marches{captives=3};
            int men=w.troops[0];
            w.Enlist();
            Assert.AreEqual(men+1,w.troops[0]);
            w.Enlist();
            Assert.AreEqual(2,w.captives,"One a day without leadership");
        }

        [Test]
        public void SoundsComeFromTheirDirection()
        {
            Assert.Greater(CombatAudio.Pan(Vector3.zero,Quaternion.identity,Vector3.right*10),.7f);
            Assert.Less(CombatAudio.Pan(Vector3.zero,Quaternion.identity,Vector3.left*10),-.7f);
            Assert.AreEqual(0,CombatAudio.Pan(Vector3.zero,Quaternion.identity,Vector3.forward*10),.001f);
            Assert.AreEqual(0,CombatAudio.Pan(Vector3.zero,Quaternion.identity,Vector3.right*.5f),.001f);
            Assert.Less(CombatAudio.Pan(Vector3.zero,Quaternion.Euler(0,180,0),Vector3.right*10),-.7f);
        }
    }
}

namespace Briarwatch.Tests
{
    public sealed class LanguageTests
    {
        // "#2" or "@2" in a translation must exist in the English line, or a gap shows on screen.
        [Test]
        public void TranslationsOnlyUseWhatTheEnglishHas()
        {
            for(int language=1;language<Words.Languages.Length;language++)
            {
                string text=Resources.Load<TextAsset>("Languages/"+Words.Languages[language].code).text.Replace("\r","");
                var wrong=text.Substring(text.IndexOf("[phrases]")).Split('\n').Where(l=>l.Contains(" = ")).Where(l=>
                {
                    int at=l.IndexOf(" = ");
                    string english=l.Substring(0,at),other=l.Substring(at+3);
                    return english.Length>3 && System.Text.RegularExpressions.Regex.IsMatch(english,"\\d") ||
                        System.Text.RegularExpressions.Regex.Matches(other,"([#@])(\\d)").Cast<System.Text.RegularExpressions.Match>()
                            .Any(m=>m.Groups[2].Value[0]-'0'>english.Count(c=>c==m.Groups[1].Value[0]));
                });
                Assert.IsEmpty(wrong);
            }
        }

        // Plays random campaigns in every language and reports each phrase that is still English.
        [Test]
        public void EveryCampaignPhraseIsTranslated()
        {
            try
            {
                for(int language=1;language<Words.Languages.Length;language++)
                {
                    Words.Choose(language);
                    Assert.IsTrue(Words.On);
                    for(int seed=0;seed<40;seed++)
                    {
                        var rng=new System.Random(seed);
                        var w=new Marches{trial=(Temper)(seed%3),level=1+seed%8,healer=seed%2==0,scout=seed%3==0};
                        if(seed%4==3){w.unsworn=true;w.Begin(seed);}
                        for(int step=0;step<250;step++)
                        {
                            if(step%40==0){w.crowns+=400;w.renown+=8;w.cargo[rng.Next(6)]+=4;}
                            RealmTests.Act(w,rng);
                            Words.Say(w.message);Words.Say(w.StoryGoal);
                            foreach(string n in w.news) Words.Say(n);
                            foreach(var c in w.contracts) Words.Say(w.Describe(c));
                            if(step%5==0)
                                foreach(int who in w.PeopleHere())
                                {
                                    var talk=w.Converse(who);
                                    Words.Say(talk.Line);Words.Say(w.TitleOf(who));Words.Say(w.LandHere);
                                    foreach(var r in talk.Replies) Words.Say(r.text);
                                }
                            if(w.finale){foreach(string line in w.Epilogue) Words.Say(line);w.finale=false;}
                        }
                    }
                    for(int chapter=0;chapter<7;chapter++)
                        foreach(int who in new[]{0,1,2,6})
                        {
                            var w=new Marches{chapter=chapter,mark=-1};
                            w.cargo[1]=9;w.places[5].owner=w.places[8].owner=House.Tide;
                            var talk=w.Converse(who);
                            Words.Say(talk.Line);Words.Say(w.StoryGoal);
                            foreach(var r in talk.Replies){Words.Say(r.text);r.act();Words.Say(w.message);}
                        }
                    // House stories, companions, places and the guide, step by step.
                    void Hear(Marches w,int who)
                    {
                        int n=w.Converse(who).Replies.Count;
                        for(int i=0;i<n;i++)
                        {
                            var copy=JsonUtility.FromJson<Marches>(JsonUtility.ToJson(w));
                            var talk=copy.Converse(who);
                            Words.Say(talk.Line);Words.Say(talk.Replies[i].text);Words.Say(copy.StoryGoal);
                            talk.Replies[i].act();
                            Words.Say(copy.message);Words.Say(copy.StoryGoal);
                        }
                        Words.Say(w.Converse(who).Line);Words.Say(w.NameOf(who));Words.Say(w.TitleOf(who));Words.Say(w.StoryGoal);
                    }
                    foreach(var house in new[]{House.Thorn,House.Ash,House.Free})
                        for(int saga=0;saga<7;saga++) foreach(bool ready in new[]{false,true})
                        {
                            var w=new Marches{side=house,saga=saga,wins=ready?9:0,crowns=900};
                            if(ready) for(int i=0;i<6;i++) w.cargo[i]=6;
                            if(ready) w.explored[5]=2;
                            if(ready) foreach(var l in w.lords) l.house=house;
                            foreach(var p in w.places) p.owner=ready?house:House.Tide;
                            foreach(int who in new[]{0,1,3,4,5,6,7,8}) Hear(w,who);
                            Hear(w,Marches.MarkBase+5);
                        }
                    for(int stage=0;stage<4;stage++) for(int id=0;id<4;id++) for(int day=1;day<13;day+=3) foreach(bool rich in new[]{false,true})
                    {
                        var w=new Marches{healer=true,scout=true,warden=true,sage=true,day=day,crowns=rich?900:0,renown=rich?40:0};
                        if(rich) for(int i=0;i<6;i++) w.cargo[i]=6; else w.cargo[0]=0;
                        w.bond[id]=stage;
                        Hear(w,Notables.Friend(id));
                        if(day==1) for(int mark=0;mark<8;mark++){Hear(w,Marches.MarkBase+mark);w.explored[mark]=2;Hear(w,Marches.MarkBase+mark);w.prayed=99;w.explored[mark]=1;Hear(w,Marches.MarkBase+mark);w.prayed=0;}
                    }
                    for(int step=0;step<Marches.GuideSteps;step++) Words.Say(new Marches{learned=(Lesson)((1<<step)-1)}.Guide);
                    for(int end=1;end<11;end++) for(int h=0;h<3;h++) foreach(string line in new Marches{ending=end,throne=h}.Epilogue) Words.Say(line);
                    File.WriteAllLines(Path.Combine(Application.temporaryCachePath,"briar-missing.txt"),Words.Missing.OrderBy(s=>s));
                    Assert.IsEmpty(Words.Missing,string.Join("\n",Words.Missing.Take(150)));
                }
            }
            finally{Words.Choose(Options.Language);}
        }
    }
}
