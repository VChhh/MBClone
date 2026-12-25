using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        // A captain with these two spells, and no soldier who could disturb the test.
        void Study(Art first,Art second,Roster friends=null,Roster enemies=null,Goal goal=Goal.Rout)
        {
            var kit=FieldKit.Standard(Role.Captain);
            kit.opening=first;kit.reserve=second;
            game.Plan.captain.focus=3;game.Plan.captain.field=kit;game.Plan.art=first;
            game.Plan.goal=goal;
            game.Plan.friends=friends ?? new Roster(0,0);game.Plan.enemies=enemies ?? new Roster(1,0);
            game.Begin(false);
            Assert.AreEqual(first,game.Spell);
        }
        Fighter[] Foes()=>game.Units.Where(u=>u.Team==Company.Raider).ToArray();
        void CastAt(Vector3 point)
        {
            Aim(point);
            game.Controls.Fire=true;Tick(1);
        }
        // Turn the captain's view towards a point.
        void Aim(Vector3 point)
        {
            for(int i=0;i<40;i++)
            {
                var ray=game.View;
                var want=(point-ray.origin).normalized;
                float yaw=Mathf.DeltaAngle(Mathf.Atan2(ray.direction.x,ray.direction.z)*Mathf.Rad2Deg,Mathf.Atan2(want.x,want.z)*Mathf.Rad2Deg);
                float pitch=(Mathf.Asin(want.y)-Mathf.Asin(ray.direction.y))*Mathf.Rad2Deg;
                if(Mathf.Abs(yaw)<.2f && Mathf.Abs(pitch)<.2f) break;
                game.Look(new Vector2(yaw,pitch));
            }
        }

        [UnityTest]
        public IEnumerator LightningLeapsAndNeedsATarget()
        {
            Study(Art.Lightning,Art.Ember,enemies:new Roster(6,0));
            game.Player.Teleport(game.Field.Point(0,-8),0);
            var foes=Foes();
            for(int i=0;i<foes.Length;i++){foes[i].Teleport(game.Field.Point(i<5?(i-2)*1.7f:26,i<5?4:20),180);foes[i].Stun(20);}
            Physics.SyncTransforms();
            float mana=game.Mana;
            CastAt(game.Field.Point(-25,-20)+Vector3.up*2);
            Assert.AreEqual("Nobody there to strike",game.Notice);
            Assert.AreEqual(mana,game.Mana,1,"A spell without a target is free");
            CastAt(foes[2].Chest);
            Assert.AreEqual(4,foes.Count(f=>f.Health<f.MaxHealth),"One enemy and three more");
            Assert.AreEqual(foes[5].MaxHealth,foes[5].Health);
            Assert.AreEqual(foes[2].Health,foes.Min(f=>f.Health),"The first one is hurt most");
            Assert.AreEqual(100-Arts.Cost(Art.Lightning),game.Mana,1);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnIceWallStopsShotsAndPeopleUntilItMelts()
        {
            Study(Art.Icewall,Art.Ember);
            var foe=Foes()[0];
            foe.Teleport(game.Field.Point(0,8),180);foe.Stun(60);
            game.Player.Teleport(game.Field.Point(0,-8),0);
            Physics.SyncTransforms();
            Vector3 a=game.Field.Point(0,-6)+Vector3.up,b=game.Field.Point(0,6)+Vector3.up;
            Assert.IsFalse(game.Field.Blocked(a,b));
            CastAt(game.Field.Point(0,0));
            Assert.AreEqual(1,game.Field.IceWalls,game.Notice);
            Assert.IsTrue(game.Field.Blocked(a,b));
            var route=new UnityEngine.AI.NavMeshPath();
            Assert.Greater(Mathf.Abs(game.Field.NextCorner(game.Field.Point(0,-6),game.Field.Point(0,6),route).x-game.Field.Center.x),2,"People walk around it");
            Tick((int)(Battlefield.IceTime*60)+5);
            Assert.AreEqual(0,game.Field.IceWalls);
            Assert.IsFalse(game.Field.Blocked(a,b));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlinkPassesEnemiesButNotWalls()
        {
            Study(Art.Blink,Art.Ember,goal:Goal.Siege);
            var me=game.Player;
            foreach(var u in Foes()) if(!u.Perched) u.Stun(60);
            me.Teleport(game.Field.Point(15,-14),0);
            Physics.SyncTransforms();
            CastAt(game.Field.Point(15,-2)+Vector3.up);
            Assert.AreEqual(-2,me.Position.z-game.Field.Center.z,1.2f);
            Tick(120);
            CastAt(game.Field.Point(15,12)+Vector3.up);
            Assert.IsFalse(game.Field.Inside(me.Position),"The wall stops it");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AWardTakesTheFirstBlows()
        {
            Study(Art.Ward,Art.Ember,new Roster(2,0));
            foreach(var u in Foes()){u.Teleport(game.Field.Point(20,20),180);u.Stun(90);}
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            var friend=game.Units.First(u=>u!=game.Player && u.Team==Company.Guard);
            friend.Teleport(game.Player.Position+Vector3.right*2,0);
            game.Controls.Fire=true;Tick(1);
            Assert.IsTrue(friend.Sheltered);Assert.IsTrue(game.Player.Sheltered);
            game.Damage(Foes()[0],friend,20);
            Assert.AreEqual(friend.MaxHealth,friend.Health);
            game.Damage(Foes()[0],friend,90);
            Assert.Less(friend.Health,friend.MaxHealth);Assert.IsFalse(friend.Sheltered);
            Tick((int)(Skirmish.WardTime*60)+5);
            Assert.IsFalse(game.Player.Sheltered,"It fades");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpiritsFightButDoNotCount()
        {
            Study(Art.Summon,Art.Ember,new Roster(1,0));
            foreach(var u in Foes()){u.Teleport(game.Field.Point(20,20),180);u.Stun(90);}
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            int company=game.Count(Company.Guard),units=game.Units.Count;
            game.Controls.Fire=true;Tick(2);
            Assert.AreEqual(units+1,game.Units.Count);
            var spirit=game.Units.Last();
            Assert.IsTrue(spirit.Summoned && spirit.Present);
            Assert.AreEqual(company,game.Count(Company.Guard));
            game.Damage(Foes()[0],spirit,9999);
            Tick(2);
            Assert.AreEqual(0,game.LostGuard,"Nobody mourns a spirit");
            Assert.IsFalse(spirit.Present);
            Tick(400);
            game.Controls.Fire=true;Tick(2);
            var second=game.Units.Last();
            Assert.IsTrue(second.Present);
            Tick((int)(Skirmish.SpiritTime*60));
            Assert.IsFalse(second.Present,"It leaves after a while");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MagesCallDownACometTogether()
        {
            Study(Art.Comet,Art.Ember,new Roster(0,0,0,2),new Roster(6,0));
            var me=game.Player;
            var foes=Foes();
            for(int i=0;i<foes.Length;i++){foes[i].Teleport(game.Field.Point((i-2)*1.4f,14),180);foes[i].Stun(60);}
            var mages=game.Units.Where(u=>u.Job==Role.Mage).ToArray();
            me.Teleport(game.Field.Point(0,-12),0);
            mages[0].Teleport(game.Field.Point(25,-15),0);
            mages[1].Teleport(game.Field.Point(3,-12),0);
            Physics.SyncTransforms();
            foreach(var m in mages) m.Brain.Magic=99;
            CastAt(foes[2].Chest);
            Assert.IsNull(game.Ritual(Company.Guard));
            Assert.AreEqual("A ritual needs two mages near you",game.Notice);
            Assert.Greater(game.Mana,95);
            mages[0].Teleport(game.Field.Point(-3,-12),0);
            Physics.SyncTransforms();
            CastAt(foes[2].Chest);
            var rite=game.Ritual(Company.Guard);
            Assert.IsNotNull(rite,game.Notice);
            Assert.AreEqual(3,rite.Circle.Count);
            Tick(60);
            Assert.Greater(game.CastTime,4);
            Assert.IsTrue(foes.All(f=>f.Health==f.MaxHealth));
            // A mage who is struck falls out. Two are enough to finish it.
            game.Damage(foes[0],mages[0],5);
            Tick(1);
            Assert.AreEqual(2,rite.Circle.Count);
            Tick(480);
            Assert.IsNull(game.Ritual(Company.Guard));
            Assert.Greater(foes.Count(f=>!f.Alive || f.Health<f.MaxHealth/2),3);
            Assert.Greater(game.RitualRest(Company.Guard),40,"The mages have to rest");
            Assert.AreEqual(0,game.CastTime);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnemyMagesHoldRitualsThatCanBeBroken()
        {
            game.Plan.friends=new Roster(8,0);
            game.Plan.enemies=new Roster(2,0,0,4);
            for(int i=0;i<4;i++) game.Plan.enemies.veterans[i]=game.Plan.enemies[i];
            game.Begin(false);
            var mages=game.Units.Where(u=>u.Team==Company.Raider && u.Job==Role.Mage).ToArray();
            Assert.AreEqual(1,mages.Count(m=>m.Gear.field.Has(Art.Comet)),"One of them knows the ritual");
            var ours=game.Units.Where(u=>u!=game.Player && u.Team==Company.Guard).ToArray();
            foreach(var u in game.Units) if(u!=game.Player && u.Job!=Role.Mage) u.Stun(90);
            for(int i=0;i<ours.Length;i++) ours[i].Teleport(game.Field.Point((i%4-1.5f)*1.5f,-10-i/4*1.5f),0);
            game.Player.Teleport(game.Field.Point(24,-14),0);
            for(int i=0;i<4;i++) mages[i].Teleport(game.Field.Point(-3+i*2,12),180);
            Physics.SyncTransforms();
            foreach(var m in mages) m.Brain.Magic=99;
            for(int i=0;i<7;i++){Tick(60);foreach(var u in ours) u.Heal(200);}
            mages.Single(m=>m.Gear.field.Has(Art.Comet)).Brain.Magic=0;
            for(int i=0;i<20 && game.Ritual(Company.Raider)==null;i++) Tick(15);
            var rite=game.Ritual(Company.Raider);
            Assert.IsNotNull(rite,"A crowd of enemies is worth a ritual");
            foreach(var m in rite.Circle.Skip(1).ToArray()) game.Damage(game.Player,m,3);
            Tick(1);
            Assert.IsNull(game.Ritual(Company.Raider));
            Assert.AreEqual("The enemy ritual is broken",game.Notice);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLastMagesCloseIn()
        {
            game.Plan.friends=new Roster(0,0,0,1);
            game.Plan.enemies=new Roster(5,0);
            game.Begin(false);
            var mage=game.Units.Single(u=>u.Job==Role.Mage);
            var foes=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            game.Player.Teleport(game.Field.Point(24,-14),0);
            Vector3 stand=game.Field.Point(0,8);
            void Reset()
            {
                mage.Teleport(game.Field.Point(0,-4),0);
                foreach(var foe in foes) if(foe.Alive){foe.Teleport(stand+Vector3.right*(foe.Slot*2-4),180);foe.Stun(90);foe.Heal(200);}
                Physics.SyncTransforms();
            }
            Reset();Tick(240);
            Assert.Greater((mage.Position-stand).magnitude,8,"Magic works from afar");
            foreach(var foe in foes.Skip(1)) game.Damage(game.Player,foe,9999);
            stand=foes[0].Position;
            Reset();Tick(420);
            Assert.Less((mage.Position-foes[0].Position).magnitude,4,"Two people who throw spells from afar never finish");
            yield return null;
        }
    }

    public sealed class SorceryTests
    {
        [Test]
        public void EverySpellHasARequirementACostAndANote()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(Art)).Length,Arts.Count);
            foreach(Art art in System.Enum.GetValues(typeof(Art)))
            {
                Assert.That(Arts.Required(art),Is.InRange(1,3),art.ToString());
                Assert.That(Arts.Cost(art),Is.InRange(10,60),art.ToString());
                Assert.IsNotEmpty(Arts.Note(art));
                Assert.AreEqual(art is Art.Float or Art.Blink,Arts.Alone(art));
            }
            Assert.AreEqual(5,(int)Art.Float,"Saves store the number of a spell");
        }
    }
}
