using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        [Test]
        public void ScoutsAndDarknessHelpAgainstPassingBands()
        {
            int ByDay(int hour,int horses,int scouting)
            {
                int spotted=0;
                for(int seed=0;seed<100;seed++)
                {
                    var w=new Marches();
                    HideParty(w,seed);
                    w.hour=hour;w.herd=horses;w.craft[3]=scouting;
                    w.LieInWait();
                    Assert.True(w.ambush>0);
                    if(!w.Opportunity)spotted++;
                }
                return spotted;
            }
            int light=ByDay(8,0,0),dark=ByDay(21,0,0),herd=ByDay(8,10,0),trained=ByDay(8,0,3);
            Debug.Log($"## tune seen per 100 day {light}, night {dark}, 10 horses {herd}, scout 3 {trained}");
            Assert.Less(dark,light);
            Assert.Less(trained,light);
            Assert.Greater(herd,light);
        }

        [Test]
        public void AWeekOfMilitiaServiceOverlapsAPlotAndAnAmbition()
        {
            var w=QuietSeason();
            RivalHouses(w);
            w.fief[0]=true;w.Site.prosperity=3;
            int pay=w.Wages,food=w.Food;
            w.Pursue(Ambition.Estate);
            w.CallMilitia(0);
            w.Sow(w.Targets(Intrigue.War).Single());
            int demand=w.Rations;
            Assert.AreEqual(9,w.MilitiaCount);
            for(int i=1;i<=8;i++)
            {
                w.Rest();
                if(i==2 || i==7)
                {
                    var path=Chronicle.PathFor(2);
                    Chronicle.Save(path,w);
                    w=Chronicle.Read(path);
                }
                Assert.AreEqual(i+1,w.day);
                Assert.AreEqual(i<3,w.Plotting);
                Assert.AreEqual(i<8?9:0,w.MilitiaCount);
                Assert.AreEqual(i>=7,w.Achieved(Ambition.Estate));
                Assert.AreEqual(i*demand,food-w.Food);
                Assert.AreEqual(pay,w.Wages);
                if(i<8)Assert.Zero(w.Yield(0));
            }
            Assert.AreEqual(10,w.intrigueAfter);
            Assert.True(w.Yield(0)>0 && !w.MayCall(0));
            Assert.AreEqual(1,w.news.Count(n=>n.Contains("Ambition fulfilled")));
            Debug.Log($"## tune day {w.day} food spent {food-w.Food}, daily {demand} now {w.Rations}, wages {pay}, plot again {w.intrigueAfter}, muster again {w.musterAgain[0]}");
        }

        [UnityTest]
        public IEnumerator AnActiveCaptainDuelsAtThreeLevelsOfVigor()
        {
            foreach(bool guard in new[]{false,true})
            for(int i=0;i<3;i++)
            {
                if(i>0 || guard)yield return Reload();
                if(guard)Chronicle.Save(Chronicle.PathFor(i+1),new Marches());
                game.ChooseSlot(i+1);
                var w=game.World;
                FaceLord(w);w.challenge=true;
                int start=w.vigor=new[]{100,65,30}[i];
                game.Depart(Operation.Meet);
                Assert.True(game.Challenging);
                var rival=game.Challenger;
                var captain=new FootCaptain();
                int steps=0;
                while(game.Challenging && steps<46*60)
                {
                    captain.Play(game);
                    // Defend first, then counter after the lord's swing.
                    if(guard && (rival.WindingUp || rival.Cooldown<.25f))
                    {
                        game.Controls.Aim=true;
                        game.Controls.Attack=game.Controls.Heavy=false;
                    }
                    Tick(1);steps++;
                }
                Assert.True(game.Playing && !game.Challenging);
                Assert.True(rival.Alive && game.Player.Alive);
                Assert.Zero(game.Kills);
                Assert.AreEqual(w.renown==73?start:Mathf.Max(20,start-35),w.vigor);
                Debug.Log($"## tune duel guard={guard} {start} to {w.vigor}, won {w.renown==73}, duration {steps*Dt:0.0}s, lord {rival.Health}/{rival.MaxHealth}");
            }
        }

        [UnityTest]
        public IEnumerator DefendVillageWithStakesInEveryLane()
        {
            for(int i=0;i<3;i++)
            {
                if(i>0)yield return Reload();
                var p=game.Plan;
                p.goal=Goal.Defend;p.region=Region.Hamlet;p.ground=20+i;
                p.rows=new[]{(Lane)i,(Lane)((i+1)%3),(Lane)((i+2)%3)};
                Skirmishers(new Roster(4,2),new Roster(5,0,3));
                var field=game.Field;
                for(int row=0;row<3;row++)
                {
                    var high=field.RowCenter(row)+Vector3.up;
                    float x=high.x-field.Center.x;
                    if(p.rows[row]==Lane.Right)Assert.Greater(x,6);
                    if(p.rows[row]==Lane.Left)Assert.Less(x,-6);
                    if(p.rows[row]==Lane.Centre)Assert.Less(Mathf.Abs(x),6);
                    Assert.False(field.Blocked(high-Vector3.right*3.5f,high+Vector3.right*3.5f,.5f));
                }
                Assert.False(game.Units.Any(u=>u.Present && field.Spiked(u.Position)));
                var captain=new FootCaptain();
                for(int step=0;step<120*60 && game.Playing;step++){captain.Play(game);Tick(1);}
                Debug.Log($"## tune village {i} {game.State} {game.Elapsed:0.0}s, rows {field.RowCenter(0)-field.Center} {field.RowCenter(1)-field.Center} {field.RowCenter(2)-field.Center}");
                Assert.False(game.Playing);
            }
        }
    }
}
