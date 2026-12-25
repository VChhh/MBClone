using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    // Battles and sieges that last, armies of lords, and companions with land. No scene needed.
    public class WarTests
    {
        static void Quiet(Marches w){w.foe=-1;w.ambush=0;w.sortie=false;w.prisoner=-1;w.cargo[0]=20;w.crowns=Mathf.Max(w.crowns,900);w.bands.Clear();w.travelers.Clear();}
        // A world where nobody moves except the lords a test asks for.
        static Marches Still(int day=12)
        {
            var w=new Marches{quietUntil=999,day=day,crowns=2000,renown=60};
            foreach(var l in w.lords){l.men=0;l.held=99;}
            Quiet(w);
            return w;
        }
        static void Place(Marches w,int lord,int site,int men){var l=w.lords[lord];l.held=0;l.men=men;l.at=site;l.At=Marches.Map[site];}
        static Marches Reload(Marches w)
        {
            string path=System.IO.Path.Combine(Application.temporaryCachePath,"war-test.json");
            Chronicle.Save(path,w);
            try{return Chronicle.Read(path);} finally{System.IO.File.Delete(path);System.IO.File.Delete(path+".bak");}
        }

        [Test]
        public void LordsFightForHoursBeforeABattleIsDecided()
        {
            var w=Still();
            Place(w,0,9,40);Place(w,3,9,20);
            w.Rest();
            var s=w.strifes.Single(x=>!x.siege);
            Assert.AreEqual((9,House.Thorn,House.Tide),(s.site,s.attacker,s.defender),"Whoever owns the land defends it");
            Assert.AreSame(s,w.FightOf(0));Assert.AreSame(s,w.FightOf(3));
            Assert.Greater(w.HoursLeft(s),0);
            Assert.AreEqual((40,20),(w.lords[0].men,w.lords[3].men),"Nothing is settled yet");
            var copy=Reload(w);
            Assert.AreEqual(1,copy.strifes.Count);
            Assert.AreEqual(s.until,copy.strifes[0].until);
            Quiet(w);w.Rest();Quiet(w);w.Rest();
            Assert.IsFalse(w.strifes.Contains(s));
            Assert.Less(w.lords[3].men,20,"The weaker army lost");
            Assert.Greater(w.lords[0].men,20);
        }

        [Test]
        public void ThePlayerCanTakeASide()
        {
            var w=Still();
            Place(w,0,9,30);Place(w,1,9,20);Place(w,3,9,45);
            w.Rest();Quiet(w);
            var s=w.strifes.Single();
            Assert.IsFalse(w.CanSide(s,true),"Nobody rides against their own house");
            Assert.IsFalse(w.TakeSide(s,false),"The battle is far away");
            w.here=9;w.afield=false;
            Assert.AreSame(s,w.Nearby);
            Assert.IsTrue(w.TakeSide(s,false));
            Assert.AreEqual(3,w.foe);
            Assert.AreSame(s,w.Fray);
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Meet,plan));
            Assert.AreEqual(Goal.Rout,plan.goal,"A field battle, although the land is friendly");
            Assert.AreEqual(2,plan.lords.Count(l=>!l.foe),"Both friendly lords fight");
            Assert.AreEqual(w.troops.Total+50,plan.friends.Total,"with all their men, and without the garrison");
            int favor=w.lords[1].favor;
            w.Finish(Operation.Meet,true,5,0,new Roster(0,0));
            Assert.IsEmpty(w.strifes);
            Assert.Greater(w.lords[1].favor,favor);
            Assert.AreEqual(3,w.prisoner);
        }

        [Test]
        public void ALostBattleScattersTheSideThePlayerTook()
        {
            var w=Still();
            Place(w,0,9,30);Place(w,3,9,45);
            w.here=9;w.Rest();Quiet(w);
            var s=w.strifes.Single();
            Assert.IsTrue(w.TakeSide(s,false));
            Assert.IsTrue(w.Plan(Operation.Meet,new BattlePlan()));
            w.Finish(Operation.Meet,false,5,0,new Roster(4,0));
            Assert.IsEmpty(w.strifes);
            Assert.IsTrue(w.lords[0].held>0 || w.lords[0].men<=12);
            Assert.AreEqual(30,w.lords[3].men,"The winners paid for it too");
        }

        [Test]
        public void AFreeCaptainPaysForTheSideTaken()
        {
            var w=Still();
            w.unsworn=true;w.side=House.Free;w.pacts=new[]{0,0,0};
            Place(w,0,9,30);Place(w,3,9,45);
            w.here=9;w.Rest();Quiet(w);
            var s=w.strifes.Single();
            Assert.IsTrue(w.CanSide(s,true) && w.CanSide(s,false));
            int crowns=w.crowns,fine=w.bounty[(int)House.Thorn];
            Assert.IsTrue(w.TakeSide(s,false));
            Assert.AreEqual(fine+60,w.bounty[(int)House.Thorn]);
            Assert.IsTrue(w.Plan(Operation.Meet,new BattlePlan()));
            Assert.AreEqual(w.lords[0].name,w.Helper);
            w.Finish(Operation.Meet,true,5,0,new Roster(0,0));
            Assert.Greater(w.crowns,crowns+60);
        }

        [Test]
        public void TownsHoldOutForDays()
        {
            // Site 6 is a village or town of Ash. Find any fortified place of Thorn that is no capital.
            var w=Still();
            int site=Enumerable.Range(0,Marches.Sites).First(i=>w.places[i].type!=SiteType.Village && !Marches.Capital(i) && w.places[i].owner==House.Thorn);
            w.pacts=new[]{0,0,0};w.places[site].troops=10;
            Place(w,6,site,60);
            foreach(int i in Enumerable.Range(0,Marches.Sites)) if(i!=site) w.places[i].troops=40;
            w.here=0;
            int days=0;
            while(w.places[site].owner==House.Thorn && days<12){Quiet(w);w.lords[6].at=site;w.Rest();days++;if(days==1) Assert.IsNotNull(w.SiegeOf(site));}
            Assert.AreEqual(House.Ash,w.places[site].owner);
            Assert.AreEqual(1+Marches.SiegeDays(w.places[site].type),days);
            Assert.IsNull(w.SiegeOf(site));
        }

        [Test]
        public void ThePlayerBreaksASiege()
        {
            var w=Still();
            int site=Enumerable.Range(0,Marches.Sites).First(i=>w.places[i].type!=SiteType.Village && !Marches.Capital(i) && w.places[i].owner==House.Tide);
            w.places[site].troops=24;
            Place(w,3,site,40);
            foreach(int i in Enumerable.Range(0,Marches.Sites)) if(i!=site) w.places[i].troops=60;
            w.here=0;w.Rest();Quiet(w);
            var siege=w.SiegeOf(site);
            Assert.IsNotNull(siege);
            w.here=site;w.afield=true;w.x=siege.x;w.y=siege.y;w.lords[3].At=siege.At;
            Assert.AreEqual(3,w.EnemyHere());
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Meet,plan));
            Assert.AreEqual(Goal.Rout,plan.goal);
            Assert.AreEqual(w.troops.Total+w.places[site].troops/3,plan.friends.Total,"The garrison comes out");
            int renown=w.renown;
            w.Finish(Operation.Meet,true,5,0,new Roster(0,0));
            Assert.IsNull(w.SiegeOf(site));
            Assert.Greater(w.renown,renown+3);
            StringAssert.Contains("broke the siege",string.Join("",w.news));
        }

        [Test]
        public void LordsRideToTheRelief()
        {
            var w=Still();
            int site=Enumerable.Range(0,Marches.Sites).First(i=>w.places[i].type!=SiteType.Village && !Marches.Capital(i) && w.places[i].owner==House.Thorn);
            int near=Enumerable.Range(0,Marches.Sites).First(i=>Marches.Linked(i,site) && w.places[i].owner==House.Thorn);
            w.pacts=new[]{0,0,0};w.places[site].troops=30;
            foreach(int i in Enumerable.Range(0,Marches.Sites)) if(i!=site) w.places[i].troops=60;
            Place(w,6,site,42);Place(w,3,near,45);
            w.here=0;
            for(int i=0;i<4 && w.FightOf(3)==null;i++){Quiet(w);w.Rest();}
            Assert.IsNotNull(w.FightOf(3),"The lord came to fight the besiegers");
            Assert.AreEqual(site,w.FightOf(3).site);
        }

        [Test]
        public void AMarshalLeadsTheLords()
        {
            var w=Still();
            Place(w,0,1,20);Place(w,1,2,25);Place(w,2,0,15);
            w.here=0;
            w.CallLords();
            Assert.AreEqual(Summons.None,w.summons,"Only a marshal calls");
            w.marshal=true;w.lords[0].favor=5;w.lords[1].favor=-30;
            w.CallLords();
            Assert.AreEqual(Summons.Gather,w.summons);
            Assert.AreEqual(2,w.Answered,"An enemy at heart stays away");
            for(int i=0;i<4;i++){Quiet(w);w.Rest();}
            Assert.Greater(w.lords[0].follow,0);Assert.Greater(w.lords[2].follow,0);
            Assert.AreEqual(0,w.lords[1].follow);
            var plan=new BattlePlan();w.ambush=30;
            Assert.IsTrue(w.Plan(Operation.Ambush,plan));
            Assert.AreEqual(2,plan.lords.Count,"They fight at the player's side");
            w.ambush=0;
            int target=Enumerable.Range(0,Marches.Sites).First(w.CanTarget);
            w.SendLords(target);
            Assert.AreEqual((Summons.Attack,target),(w.summons,w.summonsAt));
            Assert.AreEqual(0,w.lords[0].follow);
            var copy=Reload(w);
            Assert.AreEqual((Summons.Attack,target,2),(copy.summons,copy.summonsAt,copy.Answered));
            int from=w.lords[0].at;
            Quiet(w);w.Rest();
            Assert.AreNotEqual(from,w.lords[0].at,"They are on their way");
            for(int i=0;i<Marches.Service && w.summons!=Summons.None;i++){Quiet(w);w.Rest();}
            Assert.AreEqual(Summons.None,w.summons);
            Assert.Greater(w.summonsRest,w.day);
            w.CallLords();
            Assert.AreEqual(Summons.None,w.summons,"They rest first");
        }

        [Test]
        public void AVassalIsCalledToTheArmy()
        {
            var w=Still(23);
            Place(w,0,1,30);Place(w,2,0,20);Place(w,3,5,20);
            w.day=w.day/12*12+11;w.here=1;
            w.Rest();
            Assert.AreEqual(1,w.rally,"The strongest lord leads");
            Assert.IsNotNull(w.Rallying);
            int crowns=w.crowns,renown=w.renown;
            for(int i=0;i<12 && w.rally>0;i++){Quiet(w);w.here=w.lords[0].at;crowns=w.crowns;w.lords[0].men=30;w.Rest();}
            Assert.AreEqual(0,w.rally);
            Assert.Greater(w.renown,renown);
        }

        [Test]
        public void ACompanionBecomesALord()
        {
            var w=Still();
            w.side=House.Free;w.healer=true;w.renown=120;
            int site=Enumerable.Range(0,Marches.Sites).First(i=>!Marches.Capital(i));
            w.places[site].owner=House.Free;w.fief[site]=true;
            w.Invest(1,site);
            Assert.AreEqual(18,w.lords.Length,"That companion never joined");
            Assert.IsTrue(w.CanInvest(0));
            int crowns=w.crowns;
            w.Invest(0,site);
            Assert.AreEqual(crowns-Marches.InvestCost,w.crowns);
            Assert.AreEqual(19,w.lords.Length);
            Assert.AreEqual(18,w.VassalOf(0));
            Assert.AreEqual(18,w.grant[site]);
            Assert.IsFalse(w.fief[site] || w.Has(0));
            w.Companion(0);
            Assert.IsFalse(w.Has(0),"A lord cannot be hired back");
            var copy=Reload(w);
            Assert.AreEqual(19,copy.lords.Length);
            Assert.AreEqual((1,House.Free),(copy.lords[18].hero,copy.lords[18].house));
            int men=copy.lords[18].men;
            for(int i=0;i<20;i++){Quiet(copy);copy.Rest();}
            Assert.AreEqual(19,copy.lords.Length);
            if(copy.lords[18].held==0) Assert.Greater(copy.lords[18].men,men,"The new lord raises an army");
            Assert.IsNotNull(copy.Converse(Marches.LordBase+18));
        }

        [Test]
        public void ManyLordsFightTogetherAndTheRestFollow()
        {
            var w=Still(200);
            w.troops=new Roster(30,10);w.marshal=true;
            Place(w,0,0,60);Place(w,1,0,55);Place(w,2,0,20);
            w.here=0;w.ambush=40;
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Ambush,plan));
            Assert.AreEqual(w.troops.Total,plan.friends.Total,"Raider hunts are the company's own business");
            foreach(int i in new[]{0,1,2}) w.lords[i].follow=5;
            Assert.IsTrue(w.Plan(Operation.Ambush,plan));
            Assert.AreEqual(BattlePlan.Most-1,plan.friends.Total);
            Assert.AreEqual(40+135-(BattlePlan.Most-1),plan.support.Total,"The others wait their turn");
            Assert.AreEqual(3,plan.lords.Count(l=>!l.foe));
            var lost=new Roster(60,0);
            int before=w.lords.Take(3).Sum(l=>l.men);
            w.Finish(Operation.Ambush,true,5,0,lost);
            int gone=before-w.lords.Take(3).Sum(l=>l.men);
            Assert.That(gone,Is.InRange(30,60),"Everyone shares the losses");
            Assert.Greater(w.lords[0].men,w.lords[2].men);
        }

        [Test]
        public void EveryWarKeepsAValidWorld()
        {
            foreach(int fate in new[]{3,8})
            {
                var w=new Marches{quietUntil=9999,fate=fate,crowns=5000};
                int battles=0,sieges=0;
                Strife last=null;
                for(int i=0;i<150;i++)
                {
                    Quiet(w);w.Rest();
                    foreach(var s in w.strifes)
                    {
                        if(s.began!=w.day) continue;
                        if(s.siege) sieges++; else battles++;
                        last=s;
                    }
                    foreach(var s in w.strifes) if(!s.siege) Assert.IsEmpty(s.first.Intersect(s.second));
                }
                Assert.IsNotNull(last);
                Assert.Greater(battles,4,"battles");Assert.Greater(sieges,4,"sieges");
                Assert.IsNotNull(Reload(w));
            }
        }
    }

    public partial class BattleTests
    {
        // Every new screen of the war on the map, in a state that shows as much as possible.
        IEnumerator WarTour(System.Action<string> seen)
        {
            IEnumerator Shot(string name){yield return null;yield return null;seen("war-"+name);}
            game.ChooseSlot(1);
            var w=game.World;
            w.unguided=true;w.day=23;w.quietUntil=999;w.marshal=true;w.renown=80;w.crowns=3000;w.cargo[0]=20;
            foreach(var l in w.lords){l.men=0;l.held=99;}
            void Place(int lord,int site,int men){var l=w.lords[lord];l.held=0;l.men=men;l.at=site;l.At=Marches.Map[site];}
            Place(0,9,30);Place(1,0,22);Place(2,0,18);Place(3,9,42);
            int fort=Enumerable.Range(0,Marches.Sites).First(i=>w.places[i].type!=SiteType.Village && !Marches.Capital(i) && w.places[i].owner==House.Thorn);
            w.places[fort].troops=20;Place(6,fort,50);w.pacts=new[]{0,0,0};
            w.here=0;w.Rest();
            w.foe=-1;w.ambush=0;w.bands.Clear();w.travelers.Clear();
            Press("Campaign");Press("Marches");
            yield return Shot("map");
            var fight=w.strifes.First(s=>!s.siege);
            w.here=fight.site;w.afield=false;Press("Marches");
            yield return Shot("fight");
            if(w.SiegeOf(fort)!=null){w.here=fort;w.afield=false;Press("Marches");yield return Shot("siege");}
            // A siege by enemies around a friendly place.
            int home=Enumerable.Range(0,Marches.Sites).First(i=>w.places[i].type!=SiteType.Village && !Marches.Capital(i) && w.places[i].owner==House.Tide);
            w.places[home].troops=20;Place(4,home,30);
            w.strifes.Add(new Strife{siege=true,site=home,began=w.day,attacker=House.Thorn,defender=House.Tide,At=Marches.Map[home]+Vector2.right*20});
            w.here=home;w.afield=false;Press("Marches");
            yield return Shot("besieged");
            w.strifes.Clear();w.lords[4].men=0;w.lords[4].held=99;w.here=0;
            Press("Council");
            yield return Shot("council");
            Press("The army");
            yield return Shot("army-home");
            Press("Call the lords");
            w.lords[2].follow=4;w.lords[2].called=0;
            Press("Back");Press("Council");Press("The army");
            yield return Shot("army-called");
            Press("Send them home");Press("Back");
            // Companions with land of their own.
            int land=Enumerable.Range(0,Marches.Sites).First(i=>!Marches.Capital(i));
            w.side=House.Free;w.healer=true;w.renown=130;w.places[land].owner=House.Free;w.fief[land]=true;w.here=land;w.afield=false;
            Press("Marches");Press("Holdings");
            yield return Shot("holdings");
            Press("Make ");Assert.AreEqual(18,w.VassalOf(0));Press("Holdings");
            yield return Shot("holdings-lord");
            Press("Marches");Press("Help");Press("Battles on the map");
            yield return Shot("help-battles");
            Press("Leading lords");
            yield return Shot("help-lords");
            Press("Back to the map");Press("Camp");
            Press("Custom");
        }

        [UnityTest]
        public IEnumerator TheWarOnTheMapCanBeShownInAnotherLanguage()
        {
            int language=Options.Language;float size=Options.Text;
            var missing=new System.Collections.Generic.SortedSet<string>();
            try
            {
                Options.Language=1;Options.Text=1.2f;
                yield return Reload();
                yield return WarTour(_=>missing.UnionWith(Words.Missing));
                foreach(string s in new[]{"One of your banners has fallen","An enemy banner has fallen","Your allies' second line is here","Your sergeants lead until you give an order"}) Words.Say(s);
                missing.UnionWith(Words.Missing);
                Assert.IsEmpty(missing,string.Join("\n",missing.Take(100)));
            }
            finally
            {
                Options.Language=language;Options.Text=size;
                Words.Choose(language);
            }
        }

        [UnityTest]
        public IEnumerator WarPreviews()=>Render(WarFrames);
        IEnumerator WarFrames()
        {
            yield return Reload();
            yield return WarTour(Capture);
            foreach(var (name,region) in new[]{("meadow",Region.Ford),("pass",Region.Pass)})
            {
                yield return Reload();
                game.Plan.goal=Goal.Rout;game.Plan.region=region;
                game.Plan.friends=new Roster(60,24,10,5);game.Plan.enemies=new Roster(60,25,10,5);
                game.Begin(false);
                yield return null;yield return null;
                Tick(60);yield return null;Capture("war-"+name+"-start");
                for(int i=0;i<18;i++){Tick(60);game.Player.Heal(200);}
                yield return null;
                void View(string shot,Vector3 from,Vector3 to){var eye=Camera.main.transform;eye.position=from;eye.LookAt(to);Capture("war-"+name+shot);}
                var mid=game.Field.Center+Vector3.up;
                View("-clash",mid+new Vector3(-24,9,-14),mid);
                View("-field",mid+new Vector3(0,62,-74),mid);
            }
        }

        [UnityTest]
        public IEnumerator FieldsGrowWithTheArmies()
        {
            float small=0;
            foreach(int side in new[]{12,60})
            {
                yield return Reload();
                game.Plan.goal=Goal.Rout;game.Plan.friends=new Roster(side/2,side/2);game.Plan.enemies=new Roster(side/2,side/2);
                game.Begin(false);
                Assert.IsTrue(game.Field.Open);
                Assert.Greater(game.Field.Opening,30,"Even small bands start far apart");
                if(side==12) small=game.Field.Radius;
                else Assert.Greater(game.Field.Radius,small+10);
                foreach(var u in game.Units)
                {
                    Assert.Less(Vector3.ProjectOnPlane(u.Position-game.Field.Center,Vector3.up).magnitude,game.Field.Radius);
                    Assert.Less(Mathf.Abs(u.Position.y-game.Field.Ground(u.Position).y),.3f,"Everyone stands on the ground");
                }
                Tick(60);
                Assert.IsTrue(game.Playing);
            }
        }

        [UnityTest]
        public IEnumerator AHundredASideAreDeployed()
        {
            game.Plan.goal=Goal.Rout;
            game.Plan.friends=new Roster(200,0);game.Plan.enemies=new Roster(200,0);
            game.Begin(false);
            Assert.AreEqual(BattlePlan.Most,game.Count(Company.Guard));
            Assert.AreEqual(BattlePlan.Most,game.Count(Company.Raider));
            Tick(30);
            Assert.IsTrue(game.Playing);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SoldiersCarryBannersAndCheer()
        {
            game.Plan.goal=Goal.Rout;game.Plan.friends=new Roster(20,4);game.Plan.enemies=new Roster(20,4);
            game.Begin(false);
            Assert.AreEqual(Skirmish.Banners(24),game.Units.Count(u=>u.Bearer && u.Team==Company.Guard));
            Assert.AreEqual(Skirmish.Banners(24),game.Units.Count(u=>u.Bearer && u.Team==Company.Raider));
            int cries=game.Cries;
            Tick(3);
            game.Issue(Group.All,Order.Charge,game.Player.Position);
            Assert.AreEqual(cries+1,game.Cries,"A charge begins with a shout");
            Assert.IsTrue(game.Units.Any(u=>u.Cheer>0));
            game.Issue(Group.All,Order.Charge,game.Player.Position);
            Assert.AreEqual(cries+1,game.Cries,"and not with two");

            var bearer=game.Units.First(u=>u.Bearer && u.Team==Company.Guard);
            var mate=game.Units.First(u=>!u.Bearer && u!=game.Player && u.Team==Company.Guard && (u.Position-bearer.Position).magnitude<Skirmish.FlagReach);
            float heart=mate.Courage;
            var foe=game.Units.First(u=>u.Team==Company.Raider);
            game.Damage(foe,bearer,999);
            Assert.IsFalse(bearer.Alive);
            Assert.Less(mate.Courage,heart-8,"A fallen banner shakes everyone near it");

            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToList()) if(u.Alive) game.Damage(game.Player,u,9999);
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.IsTrue(game.Units.Where(u=>u.Present && u.Team==Company.Guard && u!=game.Player).All(u=>u.Cheer>0));
            yield return null;yield return null;
        }

        [UnityTest]
        public IEnumerator HighGroundHelpsArchers()
        {
            game.Plan.goal=Goal.Rout;game.Plan.friends=new Roster(20,20);game.Plan.enemies=new Roster(20,20);
            game.Plan.region=Region.Pass;
            game.Begin(false);
            Assert.IsNotEmpty(game.Field.Hills);
            var hill=game.Field.Hills[0];
            var top=game.Field.Ground(new Vector3(game.Field.Center.x+hill.at.x,0,game.Field.Center.z+hill.at.y));
            Assert.Greater(top.y,game.Field.Ground(game.Field.Center).y+1.5f,"A hill stands above the field");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SoldiersWearEachOtherDownSlowly()
        {
            game.Plan.goal=Goal.Rout;game.Plan.friends=new Roster(4,0);game.Plan.enemies=new Roster(4,0);
            game.Begin(false);
            var ally=game.Units.First(u=>u!=game.Player && u.Team==Company.Guard);
            var enemy=game.Units.First(u=>u.Team==Company.Raider);
            Assert.AreEqual(Mathf.RoundToInt(100*Skirmish.Grind),game.Worn(ally,enemy,100));
            Assert.AreEqual(100,game.Worn(game.Player,enemy,100),"The captain strikes in full");
            Assert.AreEqual(100,game.Worn(enemy,game.Player,100),"and is struck in full");
            yield return null;
        }
    }
}
