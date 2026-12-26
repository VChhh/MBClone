using UnityEngine;

namespace Briarwatch
{
    public enum Company { Guard, Raider, Target }
    public enum Role { Captain, Infantry, Archer, Dummy, Cavalry, Mage, Villager }

    // The simulation owns the clock so pausing, training and tests use identical timing.
    public sealed class Fighter : MonoBehaviour
    {
        public Company Team { get; private set; }
        public Role Job { get; private set; }
        public int MaxHealth { get; private set; }
        public int Health { get; private set; }
        public bool Alive => Health > 0;
        public bool Mounted { get; private set; }
        public bool Blocking { get; set; }
        public bool Bow { get; set; }
        public float Cooldown { get; private set; }
        public float Flash { get; private set; }
        public float Fall { get; private set; }
        public float Swing { get; private set; }
        public bool Heavy { get; private set; }
        public bool Backhand { get; private set; }
        public float Stagger { get; private set; }
        public float Speed { get; private set; }
        public Vector3 Position => transform.position;
        public Vector3 Chest => Position + Vector3.up * (Mounted ? 1.95f : Crouched ? .72f : 1.1f);
        // Height of the body, for anything that may hit it.
        public float Stature => Mounted ? 2.78f : Crouched ? 1.3f : 1.95f;
        public float Reach => Tool.length + (Mounted ? .7f : Job == Role.Captain ? 0 : -.52f);
        public Loadout Gear { get; private set; }
        public WeaponData Tool { get; private set; }
        public Vector3 Motion => velocity;
        public Line Cut { get; private set; }
        public Line GuardLine, ReadyLine;
        // Before a horse can run somebody down again, and before a lance is ready again.
        public float CollisionDelay, LanceDelay;
        // A detachment takes a soldier out of the division for orders. Under names whoever commands them.
        public Group Detail;
        public Group Under => Detail!=Group.All?Detail:Heads!=Group.All?Heads:Division;
        // The people this soldier comes from.
        public House Folk;
        // The division this companion leads.
        public Group Heads;
        public Group Division => Job switch {Role.Cavalry=>Group.Riders, Role.Archer=>Group.Bows,
            Role.Mage=>Group.Mystics, _=>Group.Foot};
        public bool LowStrike, ManualGuard, Preparing;
        public float Charge, Fallen, DodgeTime, Haste, Chill, Courage=100;
        public int Shield=90;
        public bool ShieldUp => Gear.field.Count(Carry.Shield)>0 && Tool.shield && Shield>0 && !Bow;
        public int MagicPower=>Gear.MagicPower(Job);
        public int Shots {get;set;}
        // A warbow is too tall for the saddle.
        public bool Loaded=>Shots>0 && !(Mounted && Gear.ranged==Launcher.Warbow);
        public bool CanShoot=>Loaded || Gear.field.Offensive;
        public bool HasLauncher=>Gear.field.Count(Carry.Launcher)>0;
        public int MeleeSlot {get;private set;}
        public Weapon Primary {get;private set;}
        public Grade PrimaryGrade {get;private set;}
        int mainBlade, mainGrip;
        public bool Routed { get; private set; }
        public bool Present => Alive && !Routed && !Away;
        // Waiting outside a hall for a place in the fight.
        public bool Away { get; private set; }
        public string Cloth { get; private set; }
        public Steed Ride;
        public SoldierBrain Brain;
        public int Slot;
        public string Dress;
        // 0 recruit, 1 veteran, 2 elite. Companions carry their number and a name.
        public int Tier, Champion=-1, Lord=-1;
        public string Title;
        public Soldier Service,Runaway;
        public int Escort=-1;
        public bool Sheathed;
        // Carries the colors of the army on the back. Everyone nearby stands firmer for it.
        public bool Bearer { get; private set; }
        public void TakeColors(bool carry=true) { Bearer=carry; if (view!=null) { view.Remove(); view=new FighterView(this,art); } }
        // Shouting with a raised weapon, in seconds. For show only.
        public float Cheer;
        // A spirit belongs to whoever called it and fades after a while.
        public Fighter Master;
        public float Lasting;
        public bool Summoned => Master is not null;
        public bool Perched { get; private set; }
        public bool Climbing => climb>0;
        public bool OnLadder(Vector3 foot)=>Climbing && climbFoot==foot;
        float climb;
        public bool BoardWall,StormingWall;
        public int ReliefFor=-1;
        Vector3 climbFoot, climbLanding;

