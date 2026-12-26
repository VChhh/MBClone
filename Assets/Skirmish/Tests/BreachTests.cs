using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        void Siege(Goal goal,Roster friends,Roster enemies,System.Action<BattlePlan> more=null)
        {
            game.Plan.goal=goal;game.Plan.friends=friends;game.Plan.enemies=enemies;
            more?.Invoke(game.Plan);
            game.Begin(false);
        }
        void Freeze(System.Func<Fighter,bool> who,float time=200){foreach(var u in game.Units) if(u!=game.Player && who(u)) u.Stun(time);}

        [UnityTest]
        public IEnumerator StonesOpenTheOldWall()
        {
            Siege(Goal.Siege,new Roster(14,0),new Roster(6,12));
            var f=game.Field;
            Vector3 a=f.Point(Battlefield.BreachX,-2),b=f.Point(Battlefield.BreachX,8);
            Assert.IsTrue(f.Blocked(a+Vector3.up,b+Vector3.up));
            var above=game.Units.Where(u=>u.Perched && f.OnBreach(u.Position.x)).ToArray();
            Assert.IsNotEmpty(above);
            Freeze(u=>u.Team==Company.Raider);
            int full=f.WallHP;
            game.Missiles.Lob(game.Player,f.Point(8,-17)+Vector3.up*3,f.Weak+Vector3.up*1.8f);
            Tick(150);
            Assert.AreEqual(full-Skirmish.StoneForce,f.WallHP,"The stone hits the old stretch");
            Assert.IsTrue(f.Closed);
            game.HitWall(full);
            Assert.IsTrue(f.Breached);Assert.IsFalse(f.Closed);
            Assert.Greater(f.GateHP,0);
            Assert.AreEqual("The wall is breached",game.Notice);
            Assert.IsTrue(above.All(u=>!u.Perched),"Its archers fall");
            Assert.IsFalse(f.Blocked(a+Vector3.up,b+Vector3.up));
            var route=new NavMeshPath();
            Assert.Less(Mathf.Abs(f.NextCorner(f.Point(10,-4),f.Point(6,12),route).x-f.Center.x-Battlefield.BreachX),4,"The way in leads through the gap");
            bool inside=false;
            for(int i=0;i<40 && !inside;i++)
            {
                Tick(30);game.Player.Heal(200);
                inside=game.Units.Any(u=>u!=game.Player && u.Present && u.Team==Company.Guard && !u.Climbing && f.Inside(u.Position) && u.Position.x-f.Center.x>12);
            }
            Assert.IsTrue(inside,"Soldiers use the breach");
            StringAssert.StartsWith("Secure the keep",game.Mission);
            // The gate still falls on its own.
            f.Batter(9999);
            Assert.IsFalse(f.Blocked(f.Point(0,-3)+Vector3.up,f.Point(0,10)+Vector3.up));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AWallThatWasShelledForDaysIsAlreadyOpen()
        {
            Siege(Goal.Siege,new Roster(4,0),new Roster(4,0),p=>{p.wall=0;p.gate=1.3f;});
            Assert.IsTrue(game.Field.Breached);
            Assert.IsFalse(game.Units.Any(u=>u.Perched),"Nobody stands on a wall that no longer keeps anyone out");
            yield return Reload();
            Siege(Goal.Siege,new Roster(4,0),new Roster(4,0),p=>p.wall=.5f);
            Assert.AreEqual(Battlefield.WallMax/2,game.Field.WallHP);
            Assert.IsTrue(game.Field.Closed);
        }

        [UnityTest]
        public IEnumerator EnginesCanBeDestroyed()
        {
            Siege(Goal.Siege,new Roster(16,6),new Roster(8,4),p=>p.gate=1.6f);
            var foe=game.Units.First(u=>u.Team==Company.Raider);
            int health=game.Ram.Health;
            game.Wreck(game.Ram.Position,1,100,Company.Guard);
            Assert.AreEqual(health,game.Ram.Health,"Nobody breaks their own engine");
            game.Wreck(game.Ram.Position,1,100,Company.Raider);
            Assert.AreEqual(health-100,game.Ram.Health);
            game.Wreck(game.Scorpion.Position,1,9999,Company.Guard);
            Assert.IsNull(game.Scorpion);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) u.Train(3000);
            for(int i=0;i<60 && !game.Tower.Docked;i++){Tick(60);game.Player.Heal(200);}
            Assert.IsTrue(game.Tower.Docked);
            for(int i=0;i<30 && !game.Units.Any(u=>u.Team==Company.Guard && u.Perched);i++) Tick(30);
            var top=game.Units.Where(u=>u.Team==Company.Guard && u.Perched).ToArray();
            Assert.IsNotEmpty(top);
            game.Wreck(game.Tower.Position,1,9999,Company.Raider);
            Assert.IsNull(game.Tower);
            Assert.AreEqual(2,game.Field.Ladders.Count);
            Assert.IsTrue(top.All(u=>!u.Perched && u.Position.y<game.Field.Ground(u.Position).y+1),"They fall with it");
            game.Wreck(game.Ram.Position,1,9999,Company.Raider);
            Assert.IsNull(game.Ram);
            Assert.AreEqual("The ram is destroyed",game.Notice);
            for(int i=0;i<20 && game.Playing;i++){Tick(30);game.Player.Heal(200);}
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCaptainCanBreakAnEngineWithABlade()
        {
            Siege(Goal.Hold,new Roster(2,0),new Roster(9,0));
            Freeze(_=>true);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) u.Teleport(game.Field.Point(-20+u.Slot*2,-24),0);
            int before=game.Engine.Health;
            game.Player.Teleport(game.Engine.Position+Vector3.back*2.2f,0);
            Physics.SyncTransforms();
            Aim(game.Engine.Position+Vector3.up);Tick(20);
            game.Controls.Heavy=true;Tick(1);Tick(70);
            Assert.AreEqual(before-34,game.Engine.Health);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StonesFallFromTheWall()
        {
            Siege(Goal.Hold,new Roster(2,8),new Roster(8,0));
            var foes=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            for(int i=0;i<foes.Length;i++) foes[i].Teleport(game.Field.Point(i==0?6:-22+i*2,i==0?1:-24),0);
            Freeze(u=>u.Team==Company.Raider);
            Freeze(u=>u.Team==Company.Guard,8);
            foes[0].Train(9000);
            var me=game.Player;
            me.Station(game.Field.Point(6,2.65f),Battlefield.WallTop);
            me.Draw(0,game.Arsenal);me.Bow=false;
            Physics.SyncTransforms();
            Tick(1);
            Assert.IsTrue(game.CanDrop);
            int health=foes[0].Health;
            Aim(foes[0].Position+Vector3.up);
            game.Controls.Attack=true;Tick(1);
            Assert.AreEqual(Skirmish.StonePile-1,game.Stones);
            Tick(80);
            Assert.Less(foes[0].Health,health,"It lands on whoever stands below");
            for(int i=0;i<40 && game.Stones==Skirmish.StonePile-1;i++) Tick(30);
            Assert.Less(game.Stones,Skirmish.StonePile-1,"The garrison throws them too");
            yield return null;
        }

        void TakeTheCourtyard()
        {
            var side=game.Stormers;
            game.Field.Batter(9999);
            foreach(var u in game.Units.Where(u=>u.Present && u.Team==side)) if(!u.Perched) u.Teleport(game.Field.Point(u.Slot%4-1.5f,13+u.Slot/4%3),0);
            if(side==Company.Guard) game.Player.Teleport(game.Field.Point(0,11),0);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator TheLastFightIsInTheGreatHall()
        {
            Siege(Goal.Siege,new Roster(12,4,2),new Roster(12,3));
            Assert.AreEqual(3,game.Waiting(Company.Raider),"The household never leaves the hall");
            Assert.AreEqual(12,game.Count(Company.Raider));
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).Skip(3).ToArray()) game.Damage(game.Player,u,9999);
            Freeze(u=>u.Team==Company.Raider);
            TakeTheCourtyard();
            for(int i=0;i<30 && !game.InHall;i++){Tick(30);game.Player.Heal(200);}
            Assert.IsTrue(game.InHall,game.State+" "+game.Mission);
            Assert.AreEqual(Phase.Fighting,game.State);
            Assert.LessOrEqual(game.Count(Company.Guard),8);
            Assert.Greater(game.Waiting(Company.Guard),0,"The rest wait at the door");
            Assert.GreaterOrEqual(game.Count(Company.Raider),3);
            Assert.IsFalse(game.Player.Mounted);
            foreach(var u in game.Units.Where(u=>u.Present))
            {
                var d=u.Position-game.Field.Center;
                Assert.Less(Mathf.Abs(d.x),7.1f);Assert.Less(Mathf.Abs(d.z),5.1f);
            }
            float floor=game.Field.Ground(game.Player.Position).y;
            for(int i=0;i<90 && game.Playing;i++)
            {
                Tick(30);game.Player.Heal(200);
                Assert.IsTrue(game.Units.Where(u=>u.Present).All(u=>Mathf.Abs(u.Position.y-floor)<2.5f),"Everybody stays in the room");
            }
            Assert.AreEqual(Phase.Won,game.State,game.Mission);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DefendersMakeALastStandAndTheEnemyMayGiveUp()
        {
            Siege(Goal.Hold,new Roster(6,0),new Roster(12,0));
            Freeze(_=>true);
            TakeTheCourtyard();
            for(int i=0;i<40 && !game.InHall;i++){Tick(30);game.Player.Heal(200);}
            Assert.IsTrue(game.InHall,game.State+" "+game.Mission);
            int foes=game.Count(Company.Raider)+game.Waiting(Company.Raider);
            Assert.AreEqual(12,foes);
            Assert.AreEqual(8,game.Count(Company.Raider),"No more fit through the door at once");
            Assert.Greater(game.Player.Position.z,game.Field.Center.z,"The captain has the far end");
            for(int i=0;i<8;i++)
            {
                game.Damage(game.Player,game.Units.First(u=>u.Present && u.Team==Company.Raider),9999);
                Tick(1);
            }
            Tick(1);
            Assert.AreEqual(Phase.Won,game.State,"Most of them are gone, and the others go home");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLastArchersCanOpenTheGateFromEitherSide()
        {
            foreach(var goal in new[]{Goal.Siege,Goal.Hold})
            {
                if(goal==Goal.Hold)yield return Reload();
                var bows=new Roster(0,4,0,1);
                var defenders=new Roster(8,0);
                Siege(goal,goal==Goal.Siege?bows:defenders,goal==Goal.Hold?bows:defenders,
                    p=>{p.engines=Engines.None;p.hall=false;p.town=true;});
                Freeze(u=>u.Team!=game.Stormers);
                game.HitGate(game.Field.GateHP-12);
                for(int i=0;i<1200 && game.Field.Closed;i++)Tick(1);
                Assert.False(game.Field.Closed,goal+" "+game.Mission);
            }
        }

        [UnityTest]
        public IEnumerator SiegesWithoutAHallEndInTheCourtyard()
        {
            Siege(Goal.Siege,new Roster(12,0),new Roster(8,0),p=>p.hall=false);
            Assert.AreEqual(8,game.Count(Company.Raider));Assert.AreEqual(0,game.Waiting(Company.Raider));
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).Skip(1).ToArray()) game.Damage(game.Player,u,9999);
            Freeze(u=>u.Team==Company.Raider);
            TakeTheCourtyard();
            for(int i=0;i<40 && game.Playing;i++){Tick(30);game.Player.Heal(200);}
            Assert.AreEqual(Phase.Won,game.State);
            Assert.IsFalse(game.InHall);
            yield return null;
        }
    }
}
