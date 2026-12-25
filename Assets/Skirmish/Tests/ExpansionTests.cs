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
        [UnityTest]
        public IEnumerator DuelChargeFeintAndManualParry()
        {
            game.Plan.goal=Goal.Duel;
            game.Plan.manualBlock=true;
            game.Begin(false);
            Assert.AreEqual(2,game.Units.Count);
            var player=game.Player;
            game.Controls.Pointer=new Vector2(0,9);
            game.Controls.Attack=game.Controls.Held=true;
            Tick(15);
            Assert.AreEqual(Line.High,player.ReadyLine);
            Assert.Greater(game.ReadyPower,.2f);
            game.Controls.Aim=true;Tick(1);
            Assert.IsFalse(player.Preparing);
            game.Controls.Held=false;Tick(10);
            Assert.IsTrue(player.Blocking);
            player.GuardLine=Line.High;
            var enemy=game.Units[1];
            game.Damage(enemy,player,42,Wound.Cut,Zone.Head,Line.High);
            Assert.AreEqual(player.MaxHealth,player.Health);
            Assert.Less(player.Shield,90);
            game.Damage(enemy,player,170,Wound.Cut,Zone.Torso,Line.Left);
            Assert.AreEqual(0,player.Shield);
            Assert.Less(player.Health,player.MaxHealth);
            int health=player.Health;
            game.Damage(enemy,player,16,Wound.Pierce,Zone.Torso,Line.Thrust);
            Assert.AreEqual(health-16,player.Health);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EarnedWeaponPracticeFollowsTheHitAndPersists()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.troops=new Roster(0,0);
            game.Depart(Operation.Patrol);
            int bow=Marches.Track(Launcher.Bow);
            var foe=game.Units.First(u=>u.Team==Company.Raider && u.Job==Role.Infantry);
            foe.Teleport(game.Player.Position+Vector3.forward*1.75f,180);
            foe.Stun(2);
            game.Controls.Attack=true;
            Tick(18);
            Assert.Greater(w.experience[(int)Weapon.Sword],0);
            int sword=w.experience[0],remaining=foe.Health;
            foe.Blocking=true;foe.GuardLine=Line.Right;
            game.Damage(game.Player,foe,8,Wound.Cut,Zone.Torso,Line.Right,0);
            Assert.AreEqual(remaining,foe.Health);
            foe.Blocking=false;
            game.Damage(game.Player,foe,5,Wound.Fire);
            Assert.AreEqual(sword,w.experience[0]);
            Assert.Zero(w.experience[bow]);
            game.Damage(game.Player,foe,999);
            var victim=game.Units.First(u=>u.Team==Company.Raider && u.Job==Role.Archer);
            var rider=game.Units.FirstOrDefault(u=>u.Team==Company.Raider && u.Mounted);
            if(rider)
            {
                game.Damage(game.Player,rider,18,Wound.Pierce,Zone.Mount,track:bow);
                Assert.Zero(w.experience[bow],"The horse absorbed this shot");
            }
            foreach(var u in game.Units)
                if(u!=victim && u.Team==Company.Raider && u.Alive)game.Damage(game.Player,u,999);
            victim.Teleport(game.Field.Point(0,7),180);
            victim.Stun(5);
            Physics.SyncTransforms();
            int hp=victim.Health;
            Tick(28);
            game.Controls.Bow=true;
            Tick(1);
            game.Controls.Pointer=new Vector2(-18,88);
            game.Controls.Attack=true;
            Tick(65);
            int dealt=hp-victim.Health;
            Assert.AreEqual(17,game.Ammo);
            Assert.Greater(dealt,0,"Aimed shot must reach the archer on foot");
            Assert.AreEqual(dealt+dealt/2,w.experience[bow]);
            if(victim.Alive)game.Damage(game.Player,victim,999);
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            var saved=Chronicle.Read(game.CampaignPath);
            CollectionAssert.AreEqual(w.experience,saved.experience);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WeaponBonusAppliesOnlyToItsTrack()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.Practise(0,600,false);
            game.Depart(Operation.Patrol);
            var foe=game.Units.First(u=>u.Team==Company.Raider && u.Job==Role.Infantry);
            int hp=foe.Health;
            game.Damage(game.Player,foe,10,track:0);
            Assert.AreEqual(hp-12,foe.Health);
            game.Damage(game.Player,foe,10,track:1);
            Assert.AreEqual(hp-22,foe.Health);
            Assert.AreEqual(612,w.experience[0]);
            Assert.AreEqual(10,w.experience[1]);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PracticeIsCappedPerWeaponAndIgnoresQuickBattles()
        {
            game.ChooseSlot(2);
            var w=game.World;
            w.Practise(0,199,false);
            Assert.Zero(w.Proficiency(0));
            Assert.IsTrue(w.Practise(0,1,false));
            Assert.AreEqual(1,w.Proficiency(0));
            w.Practise(0,5000,false);
            Assert.AreEqual(5,w.Proficiency(0));
            Assert.AreEqual(3000,w.experience[0]);
            Assert.Zero(w.Proficiency(1));
            game.Quick(true);
            game.Damage(game.Player,game.Dummy,20,track:1);
            Assert.AreEqual(80,game.Dummy.Health);
            Assert.Zero(w.experience[1]);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WeaponAndArmorChoicesChangeCombat()
        {
            game.Plan.captain.weapon=Weapon.Pike;
            game.Plan.captain.mail=Mail.Plate;
            game.Begin(true);
            Assert.Greater(game.Player.Reach,3);
            Assert.IsFalse(game.Player.ShieldUp);
            Assert.AreEqual(4,game.Player.Hit(20,game.Dummy.Position));
            Assert.AreEqual(12,game.Player.Hit(20,game.Dummy.Position,Wound.Pierce));
            game.Controls.Move=Vector2.up;Tick(28);
            Assert.Greater(Armory.Force(game.Player,game.Dummy),41);
            game.Controls.Move=Vector2.zero;
            game.Controls.Attack=true; Tick(1);
            Assert.AreEqual(Line.Thrust,game.Player.Cut);
            Tick(28);
            Assert.Less(game.Dummy.Health,100);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MountCanFallAndCannotBeRemounted()
        {
            game.Begin(false);
            game.ToggleMount();
            Assert.IsTrue(game.Player.Mounted);
            game.Damage(game.Units.Last(),game.Player,130,Wound.Pierce,Zone.Mount);
            game.ToggleMount();
            Assert.IsFalse(game.Player.Mounted);
            Assert.IsFalse(game.Horse.Alive);
            Assert.Greater(game.Player.Fallen,0);
            Assert.AreEqual(game.Player.MaxHealth,game.Player.Health);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FireControlAndRanksDoNotLeakIntoOtherGroups()
        {
            game.Plan.friends=new Roster(3,2,1,1);
            game.Begin(false);
            game.Issue(Group.Bows,Order.Hold,game.Player.Position);
            Assert.AreEqual(Order.Charge,game.Orders(Group.Foot).Order);
            game.Controls.GroupNext=true;Tick(1);
            game.Controls.GroupNext=true;Tick(1);
            game.Controls.Formation=game.Controls.FireOrder=true;Tick(1);
            Assert.AreEqual(Group.Bows,game.Selected);
            Assert.AreEqual(Rank.Column,game.Orders(Group.Bows).Shape);
            Assert.IsTrue(game.Orders(Group.Bows).HoldFire);
            Assert.IsFalse(game.Orders(Group.Foot).HoldFire);
            Assert.IsTrue(game.Units.Any(u=>u.Job==Role.Cavalry && u.Mounted));
            game.Issue(Group.All,Order.Follow,game.Player.Position);
            Assert.AreEqual(Order.Follow,game.Orders(Group.Mystics).Order);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PointedChargeProtectsTheFlankAndClearsAfterContact()
        {
            game.Plan.friends=new Roster(1,1);
            game.Plan.enemies=new Roster(1,1);
            game.Begin(false);
            var guard=game.Units.First(u=>u.Team==Company.Guard && u.Job==Role.Infantry);
            var archer=game.Units.First(u=>u.Team==Company.Raider && u.Job==Role.Archer);
            var foe=game.Units.First(u=>u.Team==Company.Raider && u.Job==Role.Infantry);
            archer.transform.position=game.Field.Point(.64f,8);
            foe.transform.position=game.Field.Point(-5,1);
            Physics.SyncTransforms();
            game.Controls.GroupNext=true;
            game.Controls.Pointer=new Vector2(0,90);
            Tick(1);
            game.Controls.Command=0;
            Tick(1);
            Assert.AreEqual(Group.Bows,game.Orders(Group.Foot).Priority);
            Assert.AreEqual(Group.All,game.Orders(Group.Bows).Priority);
            Assert.AreSame(archer,guard.Target);
            foe.transform.position=guard.Position+Vector3.forward*1.65f;
            Physics.SyncTransforms();
            guard.Brain.Think=0;Tick(1);
            Assert.AreSame(foe,guard.Target,"Defend against the closer threat");
            game.Damage(game.Player,archer,999);
            Tick(1);
            Assert.AreEqual(Group.All,game.Orders(Group.Foot).Priority);
            game.Issue(Group.All,Order.Charge,game.Player.Position,Group.Foot);
            game.Issue(Group.All,Order.Follow,game.Player.Position);
            Assert.AreEqual(Group.All,game.Orders(Group.Foot).Priority);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AimRespectsTheGateAndFog()
        {
            game.Plan.goal=Goal.Siege;
            game.Plan.enemies=new Roster(1,0);
            game.Begin(false);
            var target=game.Units.Last();
            var ray=new Ray(game.Player.Chest,target.Chest-game.Player.Chest);
            var at=target.Position;
            target.Teleport(game.Player.Position-Vector3.forward*2,0);
            Assert.AreEqual(Group.All,game.AimDivision(new Ray(game.Player.Chest-Vector3.forward*4,Vector3.forward)));
            target.Teleport(at,180);
            Assert.AreEqual(Group.All,game.AimDivision(ray));
            game.Field.Batter(5000);
            Assert.AreEqual(Group.Foot,game.AimDivision(ray));
            game.Plan.weather=Weather.Fog;
            Assert.AreEqual(Group.All,game.AimDivision(ray));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShieldwallRaisesGuardsUntilTheCharge()
        {
            game.Plan.deploy=true;
            game.Plan.formation[0].order=Order.Hold;
            game.Plan.formation[0].rank=Rank.Shieldwall;
            game.Begin(false);
            Tick(3);
            var foot=game.Units.First(u=>u.Team==Company.Guard && u.Job==Role.Infantry);
            Assert.IsTrue(foot.Blocking);
            var order=game.Orders(Group.Foot);
            Assert.AreEqual(1.1f,(order.Offset(1,3)-order.Offset(0,3)).magnitude,.001f);
            int before=foot.Shield;
            game.Damage(game.Units.Last(),foot,16,Wound.Pierce);
            Assert.Less(foot.Shield,before);
            game.Issue(Group.Foot,Order.Charge,game.Player.Position);
            Tick(1);
            Assert.IsFalse(foot.Blocking);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SiegeGateOpensAPath()
        {
            game.Plan.goal=Goal.Siege;
            game.Begin(false);
            var f=game.Field;
            var a=f.Point(0,-3);var b=f.Point(0,10);
            Assert.IsTrue(f.Blocked(a+Vector3.up,b+Vector3.up));
            Assert.Greater(f.GateHP,0);
            Assert.IsTrue(game.Units.Any(u=>u.Perched && u.Position.y>f.Ground(u.Position).y+3.5f));
            for(int i=0;i<30 && f.GateHP==Battlefield.GateMax;i++) Tick(60);
            Assert.Less(f.GateHP,Battlefield.GateMax,"Attackers must reach and batter the gate");
            f.Batter(9999);
            Assert.IsFalse(f.Blocked(a+Vector3.up,b+Vector3.up));
            Assert.AreEqual(0,f.GateHP);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ObstacleDetourAndReserveWave()
        {
            game.Plan.region=Region.Quarry;
            game.Plan.waves=1;
            game.Begin(false);
            var f=game.Field;
            var start=f.Point(8,-7); var end=f.Point(8,4);
            Assert.IsTrue(f.Blocked(start+Vector3.up,end+Vector3.up));
            var route=new UnityEngine.AI.NavMeshPath();
            var corner=f.NextCorner(start,end,route);
            Assert.Greater(Mathf.Abs(corner.x-start.x),1.3f);
            foreach(var unit in game.Units.Where(u=>u.Team==Company.Raider))game.Damage(game.Player,unit,999);
            Tick(1);
            Assert.AreEqual(Phase.Fighting,game.State);
            Assert.AreEqual(2,game.Wave);
            Assert.AreEqual(6,game.Count(Company.Raider));
            yield return null;
        }

        [UnityTest]
        public IEnumerator StarboltCanBeInterruptedThenCast()
        {
            game.Plan.captain.focus=1;
            game.SelectArt(Art.Starbolt);
            game.Begin(true);
            game.Controls.Fire=true;Tick(15);
            Assert.Greater(game.CastTime,0);
            game.Player.Hit(5,game.Dummy.Position);
            Tick(1);
            Assert.AreEqual(0,game.CastTime);
            Assert.AreEqual(100,game.Mana);
            Tick(32);
            game.Controls.Pointer=new(-39,54);
            game.Controls.Fire=true;Tick(110);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.Greater(game.SpellDelay,3);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HealingAndFrostWork()
        {
            game.Plan.captain.field=FieldKit.Standard(Role.Captain,Art.Rime);
            game.Begin(true);
            game.Player.Hit(60,game.Dummy.Position);
            game.SelectArt(Art.Mend);
            game.Controls.Fire=true;Tick(1);
            Assert.AreEqual(152,game.Player.Health);
            Tick(190);
            game.SelectArt(Art.Rime);game.Controls.Pointer=new(-39,54);
            game.Controls.Fire=true;Tick(40);
            Assert.Greater(game.Dummy.Chill,2);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResourcesAndOrdersReachTheField()
        {
            Assert.AreEqual(Weaponry.Melee,Resources.Load<Armory>("BriarwatchArmory").weapons.Length);
            foreach(string cue in new[]{"Shield","Snap","Focus"})
                Assert.Greater(Resources.Load<AudioClip>("Sounds/"+cue).length,.03f);
            game.Plan.deploy=true;
            var g=game.Plan.formation[0];
            g.lane=Lane.Left;g.rank=Rank.Wedge;g.order=Order.Hold;g.captain=Officer.Protector;
            g.weapon=Weapon.Axe;g.armor=Mail.Plate;
            game.Begin(false);
            Assert.AreEqual(Rank.Wedge,game.Orders(Group.Foot).Shape);
            Assert.AreEqual(Order.Hold,game.Orders(Group.Foot).Order);
            var foot=game.Units.First(u=>u.Team==Company.Guard && u.Job==Role.Infantry);
            Assert.AreEqual(95,foot.MaxHealth);
            Assert.AreEqual(Mail.Plate,foot.Gear.mail);
            Assert.AreEqual(Weapon.Axe,foot.Gear.weapon);
            Assert.Less(foot.Position.x,game.Field.Center.x-3);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CustomSettingsDoNotLeakIntoQuickPlay()
        {
            game.Plan.goal=Goal.Siege;
            game.Plan.region=Region.Quarry;
            game.Plan.friends=new Roster(20,5);
            game.Plan.captain.weapon=Weapon.Maul;
            game.Plan.friendlyFire=game.Plan.deploy=true;
            game.Quick();
            Assert.AreEqual(Phase.Fighting,game.State);
            Assert.AreEqual(12,game.Units.Count);
            Assert.AreEqual(Goal.Rout,game.Plan.goal);
            Assert.AreEqual(Region.Pass,game.Plan.region);
            Assert.AreEqual(Weapon.Sword,game.Player.Gear.weapon);
            Assert.IsFalse(game.Plan.friendlyFire || game.Plan.deploy);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignBattlesSurviveSavingAndReloading()
        {
            string folder=Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid());
            Directory.CreateDirectory(folder);
            Chronicle.Folder=folder;
            try
            {
                game.ChooseSlot(2);
                int crowns=game.World.crowns, foot=game.World.troops.foot;
                game.Depart(Operation.Patrol);
                Assert.IsTrue(game.Playing && game.OnExpedition);
                game.Damage(game.Units.Last(),game.Units.First(u=>u!=game.Player && u.Job==Role.Infantry),999);
                foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) game.Damage(game.Player,u,999);
                Tick(1);
                Assert.AreEqual(Phase.Won,game.State);
                Assert.Greater(game.World.crowns,crowns);
                crowns=game.World.crowns;
                game.Restart();
                yield return null;
                yield return null;
                game=Object.FindFirstObjectByType<Skirmish>();
                Assert.AreEqual(2,game.Slot);
                Assert.AreEqual(crowns,game.World.crowns);
                Assert.AreEqual(foot-1,game.World.troops.foot);
                Assert.AreEqual(1,game.World.wins);

                // The first press of R only pauses. Leaving then counts as a defeat.
                game.Depart(Operation.Patrol);
                game.Controls.Restart=true;
                yield return null;
                Assert.AreEqual(Phase.Paused,game.State);
                Assert.AreEqual(1,Chronicle.Read(game.CampaignPath).wins);
                game.Controls.Restart=true;
                yield return null;
                yield return null;
                yield return null;
                game=Object.FindFirstObjectByType<Skirmish>();
                Assert.AreEqual(Phase.Ready,game.State);
                Assert.AreEqual(0,game.World.here);
                Assert.AreEqual(1,game.World.wins);
                Assert.Less(game.World.crowns,crowns);
            }
            finally
            {
                Chronicle.Folder=null;
                Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator HundredUnitDeployment()
        {
            game.Plan.friends=new Roster(27,12,6,4);
            game.Plan.enemies=new Roster(28,12,6,4);
            game.Plan.region=Region.Orchard;
            game.Begin(false);
            Assert.AreEqual(100,game.Units.Count);
            Tick(35);
            Assert.IsTrue(game.Units.All(u=>Vector3.Distance(u.Position,game.Field.Center)<game.Field.Radius+1));
            Assert.Greater(game.Units.Count(u=>u.Speed>.1f),50);
            yield return null;
        }
    }

    public sealed class WorldTests
    {
        [Test]
        public void FoodAndMoraleScaleWithCompanySize()
        {
            var w=new Marches{morale=30};
            w.cargo[0]=0;
            int start=w.Size;
            w.Travel(w.here);
            Assert.AreEqual(18,w.morale);
            Assert.AreEqual(start-1,w.Size);
            w.Trade(0,true);
            w.Travel(w.here);
            Assert.AreEqual(22,w.morale);
            Assert.AreEqual(0,w.cargo[0]);
            w.troops.foot=20;
            w.cargo[0]=3;
            w.Travel(w.here);
            Assert.AreEqual(26,w.morale);
            Assert.AreEqual(1,w.cargo[0]);
        }

        [Test]
        public void TravelTradingQuestAndProgress()
        {
            var w=new Marches();
            w.Dispatch();
            int due=w.courier;
            w.quietUntil=99;
            w.MarchTo(8);w.Stop();
            Assert.AreEqual(0,w.here,"Orders alone move nobody");
            w.Travel(6);w.Travel(4);
            Assert.AreEqual(due,w.here);
            Assert.IsFalse(w.afield);
            Assert.AreEqual(-1,w.courier);
            Assert.AreEqual(55,w.xp);
            w.Trade(1,true);Assert.AreEqual(1,w.cargo[1]);
            w.Trade(1,false);Assert.AreEqual(0,w.cargo[1]);
            w.Gain(25);w.Train(2);Assert.AreEqual(1,w.gear.focus);
        }

        [Test]
        public void SiegeLossesCompanionsAndDiplomacy()
        {
            var w=new Marches{here=5};
            var plan=new BattlePlan();
            w.Diplomacy(House.Thorn);
            Assert.IsFalse(w.Plan(Operation.Claim,plan));
            w.Diplomacy(House.Thorn);
            w.Companion(0);
            Assert.IsTrue(w.Plan(Operation.Claim,plan));
            Assert.AreEqual(Goal.Siege,plan.goal);
            w.Finish(Operation.Claim,true,3,1,new Roster(2,0));
            Assert.AreEqual(3,w.troops.foot,"Two down, only the fit three can fight immediately");
            Assert.AreEqual(1,w.wounded.Count,"Sela rescued a fourth infantryman");
            Assert.IsTrue(w.Home);
            w.Promote(2);Assert.AreEqual(1,w.troops.riders);
            w.Ransom();Assert.AreEqual(1,w.captives,"Brokers wait in towns");
            w.here=System.Array.FindIndex(w.places,p=>p.owner==House.Tide && p.type==SiteType.Town);
            w.Ransom();Assert.AreEqual(0,w.captives);
            w.renown=Marches.MarshalAt-1;w.Govern();Assert.IsFalse(w.marshal);
            w.renown=Marches.MarshalAt;w.Govern();Assert.IsTrue(w.marshal);
        }

        [Test]
        public void SaveRoundTripAndBackupAreSeparate()
        {
            string file=Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid()+".json");
            try
            {
                var w=new Marches();
                w.Equip(0,2);w.Hire(2);
                Chronicle.Save(file,w);
                w.Travel(1);Chronicle.Save(file,w);
                var loaded=Chronicle.Read(file);
                Assert.AreEqual(1,loaded.here);
                Assert.AreEqual(Weapon.Maul,loaded.gear.weapon);
                Assert.AreEqual(1,loaded.troops.riders);
                Assert.AreEqual(0,Chronicle.Read(file+".bak").here);
                File.WriteAllText(file,"{}");
                Assert.Throws<InvalidDataException>(()=>Chronicle.Read(file));
            }
            finally { File.Delete(file);File.Delete(file+".bak");File.Delete(file+".tmp"); }
        }
    }
}