        // Stand on a rampart. The captain and a boarding party can move along the parapet.
        public void Perch(float height)
        {
            Perched=true;
            transform.position+=Vector3.up*height;
        }

        // In first person the captain's own head is out of the way.
        public bool Veiled;

        // The captain can take a place on the wall and walk along it.
        public void Station(Vector3 spot, float height)
        {
            body.enabled=false;
            transform.position=spot+Vector3.up*height;
            velocity=Vector3.zero;
            Perched=true;
        }
        public void Teleport(Vector3 spot, float yaw)
        {
            body.enabled=false;
            transform.SetPositionAndRotation(spot+Vector3.up*.04f,Quaternion.Euler(0,yaw,0));
            velocity=Vector3.zero;
            body.enabled=true;
        }
        public void Descend(Vector3 ground)
        {
            Perched=BoardWall=StormingWall=false;
            transform.position=ground+Vector3.up*.04f;
            body.enabled=true;
        }

        // Low behind a barricade most shots pass over. Walking is slow, and blows find the head.
        public bool Crouched { get; private set; }
        public void Crouch(bool low)
        {
            if (low && (Mounted || Climbing || Perched || Aloft)) low=false;
            if (low==Crouched) return;
            Crouched=low;
            Size();
        }
        void Size()
        {
            body.height = Mounted ? 2.75f : Crouched ? 1.25f : 1.85f;
            body.center = Vector3.up * (body.height * .5f);
            body.radius = Mounted ? .6f : .37f;
        }

        // Off the ground: a jump, a fall or a spell. Only the captain leaves the ground.
        public bool Aloft { get; private set; }
        public bool Floating { get; private set; }
        // Wanted speed up or down while floating.
        public float Climb;
        public const float Ceiling=9;
        const float Weight=13;
        float lift, footing;
        bool gliding;
        public bool CanJump => Present && !Climbing && !Perched && !Aloft && Stagger<=0 && DodgeTime<=1.2f;
        public bool Jump()
        {
            if (!CanJump) return false;
            Crouch(false);
            lift=Mounted ? 5.4f : 4.9f;
            Aloft=true;
            return true;
        }
        public void Float(bool on)
        {
            if (on)
            {
                Crouch(false);
                Floating=Aloft=true;gliding=false;
                lift=3.5f;Climb=0;
            }
            else if (Floating) { Floating=false; gliding=true; }
        }
        void Rise(Vector3 next, float dt)
        {
            var from=Position;
            footing=next.y;
            if (Floating) lift=Mathf.MoveTowards(lift,Climb,dt*18);
            else lift=Mathf.Max(lift-Weight*dt,gliding ? -3.4f : -22);
            float y=from.y+lift*dt;
            if (Floating) y=Mathf.Min(y,Mathf.Max(from.y,footing+Ceiling));
            bool landed=y<=footing+.04f;
            if (landed) y=footing+.04f;
            var touch=body.Move(new Vector3(next.x-from.x,y-from.y,next.z-from.z));
            if ((touch & CollisionFlags.Above)!=0) lift=Mathf.Min(0,lift);
            Aloft=!landed && ((touch & CollisionFlags.Below)==0 || lift>0);
            if (Aloft) return;
            lift=0;gliding=Floating=false;
        }

