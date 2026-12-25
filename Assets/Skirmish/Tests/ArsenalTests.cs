using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        // Two sides of the given strength on the plain field, with the captain in front.
        void Skirmishers(Roster friends,Roster enemies)
        {
            game.Plan.friends=friends;game.Plan.enemies=enemies;
            game.Begin(false);
        }
        Fighter Foe()=>game.Units.First(u=>u.Team==Company.Raider && u.Present);
        void Arm(Action<Loadout> change)
        {
            var kit=game.Player.Gear.Copy();
            change(kit);
            game.Player.Equip(kit,game.Arsenal,game.Plan.allied);
        }
        void Before(Fighter foe,float distance=1.5f,bool turned=false)
        {
            var me=game.Player;
            foe.Teleport(me.Position+me.transform.forward*distance,me.transform.eulerAngles.y+(turned?0:180));
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator EveryMeleeWeaponCutsTheDummy()
        {
            game.Begin(true);
            foreach(Weapon weapon in Enum.GetValues(typeof(Weapon)))
            {
                Arm(k=>{k.weapon=weapon;k.weaponGrade=Grade.Plain;});
                Before(game.Dummy);
                for(int i=0;i<60;i++) game.Player.Advance(.1f);
                game.Dummy.Heal(999);
                int health=game.Dummy.Health;
                game.Controls.Attack=true;
                Tick(50);
                Assert.Less(game.Dummy.Health,health,weapon+" did not hit");
                game.Dummy.Heal(999);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EveryRangedWeaponReachesTheDummy()
        {
            game.Begin(true);
            foreach(Launcher launcher in Enum.GetValues(typeof(Launcher)))
            {
                Arm(k=>{k.ranged=launcher;k.rangedGrade=Grade.Plain;});
                game.Player.Bow=true;
                for(int i=0;i<60;i++) game.Player.Advance(.1f);
                game.Dummy.Heal(999);
                int health=game.Dummy.Health;
                game.Controls.Aim=true;Tick(20);
                // On the line of the reticle, as in ShotsIgnoreEnemiesBehindTheCaptain.
                var eye=Camera.main.transform;
                game.Dummy.transform.position=game.Field.Ground(eye.position+Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized*7);
                Physics.SyncTransforms();
                game.Controls.Attack=true;
                Tick(100);
                game.Controls.Aim=false;
                Assert.Less(game.Dummy.Health,health,launcher+" did not hit");
                Tick(60);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator UnusualWeaponsHaveTheirEffects()
        {
            Skirmishers(new Roster(0,0),new Roster(2,0));
            var me=game.Player;
            var foes=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            foreach(var f in foes) f.Train(4000);
            int Blow(Weapon weapon,bool turned=false,bool guard=false)
            {
                Arm(k=>{k.weapon=weapon;k.weaponGrade=Grade.Plain;});
                foes[1].Teleport(me.Position+me.transform.forward*3.4f+me.transform.right*2,0);
                Before(foes[0],1.6f,turned);
                for(int i=0;i<60;i++) me.Advance(.1f);
                int health=foes[0].Health;
                for(int i=0;i<50 && foes[0].Health==health;i++)
                {
                    foes[0].Stun(.2f);foes[1].Stun(.2f);
                    Before(foes[0],1.6f,turned);
                    foes[0].Blocking=guard;
                    if(i==0) game.Controls.Attack=true;
                    Tick(1);
                }
                return health-foes[0].Health;
            }
            int front=Blow(Weapon.Dagger),back=Blow(Weapon.Dagger,true);
            Assert.Greater(back,front*1.6f,"Daggers belong in backs");
            // Before the fire, which would hurt the enemy at the wrong moment.
            me.Hit(60,foes[0].Position);int hurt=me.Health;Blow(Weapon.Soulscythe);Assert.Greater(me.Health,hurt);
            Blow(Weapon.Frostaxe);Assert.Greater(foes[0].Chill,2);
            Blow(Weapon.Emberblade);Assert.IsTrue(foes[0].Burning);
            int lit=foes[0].Health;Tick(80);Assert.Less(foes[0].Health,lit,"Fire keeps hurting");
            int other=foes[1].Health;Blow(Weapon.Stormhammer);Assert.Less(foes[1].Health,other,"Lightning leaps");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCaptainJumpsAndCrouches()
        {
            Skirmishers(new Roster(0,0),new Roster(1,0));
            var me=game.Player;
            Foe().Teleport(me.Position+Vector3.forward*40,0);
            Tick(5);
            float ground=me.Position.y,top=ground;
            game.Controls.Jump=true;
            for(int i=0;i<120;i++){Tick(1);top=Mathf.Max(top,me.Position.y);}
            Assert.Greater(top,ground+.7f);Assert.Less(top,ground+1.4f);
            Assert.IsFalse(me.Aloft);Assert.AreEqual(ground,me.Position.y,.15f);

            game.Controls.Crouch=true;Tick(1);
            Assert.IsTrue(me.Crouched);Assert.Less(me.Stature,1.5f);
            var from=me.Position;
            game.Controls.Move=Vector2.up;Tick(60);
            Assert.Less(Vector3.Distance(from,me.Position),2.8f,"Crouched walking is slow");
            game.Controls.Move=Vector2.zero;
            game.Controls.Crouch=true;Tick(1);
            Assert.IsFalse(me.Crouched);
            game.Controls.Crouch=true;Tick(1);
            game.Player.Mount(true);
            Assert.IsFalse(me.Crouched,"Nobody crouches in the saddle");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CrouchingMakesASmallerTarget()
        {
            game.Plan.camp=true;
            Skirmishers(new Roster(0,0),new Roster(0,1));
            var me=game.Player;var foe=Foe();
            // An arrow at the height of a standing head, in the open.
            int Shot(bool low)
            {
                me.Teleport(game.Field.Point(0,-14),180);foe.Teleport(game.Field.Point(0,-22),0);
                me.Crouch(low);
                Assert.AreEqual(low,me.Crouched);
                int health=me.Health;
                game.Missiles.Launch(foe,me.Position+Vector3.up*1.7f,false);
                for(int i=0;i<30;i++) game.Missiles.Tick(Dt);
                return health-me.Health;
            }
            Assert.Greater(Shot(false),0);
            Assert.AreEqual(0,Shot(true),"The arrow passes over");
            // Behind stakes, crouching halves what is left of the damage.
            int Harm(bool low)
            {
                me.Teleport(game.Field.Point(0,-6),0);foe.Teleport(game.Field.Point(0,6),180);
                me.Crouch(low);
                int health=me.Health;game.Damage(foe,me,100,Wound.Fire);
                return health-me.Health;
            }
            Assert.Less(Harm(true),Harm(false)*.7f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstPersonLooksThroughTheCaptainsEyes()
        {
            bool first=Options.First;
            try
            {
                Options.First=false;
                Skirmishers(new Roster(1,0),new Roster(1,0));
                Tick(3);
                float Away()=>Vector3.Distance(Camera.main.transform.position,game.Player.Position+Vector3.up*1.7f);
                Assert.Greater(Away(),1.5f);
                Assert.IsFalse(game.Player.Veiled);
                game.Controls.View=true;yield return null;Tick(3);
                Assert.IsTrue(Options.First);
                Assert.Less(Away(),.6f);
                Assert.IsTrue(game.Player.Veiled);
                Assert.IsFalse(game.Units.Any(u=>u!=game.Player && u.Veiled));
                game.Controls.View=true;yield return null;Tick(3);
                Assert.IsFalse(game.Player.Veiled);
                Assert.Greater(Away(),1.5f);
            }
            finally{Options.First=first;}
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnyFreeHorseCanBeRidden()
        {
            Skirmishers(new Roster(0,0),new Roster(0,0,1,0));
            var me=game.Player;
            var rider=game.Units.First(u=>u.Team==Company.Raider && u.Mounted);
            var steed=rider.Ride;
            Assert.IsNotNull(steed);
            me.Mount(false);
            game.Horse.Root.position=game.Field.Clamp(me.Position-Vector3.forward*14);
            rider.Teleport(me.Position+Vector3.forward*1.8f,180);
            Tick(1);
            game.Damage(me,rider,9999);
            Assert.IsFalse(rider.Alive);
            Assert.IsTrue(game.Strays.Contains(steed));
            Assert.AreSame(steed,game.Nearest);
            game.ToggleMount();
            Assert.IsTrue(me.Mounted);Assert.AreSame(steed,me.Ride);
            game.ToggleMount();
            Assert.IsFalse(me.Mounted);
            steed.Hit(9999);
            Assert.IsNull(game.Nearest,"Dead horses carry nobody");
            game.Horse.Root.position=me.Position+Vector3.right;
            game.ToggleMount();
            Assert.AreSame(game.Horse,me.Ride);
            yield return null;
        }

        void ChooseFloat()
        {
            var kit=game.Plan.captain;
            kit.focus=Mathf.Max(kit.focus,5);
            kit.field=FieldKit.Standard(Role.Captain);
            kit.field.opening=Art.Float;
        }

        [UnityTest]
        public IEnumerator FloatingCostsManaUntilItRunsOut()
        {
            ChooseFloat();
            Skirmishers(new Roster(0,0),new Roster(1,0));
            var me=game.Player;
            Foe().Teleport(me.Position+Vector3.forward*45,0);Foe().Stun(99);
            Assert.AreEqual(Art.Float,game.Spell);
            float ground=me.Position.y;
            int health=me.Health;
            game.Controls.Fire=true;Tick(1);
            Assert.IsTrue(me.Floating);
            Assert.AreEqual(100-game.SpellCost(Art.Float),game.Mana,1);
            float mana=game.Mana;
            game.Controls.Rising=true;Tick(60);
            Assert.AreEqual(mana-Skirmish.FloatDrain,game.Mana,1.5f,"One second in the air");
            Assert.Greater(me.Position.y,ground+2.5f);
            Tick(150);
            Assert.LessOrEqual(me.Position.y,ground+Fighter.Ceiling+1.5f,"There is a limit");
            var from=me.Position;
            game.Controls.Move=Vector2.up;Tick(60);
            Assert.Greater(Vector3.ProjectOnPlane(me.Position-from,Vector3.up).magnitude,3.5f);
            game.Controls.Move=Vector2.zero;game.Controls.Rising=false;
            for(int i=0;i<900 && me.Floating;i++) Tick(1);
            Assert.IsFalse(me.Floating,"It is not permanent");
            Assert.Less(game.Mana,2);
            for(int i=0;i<600 && me.Aloft;i++) Tick(1);
            Assert.IsFalse(me.Aloft);
            Assert.AreEqual(health,me.Health,"The landing is gentle");
            Tick(60);
            Assert.Greater(game.Mana,3,"Mana returns on the ground");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FloatingCrossesWallsAndASecondCastEndsIt()
        {
            ChooseFloat();
            game.Plan.goal=Goal.Siege;game.Plan.friends=new Roster(1,0);game.Plan.enemies=new Roster(1,0);
            game.Begin(false);
            var me=game.Player;
            foreach(var u in game.Units.Where(u=>u!=me)) u.Train(9000);
            float gate=game.Field.Door.z;
            Assert.Less(me.Position.z,gate-2);
            me.Mount(false);
            me.Teleport(game.Field.Point(9,-2)+Vector3.zero,0);
            Physics.SyncTransforms();
            var c=game.Controls;
            c.Fire=true;Tick(1);Assert.IsTrue(me.Floating);
            c.Rising=true;Tick(110);c.Rising=false;
            c.Move=Vector2.up;c.Sprint=true;
            for(int i=0;i<330 && me.Position.z<gate+6;i++) Tick(1);
            c.Move=Vector2.zero;c.Sprint=false;
            Assert.Greater(me.Position.z,gate+3,"Over the wall");
            c.Fire=true;Tick(1);
            Assert.IsFalse(me.Floating);
            for(int i=0;i<500 && me.Aloft;i++) Tick(1);
            Assert.IsFalse(me.Aloft);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SoldiersFaceWhereTheCaptainLooks()
        {
            Skirmishers(new Roster(6,0),new Roster(1,0));
            var foe=Foe();
            foe.Train(9000);
            // Kept far away, so nobody has a reason to turn or to win.
            void Wait(int frames){for(int i=0;i<frames;i++){if(i%15==0) foe.Teleport(game.Field.Point(-22,18),180);Tick(1);}}
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            Wait(240);
            game.Controls.Pointer=new Vector2(90/Mathf.Max(.01f,Options.Turn(Vector2.right,Vector2.zero,Dt).x),0);
            Tick(1);game.Controls.Pointer=Vector2.zero;
            game.Controls.Face=true;Tick(1);
            var forward=game.Orders(Group.All).Forward;
            Assert.Greater(forward.x,.9f);
            Wait(300);
            Assert.IsTrue(game.Playing);
            var men=game.Units.Where(u=>u!=game.Player && u.Team==Company.Guard && u.Present).ToArray();
            Assert.IsNotEmpty(men);
            foreach(var u in men) Assert.Greater(Vector3.Dot(u.transform.forward,forward),.8f,u.name);
            game.Issue(Group.All,Order.Charge,Vector3.zero);
            Assert.IsFalse(game.Orders(Group.All).Watch);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CommandCanBeHandedOverAndTakenBack()
        {
            Skirmishers(new Roster(6,3),new Roster(4,0));
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            game.Controls.Lead=true;Tick(1);
            Assert.IsTrue(game.Delegated);
            var stances=new System.Collections.Generic.HashSet<Stance>();
            int enemies=game.Count(Company.Raider);
            for(int i=0;i<3600 && game.Playing && game.Count(Company.Raider)==enemies;i++){Tick(1);stances.Add(game.Advice);}
            Assert.Less(game.Count(Company.Raider),enemies,"The company fights without the captain's orders");
            Assert.GreaterOrEqual(stances.Count,2,"It does not only charge");
            if(game.Playing)
            {
                game.Issue(Group.Foot,Order.Follow,Vector3.zero);
                Assert.IsFalse(game.Delegated,"An order takes the command back");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ACampInTheOpenHasStakesAndGaps()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.troops[0]=6;w.troops[1]=3;w.cargo[0]=20;
            w.ambush=8;w.cargo[(int)TradeGood.Timber]=0;
            w.entrench=true;
            game.Depart(Operation.Ambush);
            Assert.AreEqual(Phase.Ready,game.State);
            StringAssert.Contains("timber",w.message);
            w.cargo[(int)TradeGood.Timber]=2;
            w.entrench=true;
            game.Depart(Operation.Ambush);
            Assert.IsTrue(game.Playing);Assert.IsTrue(game.Plan.camp);
            Assert.AreEqual(1,w.cargo[(int)TradeGood.Timber]);
            foreach(var o in new[]{Group.Foot,Group.Bows}) Assert.AreEqual(Order.Hold,game.Orders(o).Order);
            // The middle barricade stops a runner. The gap beside it does not.
            var me=game.Player;
            me.Mount(false);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) u.Train(9000);
            void Run(float x)
            {
                me.Teleport(game.Field.Point(x,-7),0);Physics.SyncTransforms();
                for(int i=0;i<90;i++) me.Move(Vector3.forward*4,Vector3.forward,Dt,game.Field);
            }
            Run(0);Assert.Less(me.Position.z,game.Field.Point(0,-4.4f).z);
            Run(4.7f);Assert.Greater(me.Position.z,game.Field.Point(0,-4).z);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StakesShelterTheDefendersAndHurtHorses()
        {
            game.Plan.camp=true;
            Skirmishers(new Roster(2,0),new Roster(1,0,1,0));
            var me=game.Player;
            var friend=game.Units.First(u=>u!=me && u.Team==Company.Guard);
            var foe=game.Units.First(u=>u.Team==Company.Raider && !u.Mounted);
            var rider=game.Units.First(u=>u.Team==Company.Raider && u.Mounted);
            friend.Train(900);rider.Train(900);
            int Harm(Fighter from,Fighter to){int health=to.Health;game.Damage(from,to,100,Wound.Pierce);return health-to.Health;}
            friend.Teleport(game.Field.Point(0,-6),0);
            foe.Teleport(game.Field.Point(0,4),180);
            Assert.IsTrue(game.Field.Sheltered(foe.Position,friend.Position));
            int covered=Harm(foe,friend);
            foe.Teleport(game.Field.Point(0,-12),0);
            Assert.IsFalse(game.Field.Sheltered(foe.Position,friend.Position));
            Assert.Less(covered,Harm(foe,friend)*.5f,"Stakes take most of the blow");
            // A level shot passes over the stakes, but nobody walks through them.
            Assert.IsFalse(game.Field.Blocked(game.Field.Point(0,-6)+Vector3.up*1.1f,game.Field.Point(0,8)+Vector3.up*1.1f));
            Assert.IsTrue(game.Field.Spiked(game.Field.Point(0,-3.4f)));
            int horse=rider.Ride.Health;
            for(int i=0;i<90 && rider.Ride.Health==horse;i++)
            {
                if(i==0) rider.Teleport(game.Field.Point(0,3),180);
                rider.Move(Vector3.back*9,Vector3.back,Dt,game.Field);
                game.RideContact(rider,Dt);
            }
            Assert.Less(rider.Ride.Health,horse);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ADivisionThatHoldsDefendsItsGround()
        {
            Skirmishers(new Roster(4,0),new Roster(1,0));
            var foe=Foe();foe.Train(9000);
            var post=game.Player.Position;
            game.Issue(Group.All,Order.Hold,post);
            for(int i=0;i<200;i++){if(i%15==0) foe.Teleport(game.Field.Point(20,18),180);Tick(1);}
            var men=game.Units.Where(u=>u!=game.Player && u.Team==Company.Guard).ToArray();
            float Spread(Vector3 to)=>men.Average(u=>Vector3.ProjectOnPlane(u.Position-to,Vector3.up).magnitude);
            foe.Teleport(post+Vector3.forward*7,180);
            float before=Spread(foe.Position);
            for(int i=0;i<90;i++){foe.Stun(.2f);Tick(1);}
            Assert.Less(Spread(foe.Position),before-1,"They meet an enemy who comes close");
            for(int i=0;i<420;i++){if(i%15==0) foe.Teleport(game.Field.Point(20,18),180);Tick(1);}
            Assert.Less(Spread(post),5,"And return to their place");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FightingAndCastingTrainTheCaptain()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.ambush=6;w.troops[0]=4;w.cargo[0]=20;
            game.Depart(Operation.Ambush);
            Assert.IsTrue(game.Playing);
            var foe=Foe();
            foe.Train(9000);
            int before=w.effort[0];
            Before(foe);
            for(int i=0;i<60;i++) game.Player.Advance(.1f);
            foe.Stun(3);
            game.Controls.Attack=true;Tick(50);
            Assert.Greater(w.effort[0],before,"Blows train power");
            int focus=w.effort[2];
            game.Controls.Fire=true;Tick(80);
            Assert.Greater(w.effort[2],focus,"Spells train focus");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheArmsPageSellsEveryWeapon()
        {
            game.ChooseSlot(1);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.here=0;w.afield=false;w.crowns=5000;
            Press("Captain");Press("Melee weapons");
            foreach(Weapon weapon in Enum.GetValues(typeof(Weapon)))
            {
                Press(weapon.ToString());
                if(w.gear.weapon==weapon) continue;
                Press((w.purchased[0]&(1<<(int)weapon))!=0?"Take it up":"Buy for");
                Assert.AreEqual(weapon,w.gear.weapon,w.message);
            }
            Press("Ranged weapons");
            foreach(Launcher launcher in Enum.GetValues(typeof(Launcher)))
            {
                Press(launcher.ToString());
                if(w.gear.ranged==launcher) continue;
                Press((w.purchased[1]&(1<<(int)launcher))!=0?"Take it up":"Buy for");
                Assert.AreEqual(launcher,w.gear.ranged,w.message);
            }
            Assert.Greater(w.crowns,0);
            Assert.AreEqual((1<<Weaponry.Melee)-1,Chronicle.Read(game.CampaignPath).purchased[0]);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SavedKeysDoNotCollideWithNewControls()
        {
            var binds=game.Controls.Binds;
            Assert.AreEqual(binds.Count,binds.Select(b=>b.Path).Distinct().Count(),"Two controls share a key");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArsenalPreviews()=>Render(ArsenalFrames);

        IEnumerator ArsenalFrames()
        {
            IEnumerator Shot(string name){yield return null;yield return null;Capture("arsenal-"+name);}
            bool first=Options.First;
            Options.First=false;
            game.ChooseSlot(1);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.here=0;w.afield=false;w.crowns=900;w.effort[0]=60;w.effort[5]=90;w.purchased[0]|=1<<(int)Weapon.Spear;
            Press("Captain");yield return Shot("captain");
            Press("Melee weapons");Press("Stormhammer");yield return Shot("melee");
            Press("Ranged weapons");Press("Chakram");yield return Shot("ranged");
            Press("Back");Press("Captain");Press("Field equipment");yield return Shot("kit");
            Press("Back");
            w.ambush=9;w.cargo[(int)TradeGood.Timber]=2;w.cargo[0]=20;w.troops[0]=8;w.troops[1]=4;w.troops[3]=2;
            Press("Marches");yield return Shot("ambush");
            Press("Fight from a camp");
            Assert.IsTrue(game.Plan.camp);
            Tick(120);yield return Shot("camp");
            game.Controls.Crouch=true;Tick(30);yield return Shot("crouch");
            game.Controls.View=true;yield return null;Tick(3);yield return Shot("first-person");
            game.Controls.View=true;yield return null;Tick(3);
            game.Controls.Tactics=true;Tick(1);yield return Shot("orders");
            yield return Reload();
            // Everyone shows another weapon.
            Skirmishers(new Roster(12,4),new Roster(1,0));
            Options.First=true;
            game.Player.Mount(false);
            Foe().Teleport(game.Player.Position+Vector3.back*50,0);
            void Parade(bool shooters,int row)
            {
                int n=0;
                foreach(var u in game.Units.Where(u=>u!=game.Player && u.Team==Company.Guard).ToArray())
                {
                    int i=n++;
                    var kit=u.Gear.Copy();
                    kit.weapon=(Weapon)(i%Weaponry.Melee);kit.ranged=(Launcher)(i%Weaponry.Ranged);
                    u.Equip(kit,game.Arsenal,game.Plan.allied);
                    u.Bow=shooters;
                    u.Teleport(game.Player.Position+(i/8==row?new Vector3((i%8-3.5f)*1.05f,0,4.2f):Vector3.back*(6+i)),180);
                    for(int k=0;k<20;k++) u.Pose(Dt);
                }
                Physics.SyncTransforms();
            }
            for(int row=0;row<2;row++)
            {
                Tick(1);yield return null;Parade(false,row);Capture("arsenal-blades-"+row);
                Tick(1);yield return null;Parade(true,row);Capture("arsenal-launchers-"+row);
            }
            Options.First=false;
            yield return Reload();
            ChooseFloat();
            game.Begin(true);
            game.Controls.Jump=true;Tick(20);yield return Shot("jump");
            Tick(80);
            game.Controls.Fire=true;Tick(1);game.Controls.Rising=true;Tick(55);game.Controls.Rising=false;
            yield return Shot("float");
            yield return Reload();
            Press("Options");yield return Shot("options");Press("Controls");yield return Shot("controls");
            Options.First=first;
        }
    }

    public sealed class ArsenalTests
    {
        [Test]
        public void TheTablesCoverEveryWeapon()
        {
            var armory=Resources.Load<Armory>("BriarwatchArmory");
            Assert.AreEqual(Enum.GetValues(typeof(Weapon)).Length,Weaponry.Melee);
            Assert.AreEqual(Enum.GetValues(typeof(Launcher)).Length,Weaponry.Ranged);
            Assert.AreEqual(Weaponry.Melee,armory.weapons.Length);
            for(int i=0;i<Weaponry.Melee;i++)
            {
                var t=armory.weapons[i];
                if(i>0) Assert.AreEqual(((Weapon)i).ToString(),t.name);
                Assert.Greater(t.heavy,t.light);Assert.Greater(t.length,1.5f);
                Assert.Less(Weaponry.Worth(0,i),Weaponry.Price(0,i),"Selling must not beat buying");
            }
            for(int i=0;i<Weaponry.Ranged;i++) Assert.Less(Weaponry.Worth(1,i),Weaponry.Price(1,i));
        }

        [Test]
        public void SkillsGrowWithUseUpToALimit()
        {
            var w=new Marches();
            Assert.AreEqual(0,w.Skill(7));
            Assert.IsFalse(w.Exercise(7,Marches.Effort(0)-1));
            Assert.AreEqual(0,w.Skill(7));
            Assert.IsTrue(w.Exercise(7,1));
            Assert.AreEqual(1,w.Skill(7));Assert.AreEqual(0,w.effort[7]);
            for(int i=0;i<400;i++) w.Exercise(7,500);
            Assert.AreEqual(Marches.MostByUse,w.Skill(7));
            int power=w.gear.power;
            w.Exercise(0,Marches.Effort(power));
            Assert.AreEqual(power+1,w.gear.power);
        }

        [Test]
        public void EffortIsSavedAndOldSavesStartAtZero()
        {
            string folder=System.IO.Path.Combine(Application.temporaryCachePath,"briar-effort-"+Guid.NewGuid());
            try
            {
                System.IO.Directory.CreateDirectory(folder);
                string path=System.IO.Path.Combine(folder,"a.json");
                var w=new Marches();
                w.Exercise(3,50);
                Chronicle.Save(path,w);
                Assert.AreEqual(50,Chronicle.Read(path).effort[3]);
                string text=System.IO.File.ReadAllText(path);
                int at=text.IndexOf("\"effort\"");
                Assert.Greater(at,0);
                int end=text.IndexOf(']',at);
                System.IO.File.WriteAllText(path,text.Remove(at,end-at+2));
                CollectionAssert.AreEqual(new int[8],Chronicle.Read(path).effort);
            }
            finally{System.IO.Directory.Delete(folder,true);}
        }

        [Test]
        public void OnlyTheCaptainMayFloat()
        {
            Assert.IsTrue(Arts.Suits(Art.Float,Role.Captain,2));
            Assert.IsFalse(Arts.Suits(Art.Float,Role.Captain,1));
            foreach(var role in new[]{Role.Infantry,Role.Archer,Role.Mage,Role.Cavalry}) Assert.IsFalse(Arts.Suits(Art.Float,role,9));
        }
    }
}
