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
        public Vector3 Chest => Position + Vector3.up * (Mounted ? 1.95f : 1.1f);
        public float Reach => Tool.length + (Mounted ? .7f : Job == Role.Captain ? 0 : -.52f);
        public Loadout Gear { get; private set; }
        public WeaponData Tool { get; private set; }
        public Vector3 Motion => velocity;
        public Line Cut { get; private set; }
        public Line GuardLine, ReadyLine;
        public float CollisionDelay;
        // A detachment takes a soldier out of the division for orders. Under names whoever commands them.
        public Group Detail;
        public Group Under => Detail==Group.All?Division:Detail;
        public Group Division => Job switch {Role.Cavalry=>Group.Riders, Role.Archer=>Group.Bows,
            Role.Mage=>Group.Mystics, _=>Group.Foot};
        public bool LowStrike, ManualGuard, Preparing;
        public float Charge, Fallen, DodgeTime, Haste, Chill, Courage=100;
        public int Shield=90;
        public bool ShieldUp => Gear.field.Count(Carry.Shield)>0 && Tool.shield && Shield>0 && !Bow;
        public int MagicPower=>Gear.MagicPower(Job);
        public int Shots {get;set;}
        public bool CanShoot=>Shots>0 || Gear.field.Offensive;
        public bool HasLauncher=>Gear.field.Count(Carry.Launcher)>0;
        public int MeleeSlot {get;private set;}
        public Weapon Primary {get;private set;}
        public Grade PrimaryGrade {get;private set;}
        int mainBlade, mainGrip;
        public bool Routed { get; private set; }
        public bool Present => Alive && !Routed;
        public string Cloth { get; private set; }
        public Steed Ride;
        public SoldierBrain Brain;
        public int Slot;
        public string Dress;
        // 0 recruit, 1 veteran, 2 elite. Companions carry their number and a name.
        public int Tier, Champion=-1, Lord=-1;
        public string Title;
        public bool Sheathed;
        public bool Perched { get; private set; }
        public bool Climbing => climb>0;
        float climb;
        Vector3 climbFoot, climbLanding;

        // Stand on a rampart. Perched soldiers turn and shoot but do not walk.
        public void Perch(float height)
        {
            Perched=true;
            transform.position+=Vector3.up*height;
        }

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
            Perched=false;
            transform.position=ground+Vector3.up*.04f;
            body.enabled=true;
        }

        public void StartClimb(Vector3 foot, Vector3 landing)
        {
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
            if (climb>=1) { climb=0; p=climbLanding+Vector3.up*.04f; }
            transform.position=p;
            transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(climbLanding-climbFoot,Vector3.up));
            if (climb<=0) body.enabled=true;
        }

        public bool Braced => Gear.weapon == Weapon.Pike && !Mounted && (Blocking || WindingUp);
        public bool Couched => Gear.weapon == Weapon.Pike && Mounted && Speed>7 && !Bow;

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
            if (knockDown) Fallen=seconds;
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
            body.height = riding ? 2.75f : 1.85f;
            body.center = Vector3.up * (body.height * .5f);
            body.radius = riding ? .6f : .37f;
            velocity = Vector3.zero;
        }

        public void Move(Vector3 desired, Vector3 facing, float dt, Battlefield field)
        {
            if (!Alive || Job == Role.Dummy) return;
            if (Climbing) { Scale(dt); return; }
            if (facing.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(facing), dt * (Mounted ? 138 : 720));

            if (Perched)
            {
                Speed=0;
                if (Job!=Role.Captain || Stagger>0) return;
                float x=field.RampartStep(Position.x,desired.x*dt*.6f);
                Speed=Mathf.Abs(x-Position.x)/Mathf.Max(.001f,dt);
                transform.position=new Vector3(x,transform.position.y,transform.position.z);
                return;
            }
            desired *= (Chill>0 ? .54f : 1) * (Haste>0 ? 1.2f : 1) * (!Mounted && Gear.mail==Mail.Plate ? .85f : 1);
            desired *= field.Footing(Position);
            if (DodgeTime>1.2f) desired=velocity;
            if (Stagger > 0) desired = Vector3.zero;
            if (Mounted) desired *= field.SpeedFactor(Position,desired);
            velocity = Vector3.MoveTowards(velocity, desired, dt * (Mounted ? 10 : 38));
            Vector3 next = field.Clamp(Position + velocity * dt);
            Vector3 before = Position;
            body.Move(next - before - Vector3.up * .055f);
            Speed = Vector3.ProjectOnPlane(Position - before, Vector3.up).magnitude / Mathf.Max(.001f, dt);
        }

        public bool StartSwing(bool heavy = false, Line line=Line.Right, float charge=0)
        {
            if (!CanAttack || Bow) return false;
            Heavy = heavy;
            Preparing=false;
            Charge=Mathf.Clamp01(charge);
            Cut=Gear.weapon == Weapon.Pike ? Line.Thrust : line;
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
            CollisionDelay-=dt;
            Flash = Mathf.Max(0, Flash - dt);
            Fallen=Mathf.Max(0,Fallen-dt);
            Chill=Mathf.Max(0,Chill-dt);
            Haste=Mathf.Max(0,Haste-dt);
            DodgeTime=Mathf.Max(0,DodgeTime-dt);
            comboWindow = Mathf.Max(0,comboWindow - dt);
            Stagger = Mathf.Max(0,Stagger - dt);
            if (!Alive)
            {
                Fall = Mathf.Min(1, Fall + dt * 2.5f);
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

        public int Hit(int damage, Vector3 source, Wound wound=Wound.Cut, Zone zone=Zone.Torso, Line? incoming=null)
        {
            if (!Present || damage <= 0 || DodgeTime>1.26f) return 0;
            bool frontal = Vector3.Dot(transform.forward,(source-Position).normalized)>.15f;
            bool match = incoming.HasValue && GuardLine==incoming.Value;
            if (Blocking && frontal && wound is not (Wound.Fire or Wound.Frost))
            {
                if (ShieldUp)
                {
                    Shield=Mathf.Max(0,Shield-Mathf.Max(5,damage/2)/(Gear.Has(Perk.Bulwark) ? 2 : 1));
                    damage=match ? 0 : damage/4;
                }
                else if (incoming.HasValue && (match || !ManualGuard)) damage=0;
                if (damage==0) return 0;
            }
            float multiplier = zone==Zone.Head ? 1.5f : zone==Zone.Legs ? .72f : 1;
            damage=Mathf.Max(1,Mathf.RoundToInt(damage*multiplier)-Armory.Protection(Gear,zone,wound));
            int taken = Mathf.Min(Health, damage);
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
