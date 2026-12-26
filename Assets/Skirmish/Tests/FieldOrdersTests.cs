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
        public IEnumerator CommandAndRoadPreviews()=>Render(OrdersFrames,"-companyPreviews");
        IEnumerator OrdersFrames()
        {
            yield return Reload();
            Press("Options");Press("Controls");
            yield return null;Capture("seven-controls");
            Press("Done");Press("Custom battle");Press("Set formation");
            Press("Keep together");Press("Keep together");
            yield return null;Capture("seven-ranks");
            Press("Apply deployment");
            game.Plan.friends=new Roster(8,6,5,3);
            game.Begin(false);
            game.Controls.Tactics=true;game.Controls.Salvo=true;Tick(10);
            yield return null;Capture("seven-commands");
            yield return Reload();
            Siege(Goal.Hold,new Roster(12,5,4),new Roster(24,9),p=>{p.town=true;p.raidWorks=true;});
            Tick(35);
            yield return null;Capture("seven-raid");
            yield return Reload();
            var t=CaravanAtRoad(true);
            game.World.bands.Add(new Band{men=9,At=t.At+Vector2.right*45});
            game.World.greet=Marches.RoadBase+t.id;
            Hud.Chart();
            yield return null;Capture("seven-traders");
            Press("Defend caravan");
            Assert.IsTrue(game.Playing);
            game.Controls.Tactics=true;Tick(10);
            yield return null;Capture("seven-caravan");
        }

        [UnityTest]
        public IEnumerator OrdersAndMarchDirectionSurviveReload()
        {
            game.ChooseSlot(1);
            var w=game.World;w.begun=true;w.quietUntil=500;
            w.bands.Clear();w.drilled=true;
            w.formation[0].CycleDetail();w.formation[2].CycleDetail();
            w.MarchTo(w.Spot+Vector2.right*20);
            w.March(.25f);
            Assert.Greater(w.marchX*w.marchX+w.marchY*w.marchY,.95f);
            Assert.IsTrue(game.SaveWorld());
            var saved=Chronicle.Read(game.CampaignPath);
            Assert.AreEqual(w.marchX,saved.marchX,.001f);
            Assert.AreEqual(w.ApproachHint,saved.ApproachHint);
            Assert.AreEqual(DetailBy.Shields,saved.formation[0].detail);
            Assert.AreEqual(DetailBy.Heavy,saved.formation[2].detail);
            saved.formation[0].detail=DetailBy.MountedBows;
            saved.formation[0].Check(Group.Foot);
            Assert.AreEqual(DetailBy.None,saved.formation[0].detail);
            yield break;
        }

        [UnityTest]
        public IEnumerator AttackersCanRaiseAndClimbAgain()
        {
            Siege(Goal.Siege,new Roster(0,0),new Roster(6,8),p=>p.engines=Engines.None);
            var l=game.Field.Ladders[0];
            game.Player.Teleport(l.foot,0);
            game.Controls.Mount=true;Tick(1);
            Assert.IsTrue(game.Player.Climbing);
            for(int i=0;i<110 && !game.LadderDown(0);i++){game.Player.Heal(200);Tick(1);}
            Assert.IsTrue(game.LadderDown(0));
            Assert.IsFalse(game.Player.Climbing);
            Freeze(u=>true);
            game.Player.Heal(200);Tick(92);
            game.Player.Teleport(l.foot,0);
            game.Controls.Mount=true;Tick(165);
            Assert.IsFalse(game.LadderDown(0));
            game.Controls.Mount=true;Tick(182);
            Assert.IsTrue(game.Field.Inside(game.Player.Position));
            yield break;
        }

        [UnityTest]
        public IEnumerator RaidFromCampaignFallsBackToDefenders()
        {
            game.ChooseSlot(1);
            var w=game.World;w.begun=true;w.here=2;w.quietUntil=99;
            w.troops=new Roster(10,6,1,1);
            w.lords[5].at=w.here;w.lords[5].At=w.Spot;
            w.Confront(5,true);
            game.Depart(Operation.Meet,true);
            Assert.IsTrue(game.Raiding);
            game.Damage(Foe(),game.Player,9999,Wound.Blunt);
            Tick(2);
            Assert.IsFalse(game.Raiding);
            Assert.IsTrue(game.Leaderless && game.Playing);
            Assert.Greater(game.Count(Company.Guard),5);
            Assert.IsTrue(game.Units.Any(u=>u.Perched && u.Team==Company.Guard));
            yield break;
        }

        [UnityTest]
        public IEnumerator ApproachReversesTheGround()
        {
            var w=new Marches{afield=true,x=585,y=20,marchX=-1,ambush=10};
            Assert.IsTrue(w.Plan(Operation.Ambush,game.Plan));
            Assert.AreEqual(-1,game.Plan.vantage);
            game.Begin(false);
            var f=game.Field;
            Assert.Greater(f.Point(0,-f.South).y,f.Point(0,f.North).y+1);
            yield return Reload();
            w.marchX=1;
            Assert.IsTrue(w.Plan(Operation.Ambush,game.Plan));
            game.Begin(false);
            f=game.Field;
            Assert.Greater(f.Point(0,f.North).y,f.Point(0,-f.South).y+1);
            yield return Reload();
            w.x=6;w.y=-20;
            Assert.IsTrue(w.Plan(Operation.Ambush,game.Plan));
            game.Begin(false);
            f=game.Field;
            Assert.AreEqual(Region.Ford,game.Plan.region);
            Assert.IsTrue(f.Wading(f.Point(6,f.North*.5f)));
            Assert.IsFalse(f.Wading(f.Point(0,f.North*.5f)));
            Assert.IsFalse(f.Wading(f.Point(6,-f.South*.5f)));
            yield return Reload();
            w.x=-350;w.y=25;w.marchX=-1;
            Assert.IsTrue(w.Plan(Operation.Ambush,game.Plan));
            game.Begin(false);
            Assert.AreEqual(Region.Orchard,game.Plan.region);
            Assert.Less(game.Field.Groves[0].y,0);
        }

        Traveler CaravanAtRoad(bool ally)
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.begun=true;w.afield=true;w.x=Marches.Map[0].x+28;w.y=Marches.Map[0].y;
            w.bands.Clear();
            var t=new Traveler{id=42,from=1,to=0,next=0,item=2,load=4,house=ally?w.side:House.Thorn,trader=true,At=w.Spot};
            w.travelers.Add(t);w.walked=42;
            if(!ally)w.bounty[(int)t.house]=120;
            return t;
        }

        [UnityTest]
        public IEnumerator CaravanInterceptUsesActualManifestOnce()
        {
            var t=CaravanAtRoad(false);
            var w=game.World;
            int start=w.cargo[t.item];
            Assert.IsTrue(w.CanFightForCart(t));
            game.Depart(Operation.Caravan,false,t.id);
            Assert.IsTrue(game.Playing);
            Assert.AreEqual(2,game.Field.Wagons.Count);
            Assert.IsTrue(game.Field.Wagons.All(c=>c.animal.Alive));
            game.Field.LoseLoad(game.Field.Wagons[0]);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider))u.Rout();
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(start+3,w.cargo[t.item]);
            Assert.IsNull(w.Folk(42));
            Assert.IsNull(w.ResolveCart(game.Plan,true,3));
            var saved=Chronicle.Read(game.CampaignPath);
            Assert.AreEqual(start+3,saved.cargo[t.item]);
            Assert.IsNull(saved.Folk(42));
            yield break;
        }

        [UnityTest]
        public IEnumerator CaravanDefenseSavesOnlyGuardedGoods()
        {
            var t=CaravanAtRoad(true);
            var w=game.World;
            Assert.IsFalse(w.CanFightForCart(t));
            var band=new Band{men=8,At=t.At+Vector2.right*35};
            w.bands.Add(band);
            Assert.IsTrue(w.CanFightForCart(t));
            game.Depart(Operation.Caravan,false,t.id);
            Assert.IsTrue(game.Playing);
            Freeze(u=>true);
            var cart=game.Field.Wagons[0];
            foreach(var u in game.Units.Where(u=>u.Team==Company.Guard))
                u.Teleport(game.Field.Point(0,-game.Field.South-7-u.Slot),0);
            Foe().Teleport(cart.at+Vector3.right*2,180);
            Tick(366);
            Assert.AreEqual(3,game.Field.LoadsLeft);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider))u.Rout();
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.IsFalse(w.bands.Contains(band));
            Assert.AreEqual(3,w.Folk(t.id).load);
            Assert.AreEqual(3,Chronicle.Read(game.CampaignPath).Folk(t.id).load);
            yield break;
        }

        [UnityTest]
        public IEnumerator EngineRaidKeepsDamageAndStreetReserves()
        {
            Siege(Goal.Hold,new Roster(14,5,2),new Roster(27,6),p=>{p.town=true;p.raidWorks=true;});
            Assert.IsTrue(game.Raiding && game.Player.Mounted);
            Assert.AreEqual(5,game.Units.Count(u=>u.Team==Company.Guard && u.Present && u.Mounted));
            Assert.Less(game.Units.Count(u=>u.Present && u.Team==Company.Raider),10);
            Freeze(u=>u.Team==Company.Raider);
            var ram=game.Ram;
            game.Player.Teleport(ram.Position+Vector3.right*2,180);
            for(int i=0;i<3;i++){game.Controls.Mount=true;Tick(93);}
            Assert.IsNull(game.Ram);
            game.Wreck(game.Tower.Position,0,999,Company.Guard);
            Assert.IsNull(game.Tower);
            Tick(570);
            Assert.AreEqual(33,game.Units.Count(u=>u.Present && u.Team==Company.Raider));
            game.Player.Teleport(game.Field.Point(0,-1),0);
            game.Controls.Mount=true;Tick(2);
            Assert.IsFalse(game.Raiding || game.Finished || game.Player.Mounted);
            Assert.AreEqual(5,game.Units.Count(u=>u.Team==Company.Guard && u.Away));
            Assert.IsTrue(game.Field.Inside(game.Player.Position));
            Assert.IsNull(game.Ram);Assert.IsNull(game.Tower);
            Assert.IsNotNull(game.Engine);
            Assert.IsTrue(game.Units.Any(u=>u.Perched));
            yield break;
        }

        [UnityTest]
        public IEnumerator LadderPushDropsClimbersAndCrewRaisesIt()
        {
            Siege(Goal.Hold,new Roster(3,0),new Roster(7,0),p=>p.engines=Engines.None);
            var l=game.Field.Ladders[0];
            game.Player.Station(game.Field.Point(-12,2.65f),Battlefield.WallTop);
            var foe=Foe();
            foe.Teleport(l.foot,0);
            Tick(36);
            Assert.IsTrue(foe.Climbing);
            int hp=foe.Health;
            game.Controls.Mount=true;Tick(1);
            Assert.IsTrue(game.LadderDown(0));
            Assert.IsFalse(game.LadderDown(1) || foe.Climbing);
            Assert.Less(foe.Health,hp);
            for(int i=0;i<600 && game.LadderDown(0);i++)Tick(1);
            Assert.IsFalse(game.LadderDown(0));
            yield break;
        }

        [UnityTest]
        public IEnumerator SpecialistRanksReadEquipment()
        {
            var p=game.Plan;
            p.deploy=true;
            p.formation[0].detail=DetailBy.Braces;
            p.formation[0].veteran=new RankEquipment{weapon=Weapon.Pike,field=FieldKit.Standard(Role.Infantry)};
            p.formation[2].detail=DetailBy.MountedBows;
            p.formation[2].field=FieldKit.Standard(Role.Archer);
            var r=new Roster(4,0,2);r.veterans[0]=2;
            Skirmishers(r,new Roster(5,0));
            int Members(Group g)=>game.Units.Count(u=>u!=game.Player && u.Team==Company.Guard && u.Under==g);
            Assert.AreEqual(2,Members(Group.Vanguard));
            Assert.AreEqual(2,Members(Group.Foot));
            Assert.AreEqual(2,Members(Group.Reserve));
            game.Split(Group.Vanguard);
            Assert.AreEqual(4,Members(Group.Foot));
            yield break;
        }

        [UnityTest]
        public IEnumerator SinglePassReturnsToCaptain()
        {
            Skirmishers(new Roster(1,0,2),new Roster(5,2));
            Freeze(u=>u.Team==Company.Raider);
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            var d=game.Orders(Group.Riders);
            game.RideThrough(Group.All,Group.Bows);
            Assert.AreEqual(Group.Bows,d.Priority);
            Assert.AreEqual(Order.Hold,game.Orders(Group.Foot).Order);
            for(int i=0;i<960 && !d.Regrouping;i++)Tick(1);
            Assert.IsTrue(d.Regrouping);
            Assert.Less(game.Elapsed,14,"Made contact before the fallback timer");
            Tick(500);
            Assert.IsTrue(game.Units.Any(u=>u.Team==Company.Guard && u.Mounted && (u.Position-d.Point).sqrMagnitude<25),
                "A returning rider reached the line");
            Assert.AreEqual(Order.Hold,d.Order);
            Assert.Less(d.Point.z,game.Player.Position.z);
            game.Issue(Group.Riders,Order.Follow,game.Player.Position);
            Assert.IsFalse(d.Regrouping);
            yield break;
        }

        [UnityTest]
        public IEnumerator VolleyWaitsForReleaseAndUsesAmmunition()
        {
            Skirmishers(new Roster(0,3,0,1),new Roster(8,0));
            Freeze(u=>u.Team==Company.Raider);
            var shooters=game.Units.Where(u=>u.Job==Role.Archer).ToArray();
            var mage=game.Units.Single(u=>u.Job==Role.Mage);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider))
                u.Teleport(game.Field.Point((u.Slot-4)*1.6f,-game.Field.South+12),180);
            mage.Brain.Magic=0;
            int ammo=shooters.First().Shots;
            game.Controls.Salvo=true;
            Tick(120);
            Assert.IsTrue(shooters.All(u=>u.Shots==ammo));
            game.Controls.Salvo=true;Tick(1);
            Assert.IsTrue(shooters.All(u=>u.Shots==ammo-1));
            Assert.Greater(mage.Brain.Magic,4);
            Tick(160);
            Assert.IsTrue(shooters.All(u=>u.Shots==ammo-1));
            game.Controls.FireOrder=true;Tick(1);
            Assert.IsFalse(game.Orders(Group.Bows).HoldFire);
            yield break;
        }
    }
}