        // Thrown down from a wall or a tower.
        public void Tumble(Vector3 ground)
        {
            climb=0;
            Descend(ground);
        }
        public void StepOut()
        {
            Away=true;climb=0;Perched=BoardWall=StormingWall=false;
            body.enabled=false;
            gameObject.SetActive(false);
        }
        public void StepIn(Vector3 spot, float yaw)
        {
            Away=false;
            gameObject.SetActive(true);
            Crouch(false);
            Cancel();
            Teleport(spot,yaw);
        }

        public void StartClimb(Vector3 foot, Vector3 landing)
        {
            Crouch(false);
            BoardWall=false;
            climbFoot=foot; climbLanding=landing;
            climb=.001f;
            velocity=Vector3.zero;
            Blocking=Preparing=impactPending=false;
            Swing=0;
            body.enabled=false;
        }

        void Scale(float dt)
        {
            climb+=dt/2.9f;
            float top=Battlefield.WallTop+.15f;
            Vector3 p=Vector3.Lerp(climbFoot,climbLanding,Mathf.Clamp01((climb-.5f)/.25f));
            p.y=climb<.5f ? climbFoot.y+top*climb*2 : climb<.75f ? climbFoot.y+top :
                Mathf.Lerp(climbFoot.y+top,climbLanding.y+.04f,(climb-.75f)*4);
            Speed=2;
            if(BoardWall && climb>=.63f)
            {
                climb=0;
                BoardWall=false;StormingWall=true;
                Station(climbFoot+Vector3.forward*1.65f,Battlefield.WallTop);
                return;
            }
            if (climb>=1) { climb=0; p=climbLanding+Vector3.up*.04f; }
            transform.position=p;
            transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(climbLanding-climbFoot,Vector3.up));
            if (climb<=0) body.enabled=true;
        }

        public bool Braced => Gear.weapon.Has(Trait.Braces) && !Mounted && (Blocking || WindingUp);
        public bool Couched => Gear.weapon.Has(Trait.Couches) && Mounted && Speed>7 && !Bow;

        public void Equip(Loadout kit, Armory armory, House house, string livery=null)
        {
            Gear=kit.Copy();
            Gear.field=kit.field.Resolve(Job,kit.weapon,MagicPower);
            Primary=kit.weapon;
            PrimaryGrade=kit.weaponGrade;
            mainBlade=kit.blade;mainGrip=kit.grip;
            MeleeSlot=0;
            Cloth=Dress ?? livery ?? BattlePlan.Color(house);
            UpdateBlade(armory);
        }

        // A backup never inherits the grade of the main weapon. Drawing a
        // different weapon cannot repair a shield or refill ammunition.
        public void Draw(int slot,Armory armory)
        {
            if((uint)slot>=FieldKit.Slots || slot!=0 && Gear.field[slot]<Carry.Sword)return;
            Bow=false;
            if(slot==MeleeSlot)return;
            MeleeSlot=slot;
            Gear.weapon=slot==0?Primary:FieldKit.Melee(Gear.field[slot]);
            Gear.weaponGrade=slot==0?PrimaryGrade:Grade.Plain;
            Gear.blade=slot==0?mainBlade:0;Gear.grip=slot==0?mainGrip:0;
            UpdateBlade(armory);
        }
        public int NextBlade()
        {
            for(int i=MeleeSlot+1;i<FieldKit.Slots;i++)
                if(Gear.field[i]>=Carry.Sword)return i;
            return 0;
        }

        void UpdateBlade(Armory armory)
        {
            var tool=armory.weapons[(int)Gear.weapon];
            tool.light=Mathf.RoundToInt(tool.light*Item.Scale(Gear.weaponGrade));
            tool.heavy=Mathf.RoundToInt(tool.heavy*Item.Scale(Gear.weaponGrade));
            Parts.Fit(ref tool,Gear.blade,Gear.grip);
            Tool=tool;
            if (view!=null)
            {
                view.Remove();
                view=new FighterView(this,art);
            }
        }

        public void Rout()
        {
            Routed=true;
            body.enabled=false;
            gameObject.SetActive(false);
            if (Ride!=null) Ride.Root.gameObject.SetActive(false);
        }

