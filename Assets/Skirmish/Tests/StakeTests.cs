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
        public void StakesAreForThoseWhoWaitAndCostOneTimber()
        {
            var w=new Marches();
            var p=new BattlePlan();
            Assert.False(w.CanPlace(Operation.Patrol));
            w.here=1;
            Assert.True(w.CanPlace(Operation.Guard));
            w.here=0;
            Assert.False(w.CanPlace(Operation.Guard));
            w.afield=true;w.foe=2;
            Assert.False(w.CanPlace(Operation.Meet));
            w.attacked=true;
            Assert.True(w.CanPlace(Operation.Meet));
            w.foe=-1;w.hunted=true;w.ambush=8;
            Assert.False(w.CanPlace(Operation.Ambush));
            w.hunted=false;w.cargo[3]=0;
            w.stakeRows=new Lane[3];
            Assert.False(w.Plan(Operation.Ambush,p));
            w.stakeRows=new Lane[3];w.cargo[3]=1;
            Assert.False(w.Send(Operation.Ambush));
            Assert.True(w.Plan(Operation.Ambush,p));
            Assert.Zero(w.cargo[3]);Assert.False(p.camp);Assert.AreEqual(3,p.rows.Length);
            w.BreakOff(Operation.Ambush,2,0,new Roster(0,0),93);
            Assert.True(w.Plan(Operation.Ambush,p));
            Assert.Null(p.rows);Assert.Zero(w.cargo[3]);
        }

        [UnityTest]
        public IEnumerator SharpRowsStopBothSidesWithoutShelter()
        {
            game.Plan.rows=new Lane[3];
            Skirmishers(new Roster(0,0),new Roster(1,0,1));
            var f=game.Field;
            var at=f.RowCenter(2);
            Assert.False(f.Sheltered(at+Vector3.forward*4,at-Vector3.forward*2));
            Assert.False(f.Blocked(at+Vector3.up+Vector3.forward*4,at+Vector3.up-Vector3.forward*3));
            var foe=game.Units.First(u=>u.Mounted);
            game.Player.Mount(true);
            foreach(var rider in new[]{game.Player,foe})
            {
                // Direct the horse into the points, bypassing automatic steering.
                rider.Teleport(f.Ground(at+Vector3.forward*8+Vector3.right*(rider==foe?2:-2)),180);
                int hp=rider.Ride.Health;
                rider.Move(Vector3.back*8,Vector3.back,.84f,f);
                game.RideContact(rider,Dt);
                Assert.Less(rider.Ride.Health,hp,rider.Team.ToString()+" "+(rider.Position-at));
                Assert.Positive(rider.Stagger);
                Assert.AreEqual(0,rider.Motion.magnitude);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SoldiersAndRidersFindAWayAroundTheRows()
        {
            game.Plan.rows=new Lane[3];
            Skirmishers(new Roster(0,0),new Roster(1,0,1));
            var f=game.Field;
            var foe=game.Units.First(u=>u.Mounted);
            var foot=game.Units.First(u=>u.Team==Company.Raider && !u.Mounted);
            var row=f.RowCenter(0);
            game.Player.Teleport(f.Ground(row-Vector3.forward*7),0);
            int hp=foe.Ride.Health;
            foe.Teleport(f.Ground(row+Vector3.forward*19),180);
            foot.Teleport(f.Ground(row+Vector3.forward*16+Vector3.right),180);
            bool ridden=false,walked=false;
            for(int i=0;i<1200 && !(ridden && walked);i++)
            {
                Tick(1);game.Player.Heal(200);
                ridden|=foe.Position.z<row.z-1;
                walked|=foot.Position.z<row.z-1;
            }
            Assert.AreEqual(hp,foe.Ride.Health);
            Assert.True(ridden,"Rider "+(foe.Position-row)+" "+foe.Brain.Intent);
            Assert.True(walked,"Foot "+(foot.Position-row)+" "+foot.Brain.Intent);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StakeScreens()=>Render(StakePictures,"-companyPreviews");
        IEnumerator StakePictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();game.ChooseSlot(lang+1);
                var w=game.World;w.begun=true;w.ambush=16;w.cargo[3]=1;w.drilled=true;
                Hud.Chart();Press("Set stakes");
                Press("Move here");yield return null;Capture("placement"+lang);
                Press("Fight   /   1 timber");
                Assert.True(game.Playing);Assert.True(game.Plan.rows.Any(a=>a!=Lane.Right));
                Assert.True(game.Plan.rows.Count(a=>a==Lane.Right)==2);
                Tick(2);yield return null;Capture("stakes"+lang);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }
    }
}
