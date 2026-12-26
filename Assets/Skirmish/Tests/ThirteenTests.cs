using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator ThirteenPreviews()=>Render(ThirteenFrames,"-companyPreviews");

        IEnumerator ThirteenFrames()
        {
            yield return Reload();
            Siege(Goal.Siege,new Roster(12,5),new Roster(12,8));
            Freeze(u=>true);
            game.TogglePause();Press("Field orders");Press("Siege duty");
            yield return null;Capture("thirteen-orders");
            Press("Resume");
            game.Player.Teleport(game.Field.Ladders[0].foot,0);
            game.Controls.Mount=true;Tick(2);
            game.Controls.Mount=true;Tick(125);
            game.Look(new Vector2(-90,0));Tick(12);
            Assert.IsTrue(game.Player.Perched);
            yield return null;Capture("thirteen-rampart");
            yield return Reload();
            Town(Goal.Hold,26,32);
            game.HitGate(2000);
            game.TogglePause();Press("Field orders");Press("Fall back to the inner gate");
            Tick(32);
            Assert.IsTrue(game.InStreet && game.Field.InnerHP>0);
            yield return null;Capture("thirteen-inner");
        }

        [UnityTest]
        public IEnumerator ThirteenAllyRecoversColors()
        {
            Skirmishers(new Roster(14,0),new Roster(6,0));
            var bearer=game.Units.First(u=>u.Team==Company.Guard && u.Bearer);
            var next=game.Units.First(u=>u.Team==Company.Guard && u.Job==Role.Infantry && !u.Bearer);
            Freeze(u=>u!=next);
            var spot=bearer.Position;
            game.Damage(Foe(),bearer,9999);
            game.Issue(Group.Foot,Order.Hold,spot);
            for(int i=0;i<170;i++){next.Teleport(spot,0);Tick(1);}
            Assert.AreEqual(1,game.DroppedStandards);
            for(int i=0;i<36;i++){next.Teleport(spot,0);Tick(1);}
            Assert.IsTrue(next.Bearer);
            Assert.Zero(game.DroppedStandards);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenSiegeFinalLine()
        {
            Town(Goal.Siege,35,28);
            FallBack();
            Assert.IsTrue(game.InStreet);
            Assert.AreEqual(360,game.Field.InnerHP);
            var p=game.Field.Point(0,-1.65f);
            game.Player.Teleport(p,0);
            game.Player.StartSwing();Tick(32);
            Assert.Less(game.Field.InnerHP,360);
            for(int i=0;i<18 && game.Field.InnerHP>0;i++){Tick(60);game.Player.StartSwing();}
            Tick(35);
            Assert.Zero(game.Field.InnerHP);
            Assert.Greater(game.Count(Company.Raider),0);
            Assert.Greater(game.Waiting(Company.Raider),0);
            // Street reserves keep entering from the back even after the door falls.
            for(int wave=0;wave<16 && game.Playing;wave++)
            {
                foreach(var u in game.Units.Where(u=>u.Present && u.Team==Company.Raider).ToArray())game.Damage(game.Player,u,9999);
                Tick(150);
            }
            Assert.Zero(game.Waiting(Company.Raider));
            Assert.AreEqual(Phase.Won,game.State);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenStairsAndTower()
        {
            Siege(Goal.Siege,new Roster(4,0),new Roster(7,2));Freeze(u=>true);
            var hero=game.Player;
            hero.Teleport(game.Field.Point(-10.4f,8.1f),0);
            game.Controls.Move=Vector2.down;Tick(38);
            Assert.IsTrue(hero.Perched);
            float half=hero.Position.y-game.Field.Center.y;
            Assert.That(half,Is.InRange(.9f,3.2f));
            Tick(72);
            game.Controls.Move=Vector2.left;Tick(380);
            Assert.AreEqual(-27,hero.Position.x-game.Field.Center.x,.15f);
            Assert.IsTrue(hero.Perched);
            game.Controls.Move=Vector2.right;
            for(int i=0;i<380 && hero.Position.x-game.Field.Center.x< -10.5f;i++)Tick(1);
            game.Controls.Move=Vector2.up;Tick(108);
            Assert.IsFalse(hero.Perched);
            Assert.IsTrue(game.Field.Inside(hero.Position));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenFallenEliteKeepsIdentity()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;w.troops=new Roster(3,0);
            w.troops.elites[0]=1;w.craft[2]=1;w.ambush=6;
            game.Depart(Operation.Ambush);
            var elite=game.Units.Single(u=>u.Service?.tier==2);
            game.Damage(Foe(),elite,9999);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray())game.Damage(game.Player,u,9999);
            Tick(100);
            Assert.AreEqual(2,w.troops.Recruits(0));
            Assert.Zero(w.troops.elites[0]);
            Assert.AreEqual(2,w.wounded.Single().tier);
            Assert.AreEqual(w.wounded[0].returns,elite.Service.returns);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenChampionship()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            Assert.IsFalse(w.Plan(Operation.Final,new BattlePlan()));
            Assert.IsTrue(w.Plan(Operation.Bout,new BattlePlan()));
            w.Finish(Operation.Bout,true,3,0,new Roster(0,0));
            Assert.IsFalse(w.CanEnterFinal);
            w.day=5;w.here=15;
            Assert.IsTrue(w.Plan(Operation.Bout,new BattlePlan()));
            w.Finish(Operation.Bout,true,3,0,new Roster(0,0));
            Assert.AreEqual(6,w.Points(0));Assert.IsTrue(w.CanEnterFinal);
            Assert.IsTrue(game.SaveWorld());game.ChooseSlot(1);w=game.World;
            int money=w.crowns;
            game.Depart(Operation.Final);
            Assert.AreEqual(Phase.Fighting,game.State);
            for(int round=0;round<3;round++)
            {
                var foe=game.Units.Single(u=>u.Present && u.Team==Company.Raider);
                Assert.AreEqual(w.ChallengerName(round),foe.Title);
                game.Damage(game.Player,foe,9999);
                for(int i=0;i<900 && game.Playing && game.Count(Company.Raider)==0;i++)Tick(1);
            }
            Assert.AreEqual(1,w.finalsWon);
            Assert.GreaterOrEqual(w.crowns,money+Marches.FinalPurse-20);
            Assert.IsFalse(w.CanEnterFinal);
            w.Finish(Operation.Final,true,3,0,new Roster(0,0));
            Assert.AreEqual(1,w.finalsWon);
            w.day=Marches.SeasonDays+1;w.NewSeason();
            Assert.AreEqual(0,w.Points(0));
            Assert.IsFalse(w.finalPlayed);Assert.IsFalse(w.CanEnterFinal);
            Assert.AreEqual(1,w.finalsWon);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenPersonalGrudges()
        {
            game.ChooseSlot(1);var w=game.World;
            FaceLord(w,4);var l=w.Foe;
            w.DuelResult(true);
            Assert.AreEqual(1,l.humiliated);Assert.IsTrue(l.Rivalry);
            Assert.IsFalse(w.Rematch);
            w.day+=4;Assert.IsTrue(w.Rematch);Assert.AreEqual(100,w.Acceptance);
            w.Decline();Assert.IsFalse(w.Rematch);
            w.foe=-1;w.prisoner=4;w.Keep();
            Assert.AreEqual(2,l.humiliated);
            w.FreeLord(4);Assert.IsFalse(l.Rivalry);
            Assert.AreEqual(1,l.mercy);
            Assert.IsTrue(game.SaveWorld());game.ChooseSlot(1);
            Assert.AreEqual(1,game.World.lords[4].mercy);
            Assert.IsFalse(game.World.lords[5].Remembers);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenServeInRanks()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            int before=w.troops.Total;
            w.gear.weapon=Weapon.Frostaxe;
            Assert.IsTrue(w.CanEnlist(2));
            w.merit=2;
            game.Depart(Operation.Service,false,2);
            Assert.IsTrue(game.UnderOrders);
            Assert.IsFalse(game.OrdersAvailable);
            Assert.AreNotEqual(Weapon.Frostaxe,game.Player.Gear.weapon);
            Assert.IsTrue(game.Units.Any(u=>u.Lord==2));
            Assert.IsFalse(game.Units.Any(u=>u.Service!=null || u.Champion>=0));
            Freeze(u=>true);
            Assert.AreEqual(Order.Hold,game.Orders(Group.Foot).Order);
            Tick(378);Assert.AreEqual(Order.Charge,game.Orders(Group.Foot).Order);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray())game.Damage(game.Player,u,2000);
            Tick(100);
            Assert.IsTrue(w.HasCommand);
            Assert.AreEqual(28,w.wagesEarned);
            Assert.AreEqual(before,w.troops.Total);
            Assert.AreEqual(Weapon.Frostaxe,w.gear.weapon);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenDesertersRetainKit()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            w.troops=new Roster(1,0);w.troops.elites[0]=1;
            w.RollCall();
            var s=w.roll.Single();s.kills=4;s.arms=new Loadout{weapon=Weapon.Stormhammer};
            w.morale=0;w.Rest();
            Assert.Zero(w.troops.Total);
            var b=w.bands.Single(a=>a.Deserters);
            Assert.AreSame(s,b.deserters[0]);
            Assert.IsTrue(game.SaveWorld());game.ChooseSlot(1);w=game.World;
            w.raid=w.bands.FindIndex(a=>a.Deserters);w.ambush=1;
            game.Depart(Operation.Ambush);
            var foe=game.Units.Single(u=>u.Team==Company.Raider);
            Assert.AreEqual(2,foe.Tier);
            Assert.AreEqual(s.Name,foe.Title);
            Assert.AreEqual(4,foe.Runaway.kills);
            Assert.AreEqual(Weapon.Stormhammer,foe.Gear.weapon);
            game.Damage(game.Player,foe,2000);Tick(100);
            Assert.IsFalse(w.bands.Exists(a=>a.Deserters));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenVeteranOath()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;w.troops=new Roster(5,0);w.ambush=9;
            game.Depart(Operation.Ambush);
            var soldier=game.Units.First(u=>u.Service!=null);
            var s=soldier.Service;
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).Take(3).ToArray())game.Damage(soldier,u,1000);
            Assert.AreEqual(3,s.kills);
            Assert.AreEqual(s.Name,soldier.Title);
            Assert.Contains(w.captain,s.captains);
            int size=w.Size;
            Assert.IsTrue(w.SwearIn(s.number));
            Assert.IsFalse(w.SwearIn(s.number));
            Assert.AreEqual(size,w.Size);
            Assert.AreEqual(4,w.troops.Total);
            Assert.IsTrue(game.SaveWorld());
            yield return Reload();
            game.ChooseSlot(1);w=game.World;
            Assert.IsNotNull(w,game.SaveProblem);
            w.ambush=9;game.Depart(Operation.Ambush);
            var friend=game.Units.Single(u=>u.Service!=null && u.Service.sworn);
            Assert.AreEqual(s.Name,friend.Title);
            Assert.AreEqual(2,friend.Service.battles);
            Assert.AreEqual(3,friend.Service.kills);
            Assert.AreEqual(s.arms.weapon,friend.Gear.weapon);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenVeteranRankAndRecovery()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;w.troops=new Roster(1,0);w.drill=2;w.crowns=400;
            w.RollCall();var recruit=w.roll.Single();recruit.battles=4;
            Assert.IsTrue(w.AdvanceRank(0,0,1));
            w.RollCall();
            Assert.AreSame(recruit,w.roll.Single());
            Assert.AreEqual(1,recruit.kind);Assert.AreEqual(1,recruit.tier);
            w.craft[2]=1;
            w.Finish(Operation.Patrol,true,0,0,new Roster(0,1));
            Assert.AreEqual(1,w.wounded.Count);
            Assert.AreEqual(w.wounded[0].returns,recruit.returns);
            w.RollCall();Assert.AreEqual(4,w.roll.Single().battles);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenBoardRampart()
        {
            Siege(Goal.Siege,new Roster(6,0),new Roster(6,4));
            Freeze(u=>true);
            var l=game.Field.Ladders[0];game.Player.Teleport(l.foot,0);
            game.Controls.Mount=true;Tick(2);
            game.Controls.Mount=true;Tick(125);
            Assert.IsTrue(game.Player.Perched);
            var enemy=game.Units.First(u=>u.Team==Company.Raider && u.Perched);
            enemy.Station(game.Field.Point(-10.6f,2.65f),Battlefield.WallTop);
            game.Look(new Vector2(90,0));Tick(10);
            Assert.IsTrue(game.Player.InArc(enemy),$"{game.Player.Position} vs {enemy.Position}");
            int health=enemy.Health;
            game.Player.StartSwing();Tick(28);
            Assert.Less(enemy.Health,health);
            game.Controls.Mount=true;Tick(1);
            Assert.IsFalse(game.Player.Perched);
            Assert.IsTrue(game.Field.Inside(game.Player.Position));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenAssaultRoutes()
        {
            Siege(Goal.Siege,new Roster(7,4),new Roster(8,0));
            Freeze(u=>u.Team==Company.Raider);
            game.AssignPost(Group.Foot,AssaultPost.Left);
            game.AssignPost(Group.Bows,AssaultPost.Cover);
            var l=game.Field.Ladders[0];
            for(int i=0;i<660 && !game.Units.Any(u=>u.OnLadder(l.foot));i++)Tick(1);
            Assert.IsTrue(game.Units.Any(u=>u.OnLadder(l.foot)));
            Assert.IsFalse(game.Units.Any(u=>u.OnLadder(game.Field.Ladders[1].foot)));
            game.AssignPost(Group.Foot,AssaultPost.Ram);
            game.Wreck(game.Ram.Position,0,999,Company.Raider);Tick(4);
            Assert.AreEqual(AssaultPost.Auto,game.Orders(Group.Foot).Post);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenInnerGate()
        {
            Town(Goal.Hold,26,36);
            Assert.IsFalse(game.CanYieldYard);
            game.HitGate(2000);
            Assert.IsTrue(game.YieldYard());
            Assert.IsTrue(game.InStreet && game.Field.InnerHP>0);
            var a=game.Field.Point(0,-4)+Vector3.up;
            var b=game.Field.Point(0,4)+Vector3.up;
            Assert.IsTrue(game.Field.Blocked(a,b));
            for(int i=0;i<2400 && game.Field.InnerHP>0;i++)Tick(1);
            Assert.Zero(game.Field.InnerHP);
            Assert.IsFalse(game.Field.Blocked(a,b));
            Assert.IsTrue(game.Playing);
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenReliefFromRoad()
        {
            game.ChooseSlot(1);var w=game.World;w.here=2;w.begun=true;
            var lord=w.lords[0];lord.house=w.side;lord.at=0;lord.men=8;lord.At=w.Spot+Vector2.left*60;
            game.Depart(Operation.Guard);
            Assert.AreEqual(0,game.Plan.relievingLord);
            Assert.IsFalse(game.Units.Any(u=>u.Lord==0));
            Freeze(u=>true);Tick(940);
            Assert.IsTrue(game.ReliefArrived);
            Assert.AreEqual(1,game.Units.Count(u=>u.Lord==0));
            Assert.AreEqual(9,game.Units.Count(u=>u.ReliefFor==0 && !game.Field.Inside(u.Position)));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenBannerRecovery()
        {
            Skirmishers(new Roster(14,0),new Roster(6,0));
            var flag=game.Units.First(u=>u.Team==Company.Guard && u.Bearer);
            var spot=flag.Position;
            game.Damage(Foe(),flag,900);
            Assert.AreEqual(1,game.DroppedStandards);
            Assert.IsFalse(flag.Bearer);
            game.Player.Teleport(spot,0);
            game.Controls.Mount=true;Tick(1);
            Assert.IsTrue(game.Player.Bearer);
            Assert.AreEqual(0,game.DroppedStandards);
            Assert.IsFalse(game.PickUpStandard(game.Player));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenWeaponsFromKit()
        {
            var p=game.Plan;
            p.deploy=true;
            var kit=FieldKit.Standard(Role.Infantry);
            kit.second=Carry.Pike;kit.third=FieldKit.Blade(Weapon.Mace);
            p.formation[0].field=kit;
            Skirmishers(new Roster(4,2),new Roster(6,0));
            var u=game.Units.First(x=>x.Team==Company.Guard && x.Job==Role.Infantry);
            game.TogglePause();Press("Field orders");Press("Blunt");Press("Resume");Tick(2);
            Assert.AreEqual(Weapon.Mace,u.Gear.weapon);
            game.WeaponOrder(Group.Foot,ArmOrder.Polearms);Tick(2);
            Assert.AreEqual(Weapon.Pike,u.Gear.weapon);
            game.WeaponOrder(Group.Foot,ArmOrder.Shields);Tick(2);
            Assert.IsTrue(u.ShieldUp);
            Assert.IsTrue(game.Units.Where(x=>x.Job==Role.Archer).All(x=>x.MeleeSlot==0));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThirteenWithdrawal()
        {
            game.ChooseSlot(1);
            var w=game.World;w.begun=true;w.ambush=12;w.troops=new Roster(6,3);
            game.Depart(Operation.Ambush);
            Freeze(u=>u.Team==Company.Raider);
            game.CoverRetreat(Group.Foot);
            Assert.IsTrue(game.Withdrawing);
            Assert.AreEqual(Order.Hold,game.Orders(Group.Foot).Order);
            Assert.AreEqual(Order.Retreat,game.Orders(Group.Bows).Order);
            Tick(580);
            Assert.IsTrue(game.Units.Any(u=>u.Job==Role.Archer && u.Team==Company.Guard && u.Routed));
            game.Player.Teleport(game.Field.Exit(game.Player.Position,true),0);
            Tick(1);
            Assert.AreEqual(1,w.tally.fled);
            Assert.AreEqual(0,w.wins);
            Assert.AreEqual(9,w.troops.Total);
            yield return null;
        }
    }
}