        public void Stun(float seconds, bool knockDown=false)
        {
            Stagger=Mathf.Max(Stagger,seconds);
            // Others step and ride over somebody on the ground.
            if (knockDown) { Fallen=seconds; Float(false); if (seconds>0) body.detectCollisions=false; }
            Blocking=Preparing=impactPending=lunging=false;
            Swing=0;
            Charge=Lunge=0;
        }

        public void Cancel()
        {
            if (!Preparing && !impactPending) return;
            Preparing=impactPending=false;
            Swing=Charge=0;
            Cooldown=.12f;
        }

        // Clothes on fire. The flames bite once a second.
        Fighter burner;
        float burning, bite;
        int heat;
        public bool Burning => burning>0 && Alive;
        public void Ignite(Fighter by,int harm)
        {
            burner=by;heat=harm;burning=3.05f;
            if (bite<=0) bite=1;
        }
        public int Smoulder(float dt,out Fighter from)
        {
            from=burner;
            if (burning<=0) return 0;
            burning-=dt;bite-=dt;
            if (bite>0) return 0;
            bite=burning>0?1:0;
            return heat;
        }

        // A shield of light takes harm before the body does.
        int shell;
        float shellTime;
        public bool Sheltered => shell>0 && shellTime>0;
        public void Shelter(int amount,float seconds){shell=Mathf.Max(shell,amount);shellTime=seconds;}

        public bool Sparing;
        public void FinishDuel(int vigor)
        {
            Sparing=Blocking=Preparing=impactPending=lunging=Aloft=false;
            Stagger=Fallen=DodgeTime=Swing=Charge=Cooldown=Chill=Flash=0;
            body.detectCollisions=true;
            Crouch(false);
            Tire(vigor);
        }
        public void Heal(int amount)
        {
            if (Present) Health=Mathf.Min(MaxHealth,Health+Mathf.Max(0,amount));
        }

        // Start a battle still hurt from the last one.
        public void Tire(int percent)=>Health=Mathf.Clamp(MaxHealth*percent/100,1,MaxHealth);

        public void Train(int extra)
        {
            MaxHealth+=extra;
            Health+=extra;
        }

        public void Dodge(Vector3 direction)
        {
            if (!CanAttack || Mounted || DodgeTime>0 || Preparing) return;
            velocity=direction.normalized*10;
            DodgeTime=1.4f;
        }
        public bool WindingUp => impactPending;
        public bool CanAttack => Present && !Climbing && !Sheathed && !Blocking && Cooldown <= 0 && Stagger <= 0 && DodgeTime<=1.2f;
        public Fighter Target { get; set; }

        // A kick or a shield bash lands partway through its motion.
        public float Lunge { get; private set; }
        public bool Bashing { get; private set; }
        const float LungeTime=.5f;
        public float LungePart => Lunge<=0 ? 0 : 1-Lunge/LungeTime;
        bool lunging;
        public bool CanShove => Present && !Climbing && !Perched && !Mounted && !Sheathed && Cooldown<=0 && Stagger<=0 && Lunge<=0 && DodgeTime<=1.2f;
        public void StartShove(bool bash)
        {
            Bashing=bash;
            Lunge=LungeTime;
            lunging=true;
            Cooldown=bash?.8f:.95f;
            Blocking=Preparing=false;
        }
        // True once, when the foot or the shield reaches the enemy.
        public bool Lunged(float dt)
        {
            Lunge=Mathf.Max(0,Lunge-dt);
            if (!lunging || Lunge>LungeTime*.6f) return false;
            lunging=false;
            return Present;
        }
        public void Halt(){velocity=Vector3.zero;Speed=0;}
        public void Slow(float share)=>velocity*=share;
        public void Push(Vector3 away)=>velocity=Vector3.ProjectOnPlane(away,Vector3.up).normalized*8;


        CharacterController body;
        FighterView view;
        Models art;
        bool impactPending;
        float duration;
        float comboWindow;
        Vector3 velocity;

