using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        void Finish()
        {
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray()) game.Damage(game.Player,u,9999);
            Tick(1);
        }

        [UnityTest]
        public IEnumerator KeepsAreDefendedFromTheWall()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.here=2;w.day=3;w.quietUntil=99;
            w.troops=new Roster(10,8,1,1);
            foreach(var l in w.lords) l.at=l.house==House.Tide?0:l.at==2?5:l.at;
            game.Depart(Operation.Guard);
            Assert.AreEqual(Goal.Hold,game.Plan.goal);
            Assert.AreEqual(Company.Raider,game.Stormers);
            Assert.GreaterOrEqual(game.Units.Count(u=>u.Perched && u.Team==Company.Guard),8,"Friendly archers take the wall");
            Assert.Greater(game.Plan.friends.Total,w.troops.Total,"The garrison joins the defence");
            Assert.IsFalse(game.Units.Any(u=>u.Perched && u.Team==Company.Raider));
            Assert.IsTrue(game.Units.Where(u=>u.Team==Company.Guard).All(u=>game.Field.Inside(u.Position) || u.Perched));
            Assert.IsFalse(game.Units.Any(u=>u.Team==Company.Raider && game.Field.Inside(u.Position)));

            // The captain can take a place on the wall, walk along it and come down again.
            game.Player.transform.position=game.Field.Ladders[0].landing;
            Physics.SyncTransforms();
            game.Controls.Mount=true;Tick(1);
            Assert.IsTrue(game.Player.Perched);
            var post=game.Player.Position;
            game.Controls.Move=Vector2.right;Tick(20);game.Controls.Move=Vector2.zero;
            Assert.Greater(Mathf.Abs(game.Player.Position.x-post.x),.3f);
            Assert.AreEqual(post.y,game.Player.Position.y,.01f);
            game.Controls.Mount=true;Tick(1);
            Assert.IsFalse(game.Player.Perched);

            int gate=game.Field.GateHP;
            for(int i=0;i<80 && game.Playing && game.Field.GateHP==gate;i++){Tick(60);game.Player.Heal(200);}
            Assert.Less(game.Field.GateHP,gate,"The attackers batter the gate");
            Assert.IsFalse(game.Units.Any(u=>u.Team==Company.Guard && u.Climbing),"Defenders do not climb the ladders");
            Finish();
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(House.Tide,w.places[2].owner);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BreachedKeepsAreLost()
        {
            game.Plan.goal=Goal.Hold;
            game.Plan.friends=new Roster(1,0);game.Plan.enemies=new Roster(8,0);game.Plan.hall=false;
            game.Begin(false);
            game.Field.Batter(Battlefield.GateMax);
            game.Damage(game.Units.First(u=>u.Team==Company.Raider),game.Units.First(u=>u!=game.Player && u.Team==Company.Guard),9999);
            game.Player.transform.position=game.Field.Ground(game.Field.Point(20,20));
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) u.transform.position=game.Field.Ground(game.Field.Objective)+Vector3.up*.04f;
            Physics.SyncTransforms();
            for(int i=0;i<40 && game.Playing;i++)
            {
                Tick(60);game.Player.Heal(200);
            }
            Assert.AreEqual(Phase.Lost,game.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompanionsFightAndRecover()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.scout=w.healer=true;
            w.heroes[1].rest=2;
            int id=Enumerable.Range(0,4).First(i=>w.Fit(i));
            w.quietUntil=99;
            game.Depart(Operation.Patrol);
            Assert.AreEqual(1,game.Units.Count(u=>u.Champion>=0),"A resting companion stays behind");
            var ally=game.Units.First(u=>u.Champion==id);
            Assert.AreEqual(Notables.Pal(id),ally.Title);
            game.Damage(game.Units.Last(),ally,9999);
            int size=w.Size;
            Finish();
            Assert.AreEqual(size,w.Size,"A fallen companion is not a lost soldier");
            Assert.Greater(w.heroes[id].rest,0);
            Assert.IsNotEmpty(w.haul,"Battles leave loot");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TournamentsRunThreeRoundsOnFoot()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.day=1;
            Assert.IsTrue(w.Tournament);
            game.Visit();
            var gate=game.Spots.First(s=>s.Label=="Tournament");
            game.Player.transform.position=gate.At+Vector3.up*.04f;
            Physics.SyncTransforms();
            game.Controls.Mount=true;Tick(1);
            yield return null;
            Press("Enter the tournament");
            Assert.AreEqual(Phase.Fighting,game.State);
            Assert.IsFalse(game.InTown);
            Assert.IsFalse(game.Horse.Root.gameObject.activeSelf);
            int crowns=w.crowns;
            for(int round=1;round<=3;round++)
            {
                Assert.AreEqual(1,game.Units.Count(u=>u.Present && u.Team==Company.Raider),"Round "+round);
                game.Damage(game.Player,game.Units.First(u=>u.Present && u.Team==Company.Raider),9999);
                for(int i=0;i<900 && game.Playing && game.Count(Company.Raider)==0;i++) Tick(1);
            }
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(crowns+75,w.crowns+w.Wages-IncomeOf(w),12);
            Assert.AreEqual(Grade.Master,w.pack[0].grade);
            Assert.IsFalse(w.Tournament);
            yield return null;
        }
        static int IncomeOf(Marches w)
        {
            int n=0;
            for(int i=0;i<Marches.Sites;i++) if(w.places[i].owner==w.side) n+=w.places[i].prosperity*w.tax;
            Assert.AreEqual(n,w.Income);
            return n;
        }

        [UnityTest]
        public IEnumerator TutorialTeachesEveryStep()
        {
            bool taught=Options.Taught;
            try
            {
                game.Learn();
                Assert.AreEqual(1,game.LessonNumber);
                game.Controls.Move=Vector2.left;Tick(120);game.Controls.Move=Vector2.zero;
                Assert.AreEqual(2,game.LessonNumber);
                game.Damage(game.Player,game.Dummy,10);Tick(1);
                Assert.AreEqual(3,game.LessonNumber);
                Tick(90);game.Controls.Heavy=true;Tick(3);
                Assert.AreEqual(4,game.LessonNumber);
                Tick(150);game.Controls.Aim=true;Tick(60);game.Controls.Aim=false;
                Assert.AreEqual(5,game.LessonNumber);
                game.Controls.Dodge=true;Tick(2);
                Assert.AreEqual(6,game.LessonNumber);
                Tick(150);game.Controls.Bow=true;Tick(2);game.Controls.Attack=true;Tick(2);
                Assert.AreEqual(7,game.LessonNumber);
                Tick(120);game.Controls.Fire=true;Tick(2);
                Assert.AreEqual(8,game.LessonNumber);
                Tick(60);game.Player.transform.position=game.Horse.Root.position+Vector3.right;
                Physics.SyncTransforms();
                game.Controls.Mount=true;Tick(1);
                Assert.AreEqual(9,game.LessonNumber);
                Tick(10);game.Controls.Mount=true;Tick(2);
                Assert.AreEqual(10,game.LessonNumber);
                game.Controls.Tactics=true;Tick(2);
                Assert.IsFalse(game.Learning);
                Assert.AreEqual(Phase.Practice,game.State);
            }
            finally{Options.Taught=taught;}
            yield return null;
        }

        [UnityTest]
        public IEnumerator OptionsAndControlsCanBeChanged()
        {
            float music=Options.Music,look=Options.Look;
            string keys=PlayerPrefs.GetString(Options.Profile+"Keys","");
            try
            {
                Press("Options");
                yield return null;
                var slider=GameObject.Find("Music").GetComponent<UnityEngine.UI.Slider>();
                slider.value=.25f;
                Assert.AreEqual(.25f,Options.Music,.001f);
                Options.Look=2;
                Assert.AreEqual(2*Vector2.one.x*.105f,Options.Turn(Vector2.one,Vector2.zero,1).x,.001f);

                var c=game.Controls;
                c.ResetBinds();
                var heavy=c.Binds.First(b=>b.Id=="Heavy");
                var spell=c.Binds.First(b=>b.Id=="Spell");
                c.Assign(heavy,"<Keyboard>/q");
                Assert.AreEqual("<Keyboard>/q",heavy.Path);
                Assert.AreEqual("<Keyboard>/f",spell.Path,"Two controls never share a key");
                yield return Reload();
                Assert.AreEqual("<Keyboard>/q",game.Controls.Binds.First(b=>b.Id=="Heavy").Path,"Bindings persist");
                game.Controls.ResetBinds();
                Assert.AreEqual("<Keyboard>/f",game.Controls.Binds.First(b=>b.Id=="Heavy").Path);

                Assert.IsTrue(game.Controls.Give("buttonEast"));
                Assert.AreEqual((int)Order.Hold,game.Controls.Command);
                Assert.IsTrue(game.Controls.Give("rightTrigger"));
                Assert.AreEqual((int)Order.Retreat,game.Controls.Command);
            }
            finally
            {
                Options.Music=music;Options.Look=look;
                PlayerPrefs.SetString(Options.Profile+"Keys",keys);
            }
        }
    }

    public sealed class RealmTests
    {
        static void Rest(Marches w,int days)
        {
            for(int i=0;i<days;i++)
            {
                w.foe=-1;w.quietUntil=w.day+9;w.cargo[0]=9;w.crowns=500;
                w.Travel(w.here);
            }
        }

        [Test]
        public void LordsTravelFightAndTakeLand()
        {
            var w=new Marches();
            var start=w.lords.Select(l=>l.at).ToArray();
            Rest(w,3);
            Assert.IsTrue(w.lords.Where((l,i)=>l.at!=start[i]).Any(),"Armies move");
            int changes=0;var owners=w.places.Select(p=>p.owner).ToArray();
            int most=0;bool taken=false,captured=false;
            for(int i=0;i<60;i++)
            {
                Rest(w,2);
                if(i%10==9) Debug.Log($"## day {w.day} Tide {w.places.Count(p=>p.owner==House.Tide)} Thorn {w.places.Count(p=>p.owner==House.Thorn)} Ash {w.places.Count(p=>p.owner==House.Ash)}");
                for(int s=0;s<Marches.Sites;s++) if(owners[s]!=w.places[s].owner){changes++;owners[s]=w.places[s].owner;}
                // Men beyond what a lord may keep: only a hired company, and the odd recruit from a burned village.
                most=Mathf.Max(most,w.lords.Select((l,n)=>l.men-Marches.Banner(w.day)-w.companies.Where(c=>c.hired==n+2).Sum(c=>c.men.Total)).Max());
                captured|=w.lords.Any(l=>l.held>0);
                for(int s=0;s<Marches.Sites;s++) taken|=w.places[s].owner!=Marches.Origin(s);
                foreach(int c in new[]{0,4,7}) Assert.AreEqual(Marches.Origin(c),w.places[c].owner,"Capitals never fall by themselves");
                Assert.IsTrue(w.lords.All(l=>(uint)l.at<Marches.Sites && l.men>=0));
            }
            Debug.Log("## changes "+changes+" owners "+string.Join(" ",w.places.Select(p=>p.owner+":"+p.troops))+" men "+string.Join(" ",w.lords.Select(l=>l.men)));
            Assert.IsTrue(captured,"Lords defeat each other");
            Assert.IsTrue(taken,"Land changes hands");
            Assert.LessOrEqual(most,4);
            Assert.IsNotEmpty(w.news);
            Assert.LessOrEqual(w.news.Count,8);
        }

        [Test]
        public void HostileLordsStopTheCompany()
        {
            var w=new Marches();
            var plan=new BattlePlan();
            w.lords[3].at=6;w.lords[3].men=20;
            w.foe=3;
            w.Travel(6);
            Assert.AreEqual(0,w.here,"The road is barred");
            int crowns=w.crowns,toll=w.Toll;
            w.PayToll();
            Assert.AreEqual(crowns-toll,w.crowns);
            Assert.AreEqual(-1,w.foe);

            w.foe=3;
            Assert.IsTrue(w.Plan(Operation.Meet,plan));
            Assert.AreEqual(20,plan.enemies.Total);
            Assert.AreEqual(House.Thorn,plan.opposing);
            w.Finish(Operation.Meet,true,8,2,new Roster(0,0));
            Assert.AreEqual(3,w.prisoner);
            int favor=w.lords[3].favor;
            w.Released();
            Assert.AreEqual(favor+20,w.lords[3].favor);
            Assert.AreEqual(-1,w.prisoner);
        }

        [Test]
        public void DefeatMeansCaptureAndLostGear()
        {
            var w=new Marches{crowns=300,foe=3};
            w.pack.Add(new Item(0,1,Grade.Master));
            int day=w.day;
            w.Finish(Operation.Meet,false,0,0,new Roster(0,0),true);
            Assert.AreEqual(day+4,w.day);
            Assert.Less(w.crowns,230);
            Assert.IsEmpty(w.pack);
            Assert.AreEqual(-1,w.foe);
        }

        [Test]
        public void SidesCanBeChosen()
        {
            var w=new Marches{renown=60,here=6};
            Assert.IsFalse(w.CanSwear(House.Ash),"Ash is still an enemy");
            w.peaceUntil[(int)House.Ash]=w.day+10;
            w.Swear(House.Ash);
            Assert.AreEqual(House.Ash,w.side);
            Assert.IsTrue(w.Home);
            Assert.AreEqual(8,w.StorySite,"The Tide story waits, and House Ash has its own");
            var plan=new BattlePlan();
            w.here=0;w.peaceUntil[(int)House.Tide]=0;
            Assert.IsTrue(w.Plan(Operation.Claim,plan));
            Assert.AreEqual(House.Ash,plan.allied);
            Assert.AreEqual(House.Tide,plan.opposing);

            w=new Marches{renown=Marches.BannerAt};
            w.fief[1]=true;
            w.Renounce();
            Assert.AreEqual(House.Free,w.side);
            Assert.AreEqual(House.Free,w.places[1].owner,"Fiefs come along");
            Assert.AreEqual(House.Tide,w.places[0].owner);
            foreach(int keep in new[]{2,5})w.places[keep].owner=House.Free;
            w.here=8;w.peaceUntil[(int)House.Ash]=0;
            w.Finish(Operation.Claim,true,5,0,new Roster(0,0));
            Assert.AreEqual(4,w.ending);
            Assert.AreEqual(2,w.Epilogue.Length);
        }

        [Test]
        public void LordsCanBeBefriendedRecruitedAndMarried()
        {
            var w=new Marches{crowns=900,cargo=new[]{6,0,9,0,0,0}};
            void Say(int lord,string start)
            {
                var reply=w.Converse(Marches.LordBase+lord).Replies.FirstOrDefault(r=>r.text.StartsWith(start));
                Assert.IsNotNull(reply.act,"No reply "+start);
                reply.act();
            }
            for(int i=0;i<5;i++){Say(2,"A gift");w.day+=6;}
            Assert.AreEqual(40,w.lords[2].favor);
            w.lords[2].deeds=1;
            Say(2,"Marry me");
            Assert.AreEqual(2,w.spouse);
            Say(2,"Ride with me");
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreEqual("Wyla",w.Helper);
            Assert.Greater(plan.friends.Total,w.troops.Total);
            w.marshal=true;w.lords[6].favor=30;
            Say(6,"Join my banner");
            Assert.AreEqual(House.Tide,w.lords[6].house);
        }

        [Test]
        public void TroopsRiseThroughTheRanks()
        {
            var w=new Marches{drill=9,crowns=900};
            for(int i=0;i<5;i++) w.Upgrade(0);
            Assert.AreEqual(5,w.troops.veterans[0]);
            w.Upgrade(0);
            Assert.AreEqual(1,w.troops.elites[0]);
            Assert.AreEqual(0,w.troops.Recruits(0));
            w.troops[0]=2;
            Assert.AreEqual(1,w.troops.elites[0],"The best survive longest");
            Assert.AreEqual(1,w.troops.veterans[0]);
            Assert.AreEqual(2,w.troops.TierAt(0));
            Assert.AreEqual(1,w.troops.TierAt(1));
            Assert.AreNotEqual(Marches.RankName(House.Tide,0,2),Marches.RankName(House.Ash,0,2));
        }

        [Test]
        public void GearHorsesAndCompanionsUseTheSamePack()
        {
            var w=new Marches{crowns=900,healer=true};
            w.pack.Add(new Item(0,(int)Weapon.Axe,Grade.Fine));
            w.Use(0);
            Assert.AreEqual(Weapon.Axe,w.gear.weapon);
            Assert.AreEqual(Grade.Fine,w.gear.weaponGrade);
            Assert.IsEmpty(w.pack,"Owned plain gear is not duplicated");
            w.Equip(0,0);
            Assert.AreEqual(1,w.pack.Count,"Fine gear returns to the pack");
            int id=Enumerable.Range(0,4).First(i=>w.Has(i));
            w.Use(0,id);
            Assert.AreEqual(Weapon.Axe,w.heroes[id].gear.weapon);
            w.BuyHorse(2);
            Assert.AreEqual(Breed.Destrier,w.gear.breed);
            int crowns=w.crowns;
            w.BuyHorse(2);
            Assert.AreEqual(crowns,w.crowns,"Horses are bought once");
            w.Reforge(2);
            Assert.AreEqual(Grade.Fine,w.gear.mailGrade);
            for(int i=0;i<20;i++) w.Stow(new Item(1,1,Grade.Worn));
            Assert.AreEqual(Marches.PackSize,w.pack.Count);
        }

        [Test]
        public void CrimeHasAPrice()
        {
            var w=new Marches{here=1,crowns=2000};
            for(int i=0;i<30 && w.bounty[0]==0;i++){w.Site.stock=5;w.Steal();}
            Assert.Greater(w.bounty[0],0,"Thieves are caught sooner or later");
            w.PayFine();
            Assert.AreEqual(0,w.bounty[0]);

            var plan=new BattlePlan();
            Assert.IsFalse(w.Plan(Operation.Raid,plan),"Own villages are spared");
            w.here=3;
            Assert.IsTrue(w.Plan(Operation.Raid,plan));
            w.Finish(Operation.Raid,true,4,0,new Roster(0,0));
            Assert.GreaterOrEqual(w.bounty[(int)House.Thorn],100);
            w.peaceUntil[(int)House.Thorn]=w.day+9;
            Assert.IsTrue(w.Hostile(House.Thorn),"A truce does not cover an outlaw");
        }

        // One random decision, including ones the interface would not offer.
        public static void Act(Marches w,System.Random rng)
        {
            int n=rng.Next(4);
            switch(rng.Next(45))
            {
                case 0: case 1: w.Travel(rng.Next(Marches.Sites)); break;
                case 2:
                    // Open country: march for a while, chase someone, look into a place or let time pass.
                    if(n==0) w.MarchTo(new Vector2(rng.Next(-600,940),rng.Next(-680,680)));
                    else if(n==1) w.Seek(rng.Next(8));
                    else if(n==2 && w.bands.Count>0) w.Hunt(rng.Next(w.bands.Count));
                    else w.Pursue(rng.Next(w.lords.Length));
                    for(int k=rng.Next(4,60);k>0;k--) w.March(1);
                    if(w.greet>=0)
                    {
                        var words=w.Converse(w.greet).Replies;
                        if(words.Count>0) words[rng.Next(words.Count)].act();
                        w.greet=-1;
                    }
                    if(n==3) w.Rest();
                    break;
                case 3: case 4: case 5:
                    var op=w.ambush>0?Operation.Ambush:w.sortie?Operation.Sortie:w.foe>=0?n==0?Operation.Sally:Operation.Meet:(Operation)rng.Next(System.Enum.GetValues(typeof(Operation)).Length);
                    var plan=new BattlePlan();
                    if(!w.Plan(op,plan)) break;
                    plan.Validate();
                    Assert.IsTrue(plan.friends.Total<BattlePlan.Most && plan.enemies.Total is >0 and <=BattlePlan.Most);
                    var lost=new Roster(0,0);
                    for(int k=0;k<4;k++) lost[k]=rng.Next(plan.friends[k]+1);
                    bool won=rng.Next(3)>0;
                    w.Finish(op,won,rng.Next(plan.enemies.Total+1),rng.Next(3),lost,!won && n>1);
                    break;
                case 6: if(n==0 && w.foe>=0) w.Send(Operation.Meet); else if(n==0) w.PayToll(); else w.Slip(); if(w.foe>=0) w.foe=-1; break;
                case 7: if(n<2) w.Ransomed(); else w.Released(); break;
                case 8:
                    w.Hire(n);
                    if(rng.Next(2)==0) w.Upgrade(n);
                    else {int tier=rng.Next(2);w.AdvanceRank(n,tier,Marches.Branch(n,tier));}
                    w.Promote(n);break;
                case 9: w.Steal();if(n==0) w.PayFine(); break;
                case 10: w.Use(rng.Next(12),rng.Next(5)-1);w.Sell(rng.Next(12)); break;
                case 11: w.BuyHorse(rng.Next(3));w.Reforge(n);w.Train(rng.Next(8)); break;
                case 12: w.Diplomacy((House)rng.Next(4));if(n==0) w.Vow(w.Site.owner);if(n==1) w.Vow(House.Free);if(rng.Next(2)==0){if(n==0) w.Vow(w.Site.owner);if(n==1) w.Vow(House.Free);} break;
                case 13: w.Drink();w.Mercenary();w.Rumor();w.Govern();w.Fortify(); break;
                case 14: w.Build(rng.Next(Marches.Sites),(Works)(1<<n));w.Appoint(rng.Next(Marches.Sites));w.Grant(rng.Next(Marches.Sites),rng.Next(w.lords.Length));w.Decree((Law)rng.Next(11));w.Host();w.Attend(); break;
                case 15: w.OpenShop((Shop)rng.Next(4));w.Outfit();w.Enlist();w.Trade(rng.Next(Marches.Goods),n<2); break;
                case 16: if(!w.Besieging) w.Encamp(); else if(n==0) w.Demand(); else if(n==1) w.Decamp(); else w.Make(n==2?Engines.Ram:Engines.Mangonel); break;
                case 17: w.LetGo();if(w.ambush>0 && n>1) w.Send(Operation.Ambush);if(n==0) w.Abandon(); else w.Pacify();if(w.ambush>0) w.Abandon();if(w.sortie) w.Decamp(); break;
                case 18: w.Account((JournalEntry)n);break;
                case 19: w.Forge(n==0?w.Commission:(Weapon)n,n==0,w.day%3,w.day/3%3);break;
                case 20: w.Smelt(rng.Next(Marches.PackSize));break;
                case 21: w.Transfer(rng.Next(Marches.Goods),n<2);break;
                case 22: w.Production();break;
                case 34:
                    var ask=(Motion)rng.Next(8);
                    w.Propose(ask,rng.Next(ask==Motion.Land?Marches.Sites:4),rng.Next(10)-1);
                    if(n<3) w.Sway(rng.Next(w.lords.Length));
                    w.Side(n==1);
                    if(n==0) w.Vote(rng.Next(2)==0); else if(n==1) w.Vote(); else if(n==2) w.Withdraw();
                    break;
                case 36:
                    // What a conqueror does, on the day itself and later.
                    if(n==0) w.Spare(); else if(n==1) w.Plunder(); else if(n==2) w.Ruin();
                    if(rng.Next(2)==0) w.Feed(); else w.Punish();
                    break;
                case 37:
                    w.Companion(rng.Next(Marches.Friends));w.Entitle(rng.Next(Marches.Friends));w.Promote(w.formation[n]);break;
                case 38:
                    // Anyone at hand: companions, mercenaries and claimants too. Some questions are asked twice.
                    var near=w.PeopleHere().Concat(w.Followers()).Concat(Enumerable.Range(0,Marches.Friends).Where(w.Has).Select(Notables.Friend)).ToArray();
                    if(near.Length==0) break;
                    int person=near[rng.Next(near.Length)],say=rng.Next(4);
                    for(int k=0;k<2;k++){var talk=w.Converse(person).Replies;if(say<talk.Count) talk[say].act();}
                    break;
                case 39:
                    w.renown+=n*5;
                    int book=rng.Next(Marches.Books.Length);
                    w.BuyBook(book);w.Open(book);w.sparring=rng.Next(3);
                    break;
                case 35: w.SendGift((House)rng.Next(4));if(w.call>=0) w.Answer(n<2);w.regard[rng.Next(3)]+=n*9;break;
                case 23:
                    var kit=w.gear.field.Resolve(Role.Captain,w.gear.weapon,w.gear.MagicPower(Role.Captain),w.art);
                    if(kit.Prepare(n%2,(Art)rng.Next(Arts.Count),w.gear.MagicPower(Role.Captain)))
                    {w.gear.field=kit;w.art=kit.opening;}
                    w.IssueWeapon(-1,0,n);break;
                case 24:
                    var clash=new BattlePlan();
                    var fight=new[]{Operation.Patrol,Operation.Meet,Operation.Claim,Operation.Raid}[n];
                    if(!w.Plan(fight,clash) || !Marches.Escapable(clash.goal)) break;
                    clash.Validate();
                    w.BreakOff(fight,rng.Next(clash.enemies.Total),rng.Next(4),new Roster(rng.Next(2),0),rng.Next(10,100));
                    break;
                case 33: w.Bet(); break;
                case 40: if(n==0) w.Linger(); else if(n==1) w.FreeCaptives(); else if(n==2) w.TakeIn(); else {w.captives+=rng.Next(4);w.Enlist(rng.Next(6)-1);w.Ransom();} break;
                case 41: if(!w.Besieging) w.Encamp(); w.cargo[(int)TradeGood.Timber]+=n;w.Plot((Scheme)rng.Next(3)); break;
                case 42:
                    var other=(House)rng.Next(4);
                    w.marshal|=n==0;
                    w.Treat(other,rng.Next(-8,9)*50,rng.Next(-8,9)*2,rng.Next(3)==0?rng.Next(Marches.Sites):-1,n<2);
                    break;
                case 43: if(n<2) w.Exact(n==0); else if(n==2) w.BuySpare(); else w.SellSpare(); break;
                case 44:
                    w.SendMessenger(rng.Next(w.lords.Length),(Word)rng.Next(3));
                    if(n==0) w.SendHerald(rng.Next(Marches.Friends));
                    // An answer for two lords who quarrel, from either of them.
                    if(w.Quarreling && n>0){var talk=w.Converse(Marches.LordBase+(n==1?w.quarrelA:w.quarrelB)-1).Replies;if(talk.Count>0) talk[rng.Next(System.Math.Min(3,talk.Count))].act();}
                    break;
                case 32: if(n==0) w.Divide(); else w.Claim(rng.Next(9)); break;
                case 31: w.Fasten(4+rng.Next(3),rng.Next(3)); break;
                case 30: w.Train(n);w.Take((Perk)(n*4+rng.Next(4))); break;
                case 29:
                    if(w.travelers.Count==0) break;
                    int walker=w.travelers[rng.Next(w.travelers.Count)].id;
                    if(n<2) {w.Hail(walker);for(int k=0;k<20;k++) w.March(1);w.greet=-1;}
                    var chat=w.Converse(Marches.RoadBase+walker).Replies;
                    if(chat.Count>0) chat[rng.Next(chat.Count)].act();
                    break;
                case 28:
                    if(n==0) {w.Keep();foreach(int i in w.Kept().ToArray()){int k=rng.Next(4);if(k==0) w.SellLord(i);else if(k==1) w.FreeLord(i);else w.Jail(i);}}
                    else if(n==1) {if(rng.Next(2)==0) w.Accept();else w.Refuse();}
                    else if(n==2) {if(rng.Next(3)==0) w.Quit();else w.HireOut((House)rng.Next(4));}
                    else {w.Part();if(rng.Next(4)==0) w.Part();}
                    break;
                case 27:
                    int pal=rng.Next(Marches.Friends);
                    w.Station(n,rng.Next(3),rng.Next(-5,6));
                    if(rng.Next(2)==0) w.Entrust(pal);
                    w.Assign(pal,n,rng.Next(3),rng.Next(-5,6));w.Direct(pal,(Duty)rng.Next(3),rng.Next(Marches.Sites));
                    if(rng.Next(3)==0) w.Recall(pal);
                    w.Route(rng.Next(2),n<2);w.Escort(rng.Next(2));if(rng.Next(6)==0) w.Disband(0);
                    break;
                default:
                    var who=w.PeopleHere().Concat(Enumerable.Range(0,4).Where(w.Has).Select(i=>Notables.Friend(i))).ToArray();
                    if(who.Length==0) break;
                    var replies=w.Converse(who[rng.Next(who.Length)]).Replies;
                    if(replies.Count>0) replies[rng.Next(replies.Count)].act();
                    break;
            }
        }

        // Whatever has happened, the choices on the screen must lead to the next day. The map offers these
        // answers wherever the company is, so a campaign that fails here is stuck for good.
        static void AssertTheDayCanPass(Marches played,string file,string when)
        {
            Chronicle.Save(file,played);
            var w=Chronicle.Read(file);
            int day=w.day;
            // Someone may turn up while the company rests, so answer and try again a few times.
            for(int i=0;i<12 && w.day==day;i++)
            {
                if(!w.Barred) w.Rest();
                else if(w.prisoner>=0) w.Released();
                else if(w.sortie) w.Decamp();
                else if(w.ambush>0) w.Abandon();
                else
                {
                    w.PayToll();
                    if(w.foe<0) continue;
                    // Too poor to pay: fight, and at worst lose.
                    Assert.IsTrue(w.Plan(Operation.Meet,new BattlePlan()),"No way past "+w.Foe.name+" "+when);
                    w.Finish(Operation.Meet,false,0,0,new Roster(0,0));
                }
            }
            Assert.Greater(w.day,day,"Time stops "+when+": "+w.message);
        }

        // Random play over many campaigns: no exception, no dead end and no file that cannot be read back.
        [Test]
        public void RandomCampaignsStaySound()
        {
            string file=Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid()+".json");
            try
            {
                for(int seed=0;seed<25;seed++)
                {
                    var rng=new System.Random(seed);
                    var w=new Marches{unsworn=seed%3==1};
                    if(w.unsworn) w.Begin(seed);
                    int lastDay=0;
                    for(int step=0;step<500;step++)
                    {
                        Act(w,rng);
                        Assert.GreaterOrEqual(w.crowns,0);
                        Assert.GreaterOrEqual(w.day,lastDay);
                        lastDay=w.day;
                        if(step%20==19) AssertTheDayCanPass(w,file,$"in seed {seed}, step {step}");
                    }
                    Assert.Greater(w.day,20,"Hardly any time passed in seed "+seed);
                    Chronicle.Save(file,w);
                    Assert.AreEqual(w.day,Chronicle.Read(file).day,"Seed "+seed);
                }
            }
            finally { File.Delete(file);File.Delete(file+".bak");File.Delete(file+".tmp"); }
        }

        [Test]
        public void FirstVersionSavesStillLoad()
        {
            // Fields as written before lords, loot and ranks existed.
            const string old=@"{""format"":""Briarwatch.1"",""world"":{""version"":1,""day"":14,""here"":5,""crowns"":777,""renown"":31,
                ""level"":3,""opposition"":4,""scout"":true,""peaceUntil"":[0,20,0],""cargo"":[4,1,0],""purchased"":[3,1,1],
                ""gear"":{""weapon"":1,""ranged"":0,""mail"":1,""calling"":0,""skill"":2,""power"":1,""riding"":0,""focus"":0,""crest"":1,""helm"":true,""boots"":true},
                ""troops"":{""foot"":9,""bows"":4,""riders"":2,""mystics"":1}}}";
            string file=Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid()+".json");
            try
            {
                File.WriteAllText(file,old);
                var w=Chronicle.Read(file);
                Assert.AreEqual(777,w.crowns);
                Assert.False(w.attacked || w.concealed || w.answered);Assert.Zero(w.hidOn);
                Assert.Zero(w.MilitiaCount);Assert.AreEqual(Marches.Sites,w.musterAgain.Length);
                Assert.False(w.Plotting);Assert.Zero(w.intrigueAfter);
                Assert.AreEqual(Ambition.None,w.ambition);Assert.Zero(w.goalsDone);Assert.AreEqual(3,w.Offers().Count);
                Assert.AreEqual(House.Tide,w.side);
                Assert.AreEqual(18,w.lords.Length);
                Assert.AreEqual(-1,w.foe);
                Assert.AreEqual(Grade.Plain,w.gear.weaponGrade);
                Assert.AreEqual(9,w.troops.Recruits(0));
                Assert.AreEqual(Marches.Friends,w.heroes.Length);
                w.pack.Add(new Item(2,3,Grade.Master));w.lords[4].at=7;w.troops.veterans[0]=3;
                Chronicle.Save(file,w);
                w=Chronicle.Read(file);
                Assert.AreEqual("Master Rune armor",w.pack[0].Name);
                Assert.AreEqual(7,w.lords[4].at);
                Assert.AreEqual(3,w.troops.veterans[0]);
                Assert.DoesNotThrow(()=>{for(int i=0;i<30;i++){w.foe=-1;w.prisoner=-1;w.Travel(w.here);}});
            }
            finally { File.Delete(file);File.Delete(file+".bak");File.Delete(file+".tmp"); }
        }
    }
}
