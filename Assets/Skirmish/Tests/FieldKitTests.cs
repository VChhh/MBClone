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
        public IEnumerator KitScreenSavesCaptainCompanionAndSeparateRanks()
        {
            game.ChooseSlot(2);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.Companion(1);
            w.troops.elites[0]=1;
            w.troops.veterans[0]=1;
            w.purchased[0]|=1<<(int)Weapon.Pike;
            Press("Captain");Press("Field equipment");
            Press("Item 4");Press("Pike");
            Press("Spell 2");
            Assert.IsNull(GameObject.Find("Starbolt"),"Power 2 cannot select a power 3 spell");
            Press("Rime");
            Press("Orin");Press("Spell 1");Press("Rally");
            Press("Infantry");Press("Spell 1");
            Assert.IsNull(GameObject.Find("Mend"));
            Press("Rally");
            Press("Rank   /   Levy");Press("Mend");
            Press("Rank   /   Shieldhand");Press("Starbolt");
            Press("Item 4");Press("Pike");
            var saved=Chronicle.Read(game.CampaignPath);
            Assert.AreEqual(Art.Rime,saved.gear.field.reserve);
            Assert.AreEqual(Carry.Pike,saved.gear.field.fourth);
            Assert.AreEqual(Art.Rally,saved.heroes[1].gear.field.opening);
            Assert.IsFalse(saved.drilled);
            Assert.AreEqual(Art.Mend,saved.formation[0].veteran.field.opening);
            Assert.AreEqual(Art.Starbolt,saved.formation[0].elite.field.opening);
            Press("Back");
            game.Depart(Operation.Patrol);
            Assert.AreEqual(Art.Rally,game.Units.Single(u=>u.Champion==1).Gear.field.opening);
            var foot=game.Units.Where(u=>u.Team==Company.Guard && u.Job==Role.Infantry && u.Lord<0).ToArray();
            Assert.AreEqual(5,foot.Length);
            foreach(var u in foot)
            {
                Assert.AreEqual(1+u.Tier,u.MagicPower);
                Assert.AreEqual(new[]{Art.Rally,Art.Mend,Art.Starbolt}[u.Tier],u.Gear.field.opening);
                Assert.AreEqual(u.Tier==2?Carry.Pike:Carry.Shield,u.Gear.field.fourth);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitBackupAndShieldDoNotRefreshResources()
        {
            var gear=game.Plan.captain;
            gear.weaponGrade=Grade.Master;
            gear.field=FieldKit.Standard(Role.Captain);
            gear.field.fourth=Carry.Pike;
            game.Begin(true);
            Assert.IsFalse(game.Player.ShieldUp);
            game.Controls.Sword=true;Tick(1);
            Assert.AreEqual(Weapon.Pike,game.Player.Gear.weapon);
            Assert.AreEqual(Grade.Plain,game.Player.Gear.weaponGrade);
            Assert.Greater(game.Player.Reach,3);
            game.Controls.Bow=game.Controls.Attack=true;Tick(60);
            Assert.AreEqual(17,game.Ammo);
            game.Controls.Sword=true;Tick(1);
            Assert.AreEqual(Weapon.Sword,game.Player.Gear.weapon);
            Assert.AreEqual(Grade.Master,game.Player.Gear.weaponGrade);
            Assert.AreEqual(17,game.Ammo);
            Assert.AreEqual(Weapon.Sword,gear.weapon);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitCaptainPowerAndCycleAreEnforcedInBattle()
        {
            var gear=game.Plan.captain;
            gear.field=FieldKit.Standard(Role.Captain,Art.Rime);
            game.SelectArt(Art.Starbolt);
            Assert.AreEqual(Art.Rime,gear.field.opening);
            game.Begin(true);
            Assert.AreEqual(2,game.Player.MagicPower);
            Assert.AreEqual(Art.Rime,game.Spell);
            game.SelectArt(Art.Ember);
            Assert.AreEqual(Art.Rime,game.Spell,"A learned but unequipped spell cannot be selected");
            game.Controls.CycleArt=true;Tick(1);
            Assert.AreEqual(Art.Mend,game.Spell);
            game.Controls.CycleArt=true;Tick(1);
            Assert.AreEqual(Art.Rime,game.Spell);
            game.SelectArt(Art.Starbolt);
            Assert.AreEqual(Art.Rime,game.Spell);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitCustomEquipmentPersistsAndDoesNotGrantFreeAmmunition()
        {
            Press("Custom battle");Press("Field equipment");
            Press("Item 3");Press("Axe");Press("Spell 1");Press("Rally");
            var saved=BattlePlan.Recall();
            Assert.AreEqual(Carry.Axe,saved.captain.field.third);
            Assert.AreEqual(Art.Rally,saved.captain.field.opening);
            Press("Back");Press("Deploy");
            Assert.AreEqual(0,game.Ammo);
            game.Controls.Bow=game.Controls.Attack=true;Tick(1);
            Assert.AreEqual("Out of ammunition",game.Notice);
            Assert.AreEqual(Art.Rally,game.Spell);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitNonMageCastsOnlyPreparedMagicAndRespectsFireControl()
        {
            game.Plan.friends=new Roster(1,0);
            game.Plan.enemies=new Roster(1,0);
            var field=FieldKit.Standard(Role.Infantry);
            Assert.IsTrue(field.Prepare(0,Art.Rally,1));
            game.Plan.formation[0].field=field;
            game.Begin(false);
            var unit=game.Units.Single(u=>u.Team==Company.Guard && u.Job==Role.Infantry);
            var foe=game.Units.First(u=>u.Team==Company.Raider);
            unit.Teleport(game.Field.Point(0,-7),0);
            foe.Teleport(game.Field.Point(0,7),180);
            unit.Brain.Magic=0;
            game.Orders(Group.Foot).HoldFire=true;Tick(1);
            Assert.Zero(unit.Haste);
            game.Orders(Group.Foot).HoldFire=false;Tick(2);
            Assert.Greater(unit.Haste,6);
            Assert.Greater(unit.Brain.Magic,10);
            Assert.IsFalse(unit.Gear.field.Has(Art.Mend));
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitSoldierStandsAndFacesTheTargetForStarbolt()
        {
            game.Plan.friends=new Roster(0,0,0,1);
            game.Plan.friends.elites[3]=1;
            game.Plan.enemies=new Roster(1,0);
            var field=FieldKit.Standard(Role.Mage);
            Assert.IsTrue(field.Prepare(0,Art.Starbolt,4));
            game.Plan.formation[3].field=field;
            game.Begin(false);
            var mage=game.Units.Single(u=>u.Job==Role.Mage);
            var foe=game.Units.First(u=>u.Team==Company.Raider);
            mage.Teleport(game.Field.Point(0,-7),0);
            foe.Teleport(game.Field.Point(0,7),180);foe.Stun(9);
            mage.Brain.Magic=0;
            for(int i=0;i<30 && mage.Brain.Charging<=0;i++)Tick(1);
            Assert.Greater(mage.Brain.Charging,1);
            mage.Blocking=true;
            foe.Teleport(game.Field.Point(9,2),180);foe.Stun(9);
            var spot=mage.Position;
            int health=foe.Health;
            Tick(40);
            Assert.Greater(mage.Brain.Charging,0,"Still preparing");
            Assert.IsFalse(mage.Blocking);
            Assert.Less(Vector3.ProjectOnPlane(mage.Position-spot,Vector3.up).magnitude,.3f);
            Assert.Greater(Vector3.Dot(mage.transform.forward,(foe.Position-mage.Position).normalized),.9f);
            Tick(90);
            Assert.Less(foe.Health,health,"The bolt lands");
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitArcherUsesLastShotThenClosesForMelee()
        {
            game.Plan.friends=new Roster(0,1);
            game.Plan.enemies=new Roster(1,0);
            game.Begin(false);
            var archer=game.Units.Single(u=>u.Job==Role.Archer);
            var foe=game.Units.First(u=>u.Team==Company.Raider);
            archer.Teleport(game.Field.Point(0,-6),0);
            foe.Teleport(game.Field.Point(0,6),180);foe.Stun(5);
            archer.Shots=1;
            Tick(2);
            Assert.AreEqual(0,archer.Shots);
            Assert.IsFalse(archer.Bow);
            float before=archer.Position.z;Tick(35);
            Assert.Greater(archer.Position.z,before);
            game.Damage(foe,archer,999);
            Assert.AreEqual(0,game.Drops.Single().Arrows);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KitInvalidOrLegacyDataCannotUnlockSpells()
        {
            game.ChooseSlot(2);
            var w=game.World;
            w.art=Art.Starbolt;
            Assert.IsTrue(game.SaveWorld());
            var data=Chronicle.Read(game.CampaignPath);
            Assert.IsTrue(data.Plan(Operation.Patrol,game.Plan));
            game.Plan.Validate();
            Assert.AreNotEqual(Art.Starbolt,game.Plan.captain.field.opening);
            Assert.AreEqual(18,game.Plan.captain.field.Capacity(Launcher.Bow,Calling.Warden));
            w.gear.field=FieldKit.Standard(Role.Captain);
            w.gear.field.fourth=Carry.Launcher;
            Chronicle.Save(game.CampaignPath,w);
            Assert.Throws<InvalidDataException>(()=>Chronicle.Read(game.CampaignPath));
            w.gear.field=default;
            w.formation[2].elite.field=FieldKit.Standard(Role.Cavalry);
            w.formation[2].elite.field.reserve=(Art)99;
            Chronicle.Save(game.CampaignPath,w);
            Assert.Throws<InvalidDataException>(()=>Chronicle.Read(game.CampaignPath));
            yield return null;
        }
    }

    public sealed class FieldKitTests
    {
        [Test]
        public void KitPowerThresholdsIncludeTrainingHouseAndCalling()
        {
            var w=new Marches{talents=1};
            Assert.AreEqual(2,w.gear.MagicPower(Role.Captain));
            w.Train(2);
            Assert.AreEqual(3,w.gear.MagicPower(Role.Captain));
            var kit=FieldKit.Standard(Role.Captain);
            Assert.IsFalse(kit.Prepare(0,Art.Starbolt,2));
            Assert.IsTrue(kit.Prepare(1,Art.Starbolt,3));
            Assert.IsTrue(kit.Prepare(0,Art.Starbolt,3));
            Assert.AreEqual(Art.Starbolt,kit.opening);
            Assert.AreEqual(Art.Ember,kit.reserve);
            Assert.IsFalse(kit.Prepare(2,Art.Mend,4));
            Assert.AreEqual(2,Loadout.RankFocus(House.Ash,1));
            Assert.AreEqual(1,Loadout.RankFocus(House.Tide,1));
            foreach(var role in new[]{Role.Infantry,Role.Archer,Role.Cavalry,Role.Mage,Role.Captain})
            for(int level=1;level<=4;level++)
            {
                var resolved=kit.Resolve(role,Weapon.Sword,level);
                Assert.IsTrue(resolved.Valid);
                Assert.IsTrue(Arts.Allowed(resolved.opening,level));
                Assert.IsTrue(Arts.Allowed(resolved.reserve,level));
                Assert.AreNotEqual(resolved.opening,resolved.reserve);
            }
        }

        [Test]
        public void KitReplacingAWeaponReturnsItsQualityOnceAndProtectsAFullPack()
        {
            var w=new Marches();
            w.gear.weaponGrade=Grade.Master;
            w.gear.field=FieldKit.Standard(Role.Captain);
            w.gear.field.fourth=Carry.Pike;
            Assert.IsFalse(w.IssueWeapon(-1,0,(int)Weapon.Pike));
            w.purchased[0]|=1<<(int)Weapon.Pike;
            for(int i=0;i<Marches.PackSize;i++)w.Stow(new Item(1,0,Grade.Plain));
            Assert.IsFalse(w.IssueWeapon(-1,0,(int)Weapon.Pike));
            Assert.AreEqual(Grade.Master,w.gear.weaponGrade);
            w.pack.RemoveAt(0);
            Assert.IsTrue(w.IssueWeapon(-1,0,(int)Weapon.Pike));
            Assert.AreEqual(Carry.Empty,w.gear.field.fourth);
            Assert.AreEqual(1,w.pack.Count(x=>x.grade==Grade.Master));
            Assert.IsFalse(w.IssueWeapon(-1,0,(int)Weapon.Pike));
            Assert.AreEqual(Marches.PackSize,w.pack.Count);
        }

        [Test]
        public void KitFourSlotLimitAndAmmunition()
        {
            var kit=FieldKit.Standard(Role.Captain);
            Assert.AreEqual(18,kit.Capacity(Launcher.Bow,Calling.Warden));
            kit.fourth=Carry.Ammunition;
            Assert.AreEqual(36,kit.Capacity(Launcher.Bow,Calling.Warden));
            kit.third=kit.fourth=Carry.Empty;
            Assert.Zero(kit.Capacity(Launcher.Crossbow,Calling.Hunter));
            Assert.AreEqual(8,kit.Capacity(Launcher.Javelin,Calling.Warden));
            kit.second=Carry.Empty;
            Assert.Zero(kit.Capacity(Launcher.Javelin,Calling.Warden));
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>kit[4]=Carry.Maul);
        }
    }
}