        public void Setup(Company team, Role job, Models models, Loadout kit, Armory armory, House house, string livery=null)
        {
            Team = team;
            Job = job;
            Equip(kit,armory,house,livery);
            Shots=Gear.field.Capacity(Gear.ranged,Gear.calling);
            MaxHealth = Health = job switch {
                Role.Captain => 180, Role.Dummy => 100, Role.Archer => 55, Role.Mage => 60, Role.Cavalry => 105, _ => 80
            };
            Bow = job==Role.Archer && Shots>0;
            body = gameObject.AddComponent<CharacterController>();
            body.radius = .37f;
            body.height = 1.85f;
            body.center = Vector3.up * .925f;
            body.skinWidth = .035f;
            body.stepOffset = .4f;
            art=models;
            view = new FighterView(this, models);
        }

        public void Mount(bool riding)
        {
            Mounted = riding;
            if (riding) Crouched = false;
            Size();
            velocity = Vector3.zero;
        }

        public void Move(Vector3 desired, Vector3 facing, float dt, Battlefield field)
        {
            if (!Alive || Job == Role.Dummy) return;
            if (Climbing) { Scale(dt); return; }
            if (facing.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(facing), dt * (Mounted ? 138 : 720));

            if(Job==Role.Captain && field.WalkStairs(this,desired.z,dt))
            {
                Speed=Mathf.Abs(desired.z)*.65f;
                return;
            }
            if (Perched)
            {
                Speed=0;
                if (Job!=Role.Captain && !StormingWall || Stagger>0) return;
                float x=field.RampartStep(Position.x,desired.x*dt*.6f);
                Speed=Mathf.Abs(x-Position.x)/Mathf.Max(.001f,dt);
                transform.position=new Vector3(x,transform.position.y,transform.position.z);
                return;
            }
            desired *= (Chill>0 ? .54f : 1) * (Haste>0 ? 1.2f : 1) * (!Mounted && Gear.mail==Mail.Plate ? .85f : 1);
            desired *= field.Footing(Position);
            if (DodgeTime>1.2f) desired=velocity;
            if (Stagger > 0) desired = Vector3.zero;
            if(Mounted && Job!=Role.Captain)field.SteerPastStakes(Position,ref velocity,ref desired);
            if (Mounted) desired *= field.SpeedFactor(Position,desired);
            // There is little to push against in the air.
            velocity = Vector3.MoveTowards(velocity, desired, dt * (Floating ? 20 : Aloft ? 6 : Mounted ? 10 : 38));
            Vector3 next = field.Clamp(Position + velocity * dt);
            Vector3 before = Position;
            if (Aloft || Job == Role.Captain && before.y-next.y > .35f) Rise(next,dt);
            else body.Move(next - before - Vector3.up * .055f);
            Speed = Vector3.ProjectOnPlane(Position - before, Vector3.up).magnitude / Mathf.Max(.001f, dt);
        }

        public bool StartSwing(bool heavy = false, Line line=Line.Right, float charge=0)
        {
            if (!CanAttack || Bow) return false;
            Heavy = heavy;
            Preparing=false;
            Charge=Mathf.Clamp01(charge);
            Cut=Gear.weapon.Has(Trait.Thrusts) ? Line.Thrust : line;
            Backhand = !heavy && comboWindow > 0;
            duration = (heavy ? Tool.recovery+.49f : Job == Role.Captain ? Tool.recovery : Tool.recovery+.65f)
                / (1 + Gear.skill*.02f + (Haste>0 ? .2f : 0) + (Gear.Has(Perk.QuickHands) ? .08f : 0));
            comboWindow = Job == Role.Captain && !heavy && !Backhand ? duration + .58f : 0;
            Cooldown = duration;
            Swing = .001f;
            impactPending = true;
            return true;
        }

        public void Shoot(float seconds=0) => Cooldown = seconds>0 ? seconds : Job == Role.Captain ? .68f : 2.35f;

