using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        void Town(Goal goal,int ours,int theirs)
        {
            Siege(goal,new Roster(ours,0),new Roster(theirs,0),p=>{p.town=true;p.hall=false;p.region=Region.Hamlet;});
        }
        void FallBack()
        {
            Freeze(_=>true);
            TakeTheCourtyard();
            for(int i=0;i<32 && game.Playing && !game.InLastStand;i++){Tick(30);game.Player.Heal(200);}
        }

        [UnityTest]
        public IEnumerator StreetUsesTheGarrisonAndFillsVacancies()
        {
            Town(Goal.Siege,23,20);
            Assert.AreEqual(5,game.Waiting(Company.Raider));
            Assert.AreEqual(15,game.Count(Company.Raider));
            FallBack();
            Assert.True(game.InStreet,game.Mission);Assert.False(game.InHall);
            Assert.IsTrue(float.IsPositiveInfinity(game.Field.Ceiling));
            Assert.AreEqual(16,game.Count(Company.Raider));Assert.AreEqual(4,game.Waiting(Company.Raider));
            Assert.AreEqual(16,game.Count(Company.Guard));
            var f=game.Field;
            Assert.True(f.Blocked(f.Point(0,-5),f.Point(0,5)));
            Assert.False(f.Blocked(f.Point(4,-5),f.Point(4,5)));
            game.Damage(game.Player,game.Units.First(u=>u.Present && u.Team==Company.Raider),9999);
            Tick(360);
            Assert.AreEqual(16,game.Count(Company.Raider));Assert.AreEqual(3,game.Waiting(Company.Raider));
            for(int i=0;i<6 && game.Playing;i++)
            {
                foreach(var u in game.Units.Where(u=>u.Present && u.Team==Company.Raider).ToArray())game.Damage(game.Player,u,9999);
                Tick(150);
            }
            Assert.AreEqual(Phase.Won,game.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DefendingATownAndLosingASmallOne()
        {
            Town(Goal.Hold,16,20);
            StringAssert.StartsWith("Hold the town",game.Mission);
            Assert.AreEqual(4,game.Waiting(Company.Guard));
            FallBack();
            Assert.True(game.InStreet,game.Mission);
            Assert.Greater(game.Player.Position.z,game.Field.Center.z);
            yield return Reload();
            Town(Goal.Hold,7,18);
            Assert.Zero(game.Waiting(Company.Guard));
            FallBack();
            Assert.IsFalse(game.InStreet);
            Assert.IsFalse(game.Playing);
        }

        [UnityTest]
        public IEnumerator AStreetWatchLeavesFightersOnBothWings()
        {
            var roster=new Roster(12,6,1,1);
            roster.elites[0]=2;
            Siege(Goal.Siege,new Roster(19,0),roster,p=>{p.town=true;p.hall=false;});
            var line=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            Assert.AreEqual(5,line.Count(u=>u.Away));
            Assert.IsTrue(line.Take(2).All(u=>u.Present && u.Tier==2));
            Assert.True(line.Any(u=>u.Job==Role.Archer && u.Away && !u.Perched));
            Assert.True(line.Any(u=>u.Perched && u.Present));
            FallBack();
            Assert.True(game.InStreet);
            Assert.AreEqual(20,game.Count(Company.Raider)+game.Waiting(Company.Raider));
            Assert.False(line.Any(u=>u.Perched));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClearingTheYardDoesNotDefeatTheStreetGuard()
        {
            Town(Goal.Siege,16,16);
            var reserve=game.Units.Where(u=>u.Away).ToArray();
            Assert.AreEqual(4,reserve.Length);
            foreach(var u in game.Units.Where(u=>u.Present && u.Team==Company.Raider).ToArray())
                game.Damage(game.Player,u,9999);
            Assert.Zero(game.Count(Company.Raider));
            game.Field.Batter(9999);
            StringAssert.StartsWith("Secure the courtyard",game.Mission);
            FallBack();
            Assert.True(game.InStreet);
            Assert.AreEqual(4,game.Count(Company.Raider));
            Assert.True(reserve.All(u=>u.Present));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCompanyFightsThroughTheStreetWithoutItsCaptain()
        {
            foreach(var goal in new[]{Goal.Siege,Goal.Hold})
            {
                if(goal==Goal.Hold)yield return Reload();
                Town(goal,16,16);
                Freeze(_=>true);
                TakeTheCourtyard();
                var enemy=game.Units.First(u=>u.Team==Company.Raider && u.Present);
                game.Damage(enemy,game.Player,9999);
                if(goal==Goal.Hold)
                    foreach(var u in game.Units.Where(u=>u.Team==Company.Guard && u.Present).ToArray())
                        game.Damage(enemy,u,9999);
                for(int i=0;i<900 && game.Playing && !game.InStreet;i++)Tick(1);
                Assert.True(game.InStreet,goal+" "+game.State);
                Assert.True(game.Leaderless);
                Assert.False(game.Player.Alive);
                Assert.True(game.Watched && game.Watched.Present);
                Assert.AreEqual(goal==Goal.Hold?4:16,game.Count(Company.Guard));
                Assert.AreEqual(16,game.Count(Company.Raider));
                foreach(var u in game.Units.Where(u=>u.Team==Company.Raider && u.Present).ToArray())
                    game.Damage(game.Watched,u,9999);
                Tick(2);
                Assert.AreEqual(Phase.Won,game.State);
            }
        }

        [UnityTest]
        public IEnumerator StreetScreens()=>Render(StreetPictures,"-companyPreviews");
        IEnumerator StreetPictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();
                Town(lang==0?Goal.Siege:Goal.Hold,17,20);
                FallBack();Assert.True(game.InStreet);
                Tick(2);yield return null;Capture("street"+lang);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }

        IEnumerator PairedBattles(bool close)
        {
            bool active=Probe("-fieldTrials");
            foreach(var goal in new[]{Goal.Siege,Goal.Hold})
            {
                var trial=new TrialResults();
                var wins=new int[2];var alone=new int[2];var expired=new int[2];var changed=0;int reached=0;
                for(int i=0;i<12;i++)
                {
                    int previous=-1;
                    for(int version=0;version<2;version++)
                    {
                        yield return Reload();
                        var p=game.Plan;
                        p.town=true;p.hall=false;p.street=version==1;p.goal=goal;p.region=Region.Hamlet;
                        var inside=new Roster(10+i%3,5+i/3%2,1,1);
                        var outside=new Roster((goal==Goal.Hold?15:11)+i/6*4+i%2,5+i%3,2,1);
                        if(close)
                        {
                            if(goal==Goal.Siege)p.engines=Engines.None;
                            outside=new Roster((goal==Goal.Siege?12+i:7+i/2),4+i%3,1,1);
                        }
                        p.friends=goal==Goal.Hold?inside:outside;
                        p.enemies=goal==Goal.Hold?outside:inside;
                        game.Begin(false);
                        if(active)
                        {
                            trial.Fight(game,"town "+goal,i,version);
                            continue;
                        }
                        int result=0;
                        for(int j=0;j<240*60 && game.Playing;j++)
                        {
                            Tick(1);game.Player.Heal(200);
                            if(j%60==59 && game.Count(Company.Guard)+game.Waiting(Company.Guard)<=1)
                            {result=2;break;}
                        }
                        if(game.InStreet)reached++;
                        if(result==2)alone[version]++;
                        else if(game.State==Phase.Won){wins[version]++;result=1;}
                        else if(game.Playing){expired[version]++;result=3;}
                        if(version==1 && previous!=result)changed++;
                        previous=result;
                    }
                }
                if(active){trial.Report("town "+goal);continue;}
                Debug.Log($"## paired close={close} {goal} 12 pairs wins {wins[0]}/{wins[1]} alone {alone[0]}/{alone[1]} expired {expired[0]}/{expired[1]} entered {reached} different {changed}");
            }
        }
    }
}
