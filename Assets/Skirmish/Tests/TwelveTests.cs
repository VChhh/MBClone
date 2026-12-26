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
        public IEnumerator TwelveExchange()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;w.healer=true;
            Assert.False(w.SeizeCompanion(0,3));w.Injured(0);
            Assert.True(w.SeizeCompanion(0,3));Assert.False(w.Fit(0));
            w.captives=6;w.chainsOf=(int)House.Thorn;w.chains=new Roster(4,2);
            Assert.True(game.SaveWorld());game.ChooseSlot(1);w=game.World;
            Assert.AreEqual(4,w.heroes[0].heldBy);
            Assert.False(w.ExchangePrisoners(4,0,-1));
            Assert.True(w.ExchangePrisoners(3,0,-1));
            Assert.False(w.ExchangePrisoners(3,0,-1));
            Assert.AreEqual(2,w.captives);Assert.AreEqual(2,w.Chained.Total);
            Assert.AreEqual(0,w.heroes[0].heldBy);
            w.lords[3].bound=6;w.troops=new Roster(3,0);
            Assert.True(w.ExchangePrisoners(3,-1,-1));
            Assert.AreEqual(0,w.captives);Assert.AreEqual(0,w.Chained.Total);
            var captive=w.lords[4];captive.held=6;captive.cell=2;
            Assert.False(w.ExchangePrisoners(3,-1,4));
            captive.cell=1;
            Assert.True(w.ExchangePrisoners(3,-1,4));
            Assert.AreEqual(0,w.lords[3].bound);Assert.AreEqual(0,captive.cell);
            Assert.AreEqual(9,w.troops.Total);Assert.False(w.ExchangePrisoners(3,-1,4));
            Assert.True(w.SeizeCompanion(0,3));
            w.day+=8;Assert.True(game.SaveWorld());game.ChooseSlot(1);
            Assert.AreEqual(0,game.World.heroes[0].heldBy);
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveLossAndRescue()
        {
            game.ChooseSlot(1);var w=game.World;FaceLord(w,3);w.answered=true;w.scout=true;
            game.Depart(Operation.Meet);Freeze(u=>true);
            var friend=game.Units.First(u=>u.Champion==1);
            game.Damage(Foe(),friend,9999);
            foreach(var ally in game.Units.Where(u=>u.Present && u.Team==Company.Guard).ToArray())
                game.Damage(Foe(),ally,9999);
            Tick(100);
            Assert.AreEqual(4,w.heroes[1].heldBy,w.message);
            Assert.False(w.Fit(1));Assert.False(w.FreeCompanion(1));
            FaceLord(w,3);w.answered=true;
            Assert.True(w.Plan(Operation.Meet,new BattlePlan()),w.message);
            w.Finish(Operation.Meet,true,4,0,new Roster(0,0));
            Assert.AreEqual(0,w.heroes[1].heldBy);
            yield break;
        }

        [Test]
        public void TwelveSiegeAgreements()
        {
            foreach(bool pay in new[]{false,true})
            {
                var w=new Marches{here=5,troops=new Roster(27,0),crowns=900,quietUntil=200};
                foreach(var l in w.lords)l.held=10;
                w.Encamp();w.Site.troops=9;
                int dest=w.RetreatSite;
                Assert.GreaterOrEqual(dest,0);w.places[dest].troops=0;
                Assert.False(w.Accepts(Passage.MarchOut));
                int cost=w.EvacuationCost;
                w.crowns=cost-1;Assert.False(w.Negotiate(Passage.Evacuate));
                w.crowns=900;w.campDays=1;
                var offer=pay?Passage.Evacuate:Passage.MarchOut;
                Assert.True(w.Negotiate(offer),w.message);
                Assert.AreEqual(w.side,w.Site.owner);
                Assert.AreEqual(pay?0:9,w.places[dest].troops);
                Assert.False(w.Besieging);Assert.IsEmpty(w.haul);
                Assert.AreEqual(1,w.tally.conquered);
                int money=w.crowns;
                Assert.False(w.Negotiate(offer));Assert.AreEqual(money,w.crowns);
                if(pay)Assert.LessOrEqual(money,900-cost);
            }
        }

        [UnityTest]
        public IEnumerator TwelveRecovery()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;w.ambush=22;
            game.Depart(Operation.Ambush);Freeze(u=>true);
            var enemies=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            var cavalry=enemies.Where(u=>u.Mounted).ToArray();
            Assert.GreaterOrEqual(cavalry.Length,2);
            foreach(var rider in cavalry.Skip(1))game.Damage(game.Player,rider,9999,zone:Zone.Mount);
            var mount=cavalry[0].Gear;
            foreach(var u in enemies)game.Damage(game.Player,u,9999);
            Tick(90);
            Assert.True(w.fieldLoot,w.message);
            Assert.AreEqual(1,w.haul.Count(i=>i.slot==3));
            Assert.True(w.haul.Any(i=>i.slot==3 && i.grade==mount.breedGrade && i.index==(int)mount.breed));
            Assert.True(w.haul.Any(i=>i.slot==0 && i.index==(int)enemies[0].Gear.weapon && i.grade==enemies[0].Gear.weaponGrade));
            Assert.True(w.haul.Any(i=>i.slot==2 && i.index==(int)enemies[0].Gear.mail));
            int n=w.haul.Count;
            Assert.True(game.SaveWorld());game.ChooseSlot(1);w=game.World;
            Assert.AreEqual(n,w.haul.Count);
            while(w.pack.Count<Marches.PackSize)w.pack.Add(new Item(0,0,Grade.Worn));
            w.Claim(0);Assert.AreEqual(n,w.haul.Count);
            w.pack.RemoveAt(0);w.Claim(0);Assert.AreEqual(n-1,w.haul.Count);
            Assert.AreEqual(3,w.pack.Last().slot);
            w.Divide();Assert.AreEqual(0,w.shares);Assert.IsEmpty(w.haul);
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveAlliedHorn()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;w.ambush=11;
            var lord=w.lords[0];lord.at=1;lord.At=w.Spot+Vector2.left*50;lord.men=22;
            for(int i=1;i<w.lords.Length;i++)w.lords[i].held=2;
            game.Depart(Operation.Ambush);Freeze(u=>true);
            lord.follow=1;Assert.False(game.RequestArmy());lord.follow=0;
            Assert.AreEqual(0,game.AvailableArmy);
            game.TogglePause();Press("Field orders");Press("Request aid");
            Assert.True(game.Playing);Assert.AreEqual(0,game.Plan.relievingLord);Assert.False(game.RequestArmy());
            Tick(470);Assert.False(game.ReliefArrived);
            Tick(422);Assert.True(game.ReliefArrived);
            var relief=game.Units.Where(u=>u.ReliefFor==0).ToArray();
            Assert.AreEqual(13,relief.Length);Assert.AreEqual(1,relief.Count(u=>u.Lord==0));
            Assert.False(game.RequestArmy());
            game.Damage(Foe(),relief.Last(),9999);
            foreach(var e in game.Units.Where(u=>u.Team==Company.Raider).ToArray())game.Damage(game.Player,e,9999);
            Tick(60);Assert.AreEqual(21,lord.men);
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveServiceTerm()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            w.JoinCampaign(2);Assert.True(w.OnCampaign);
            Assert.False(w.Plan(Operation.Patrol,new BattlePlan()));
            w.LeaveHost();Assert.False(w.OnCampaign);
            w.JoinCampaign(2);w.lords[2].men=45;
            foreach(var other in w.lords)if(other.house!=w.lords[2].house)other.held=10;
            int original=w.pack.Count;
            for(int i=0;i<5;i++)
            {
                Assert.True(w.CanEnlist(2),w.message);
                Assert.True(w.Plan(Operation.Service,new BattlePlan(),2));
                w.Finish(Operation.Service,i<4,0,0,new Roster(0,0),i==0);
                Assert.True(game.SaveWorld());game.ChooseSlot(1);w=game.World;
                if(i<4){Assert.True(w.OnCampaign,w.message+" lord "+w.lords[2].at+" at "+w.here+" held "+w.lords[2].held+" foe "+w.foe);Assert.AreEqual(i+1,w.served);}
            }
            Assert.False(w.OnCampaign);Assert.AreEqual(5,w.tours);
            Assert.AreEqual(3,w.merit);Assert.True(w.HasCommand);
            Assert.AreEqual(original+1,w.pack.Count);Assert.AreEqual(Grade.Fine,w.pack.Last().grade);
            yield break;
        }

        [UnityTest] public IEnumerator TwelveBold()=>OpeningOf(5,Stance.Press);
        [UnityTest] public IEnumerator TwelveKind()=>OpeningOf(6,Stance.Hold);
        [UnityTest] public IEnumerator TwelveProud()=>OpeningOf(4,Stance.Flank);
        [UnityTest] public IEnumerator TwelveTrap()=>OpeningOf(3,Stance.Hold);

        IEnumerator OpeningOf(int id,Stance wanted)
        {
            game.ChooseSlot(1);var w=game.World;FaceLord(w,id);
            w.answered=true;w.lords[id].men=18;w.trial=Temper.Veteran;
            game.Depart(Operation.Meet);
            Assert.AreEqual(Marches.NatureOf(id),game.EnemyNature,w.message);
            Assert.AreEqual(wanted,game.Stance);
            if(id==3){Freeze(u=>true);Tick(1860);Assert.AreEqual(Stance.Press,game.Stance);}
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveEscortAndMemorial()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            w.troops=new Roster(6,0);w.troops.elites[0]=5;w.RollCall();
            var elites=w.roll.Where(s=>s.tier==2).ToArray();
            Assert.False(w.GuardDuty(w.roll.First(s=>s.tier==0).number));
            foreach(var e in elites.Take(4))Assert.True(w.GuardDuty(e.number));
            Assert.False(w.GuardDuty(elites[4].number));
            w.ambush=6;game.Depart(Operation.Ambush);
            Assert.AreEqual(4,game.Units.Count(u=>u.Escort>=0));
            Assert.AreEqual(6,game.Units.Count(u=>u.Service!=null));
            Freeze(u=>u.Team==Company.Raider);
            var guard=game.Units.First(u=>u.Escort==0);
            game.Player.Teleport(game.Field.Point(10,-8),0);
            for(int i=0;i<480 && Vector3.Distance(guard.Position,game.Player.Position)>=4;i++)Tick(1);
            Assert.Less(Vector3.Distance(guard.Position,game.Player.Position),5);
            var s=guard.Service;s.kills=5;
            game.Damage(Foe(),guard,9999);
            foreach(var e in game.Units.Where(u=>u.Team==Company.Raider).ToArray())game.Damage(game.Player,e,9999);
            Tick(60);
            Assert.AreEqual(1,w.memorial.Count);
            Assert.AreEqual(s.number,w.memorial.Single().id);
            Assert.False(w.roll.Contains(s));
            Assert.True(game.SaveWorld());game.ChooseSlot(1);
            Assert.AreEqual(5,game.World.memorial.Single().kills);
            Assert.AreEqual(3,game.World.roll.Count(v=>v.guard));
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveSharedCommand()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            w.healer=w.scout=true;w.formation[0].leader=1;w.formation[1].leader=2;
            int mood=w.heroes[0].mood;
            w.ShareBattle(0,1,true,false,false);w.ShareBattle(1,0,true,false,false);
            Assert.AreEqual(4,w.Bond(0,1));Assert.Greater(w.heroes[0].mood,mood);
            for(int i=0;i<3;i++)w.ShareBattle(0,1,false,false,true);
            Assert.LessOrEqual(w.Bond(0,1),-3);Assert.Less(w.heroes[0].mood,mood);
            Assert.True(game.SaveWorld());game.ChooseSlot(1);
            Assert.AreEqual(5,game.World.Together(1,0));
            Assert.AreEqual(-5,game.World.Bond(1,0));
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveInspectBeforeBattle()
        {
            game.Plan.inspect=true;
            Skirmishers(new Roster(6,3),new Roster(9,1));
            Assert.True(game.Inspecting);
            var enemy=Foe();var start=enemy.Position;var p=game.Player.Position;
            game.Controls.Move=Vector2.right;Tick(75);game.Controls.Move=Vector2.zero;
            Assert.Greater(Vector3.Distance(p,game.Player.Position),2);
            Assert.AreEqual(start,enemy.Position);Assert.Zero(game.Elapsed);
            game.Controls.Mount=true;Tick(1);
            Assert.AreEqual(Order.Hold,game.Orders(Group.Foot).Order);
            Assert.IsTrue(game.Units.Where(u=>u.Job==Role.Infantry && u.Team==Company.Guard)
                .All(u=>u.Position.z<game.Field.Center.z && Vector3.Distance(game.Player.Position,u.Position)<10));
            game.TogglePause();Press("Field orders");Press("Division");Press("Place division");
            Assert.AreEqual(Order.Hold,game.Orders(Group.Bows).Order);Assert.Zero(game.Elapsed);
            game.Controls.Attack=true;Tick(1);game.Controls.Attack=false;Tick(3);
            Assert.False(game.Inspecting);Assert.Greater(game.Elapsed,0);
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveSpearLine()
        {
            var p=game.Plan;p.deploy=true;
            var kit=FieldKit.Standard(Role.Infantry);kit.second=Carry.Pike;p.formation[0].field=kit;
            Skirmishers(new Roster(6,0),new Roster(0,0,3));
            Freeze(u=>u.Team==Company.Raider,.15f);
            game.TogglePause();Press("Field orders");Press("Brace spears");Press("Resume");
            var d=game.Orders(Group.Foot);
            Assert.True(d.Spears);Assert.Less(d.Offset(3,6).z,d.Offset(0,6).z);
            var row=game.Units.Where(u=>u.Team==Company.Guard && u.Job==Role.Infantry).ToArray();
            foreach(var u in row)u.Teleport(d.Point+d.Offset(u.Slot,6),0);
            Foe().Teleport(d.Point+Vector3.forward*7,180);
            Tick(12);
            Assert.True(row.All(u=>u.Braced && u.Gear.weapon==Weapon.Pike));
            var rider=Foe();
            int health=rider.Ride.Health,foot=row.Sum(u=>u.Health);
            RunIn(rider,row.First(u=>u.Slot==1),true);
            Assert.Less(rider.Ride.Health,health);
            Assert.Positive(rider.Stagger);
            Assert.AreEqual(foot,row.Sum(u=>u.Health));
            Assert.Zero(game.DivisionsShaken);
            game.Issue(Group.All,Order.Charge,game.Player.Position);
            Assert.False(d.Spears);
            yield break;
        }

        [UnityTest]
        public IEnumerator TwelveDefendPosts()
        {
            Siege(Goal.Hold,new Roster(8,6),new Roster(16,2));
            Freeze(u=>u.Team==Company.Raider);
            game.TogglePause();Press("Field orders");Press("Defense");Press("Resume");
            Assert.AreEqual(Defense.Gate,game.Orders(Group.Foot).Guard);
            game.PostDefense(Group.Bows,Defense.Towers);
            game.PostDefense(Group.Foot,Defense.Left);
            Assert.AreEqual(game.Field.Ladders[0].landing.x,game.Orders(Group.Foot).Point.x,.1f);
            Tick(440);
            Assert.IsTrue(game.Units.Any(u=>u.Team==Company.Guard && u.Perched && Mathf.Abs(u.Position.x-game.Field.Center.x)>23));
            game.PostDefense(Group.Foot,Defense.Reserve);
            Assert.Greater(game.Orders(Group.Foot).Point.z,game.Field.Center.z+11);
            game.Issue(Group.All,Order.Follow,game.Player.Position);
            Assert.AreEqual(Defense.Free,game.Orders(Group.Bows).Guard);
            yield break;
        }
    }
}