        // Crossing the contact frame delivers one hit even on a slow frame.
        public bool Advance(float dt)
        {
            CollisionDelay-=dt;LanceDelay-=dt;
            Flash = Mathf.Max(0, Flash - dt);
            if (Fallen>0) { Fallen=Mathf.Max(0,Fallen-dt); if (Fallen<=0) body.detectCollisions=true; }
            Cheer=Mathf.Max(0,Cheer-dt);
            Chill=Mathf.Max(0,Chill-dt);
            Haste=Mathf.Max(0,Haste-dt);
            shellTime=Mathf.Max(0,shellTime-dt);
            DodgeTime=Mathf.Max(0,DodgeTime-dt);
            comboWindow = Mathf.Max(0,comboWindow - dt);
            Stagger = Mathf.Max(0,Stagger - dt);
            if (!Alive)
            {
                Fall = Mathf.Min(1, Fall + dt * 2.5f);
                if (Aloft)
                {
                    transform.position=new Vector3(Position.x,Mathf.MoveTowards(Position.y,footing,dt*9),Position.z);
                    Aloft=Position.y>footing;
                }
                return false;
            }
            Cooldown = Mathf.Max(0, Cooldown - dt);
            if (Swing <= 0) return false;
            Swing = Cooldown > 0 ? 1 - Cooldown / duration : 0;
            if (!impactPending || (Cooldown > 0 && Swing < (Heavy ? .53f : .38f))) return false;
            impactPending = false;
            return true;
        }

        public bool InArc(Fighter other,bool friendlyFire=false)
        {
            Vector3 delta = Vector3.ProjectOnPlane(other.Position - Position, Vector3.up);
            return other!=this && other.Present && (friendlyFire || other.Team != Team) && delta.sqrMagnitude <= Reach * Reach
                && Vector3.Dot(delta.normalized, transform.forward) > (Mounted ? -.05f : .36f);
        }

        public int Hit(int damage, Vector3 source, Wound wound=Wound.Cut, Zone zone=Zone.Torso, Line? incoming=null, Trait trait=Trait.None)
        {
            if (!Present || damage <= 0 || DodgeTime>1.26f) return 0;
            bool frontal = Vector3.Dot(transform.forward,(source-Position).normalized)>.15f;
            bool match = incoming.HasValue && GuardLine==incoming.Value;
            if (Blocking && frontal && wound is not (Wound.Fire or Wound.Frost))
            {
                if ((trait & Trait.Wraps)!=0) damage=Mathf.CeilToInt(damage*.6f);
                else if (ShieldUp)
                {
                    Shield=Mathf.Max(0,Shield-Mathf.Max(5,damage/2)/(Gear.Has(Perk.Bulwark) ? 2 : 1));
                    damage=match ? 0 : damage/4;
                }
                else if (incoming.HasValue && (match || !ManualGuard)) damage=0;
                if (damage==0) return 0;
            }
            float multiplier = zone==Zone.Head ? 1.5f : zone==Zone.Legs ? .72f : 1;
            int armor=Armory.Protection(Gear,zone,wound);
            if ((trait & Trait.Crushes)!=0) armor/=2;
            damage=Mathf.Max(1,Mathf.RoundToInt(damage*multiplier)-armor);
            if (Sheltered)
            {
                int soaked=Mathf.Min(shell,damage);
                shell-=soaked;damage-=soaked;
                if (damage==0) { Flash=.08f; return 0; }
            }
            int taken = Mathf.Min(Sparing?Health-1:Health, damage);
            Health -= taken;
            Flash = .16f;
            if (Job != Role.Captain && damage >= 48)
            {
                Stun(.34f);
            }
            if (!Alive)
            {
                if (Climbing) { climb=0; transform.position=climbFoot; }
                body.enabled = false;
                Floating = false;
                impactPending = false;
                Blocking = false;
                Swing = 0;
                Speed = 0;
            }
            return taken;
        }

        public void Pose(float dt) => view.Animate(dt);
    }
}
