using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Something built of timber that a siege depends on. Blows, fire and stones wear it down.
    public abstract class Siegework
    {
        protected readonly Transform root;
        readonly Models paint;
        public readonly string Name;
        public readonly int Full;
        // How far from its middle a blow still finds it.
        public readonly float Girth;
        public int Health {get;private set;}
        public Vector3 Position=>root.position;

        protected Siegework(Models m,string name,Vector3 at,int health,float girth)
        {
            root=Node(null,name,at);
            paint=m;Name=name;Full=Health=health;Girth=girth;
        }
        // True on the blow that destroys it.
        public bool Hit(int force)
        {
            if(Health<=0 || force<=0) return false;
            Health=Mathf.Max(0,Health-force);
            if(Health>0) return false;
            foreach(var part in root.GetComponentsInChildren<Renderer>()) part.sharedMaterial=paint.Paint("2B2622");
            root.rotation*=Quaternion.Euler(9,0,16);
            root.position+=Vector3.down*.45f;
            return true;
        }
        public bool Near(Vector3 at,float reach)
        {
            var d=at-Position;
            return Mathf.Abs(d.y)<reach+4.5f && d.x*d.x+d.z*d.z<=(reach+Girth)*(reach+Girth);
        }
    }

    // One stretch of the wall is older than the rest. Stones and a comet can bring it down.
    public sealed partial class Battlefield
    {
        public const int WallMax=900;
        public const float BreachX=18.6f, BreachWidth=5;
        public int WallHP {get;private set;}
        public int WallFull {get;private set;}
        public bool Breached=>WallFull>0 && WallHP<=0;
        // Nobody walks in while this holds, except over the wall.
        public bool Closed=>!indoors && !streetFight && GateHP>0 && !Breached;
        public Vector3 Weak=>Point(BreachX,3);
        GameObject stretch;
        Bounds stretchBounds;
        // Above the old stretch, along the wall.
        public bool OnBreach(float x)=>Mathf.Abs(x-Center.x-BreachX)<BreachWidth*.5f+.15f;

        void OldStretch(BattlePlan plan)
        {
            const float height=4,depth=1.8f;
            var center=Point(BreachX,3)+Vector3.up*height*.5f;
            var size=new Vector3(BreachWidth,height,depth);
            var t=m.Part(null,plan.town?"8A7A60":"566872",center,size);
            t.name="Old wall";
            t.gameObject.AddComponent<BoxCollider>();
            stretch=t.gameObject;stretchBounds=new Bounds(center,size);
            walls.Add(stretchBounds);
            for(int i=0;i<3;i++) m.Part(t,Steel,new(-.36f+i*.36f,.64f,0),new(.95f/BreachWidth,.3f,1));
            // Dark cracks and patches show where to aim.
            foreach(var (x,y,w,h,roll) in new[]{(-.22f,.08f,.012f,.62f,14f),(-.1f,-.16f,.012f,.5f,-22f),(.2f,.02f,.012f,.72f,-9f),(.32f,-.2f,.012f,.4f,24f)})
                m.Part(t,Ink,new(x,y,-.505f),new(w*2,h,.01f),'b',0,roll);
            WallFull=Mathf.RoundToInt(WallMax*plan.gate);
            WallHP=Mathf.RoundToInt(WallFull*Mathf.Clamp01(plan.wall));
            if(WallHP<=0) Collapse();
        }

        // True on the blow that opens the wall.
        public bool Crack(int power)
        {
            if(WallHP<=0) return false;
            WallHP=Mathf.Max(0,WallHP-power);
            if(WallHP>0) return false;
            Collapse();
            Bake();
            return true;
        }
        void Collapse()
        {
            stretch.SetActive(false);
            walls.Remove(stretchBounds);
            for(int i=0;i<16;i++)
            {
                var at=Point(BreachX+(i%8-3.5f)*.64f,3+(i/8-.5f)*2.1f+(i%3-1)*.4f);
                m.Part(null,i%3==0?"6B7776":"566872",at+Vector3.up*.08f,new(.7f+i%4*.17f,.34f+i%3*.12f,.8f),'g',i*23%30-15,i*41%40-20);
            }
        }
        // Loose stones slow whoever climbs through.
        bool Rubble(Vector3 p)=>Breached && !indoors && !streetFight && Mathf.Abs(p.x-Center.x-BreachX)<BreachWidth*.5f && Mathf.Abs(p.z-Center.z-3)<1.9f;

        // The great hall stands far above the field, so that nothing outside shows through its walls.
        const float HallLift=60;
        public void EnterHall(string banner)
        {
            ShowRoom(Room.Hall,banner,HallLift);
            ice.Clear();stakes.Clear();
            Objective=Point(0,1.5f);
            if(fall) fall.gameObject.SetActive(false);
            RenderSettings.fogDensity=.008f;
        }
    }

    public sealed partial class Skirmish
    {
        // Weapons and spells against engines. Only the other side's blows count.
        public void Wreck(Vector3 at,float reach,int force,Company by)
        {
            if(!Plan.Walled || InLastStand || force<=0) return;
            if(by==Stormers)
            {
                if(Scorpion!=null && Scorpion.Near(at,reach) && Scorpion.Hit(force)){Mourn(Scorpion);Scorpion=null;}
                return;
            }
            if(Ram!=null && Ram.Near(at,reach) && Ram.Hit(force)){Mourn(Ram);Ram=null;}
            if(Engine!=null && Engine.Near(at,reach) && Engine.Hit(force)){Mourn(Engine);Engine=null;}
            if(Tower!=null && Tower.Near(at,reach) && Tower.Hit(force)) Topple();
        }
        void Mourn(Siegework lost)
        {
            Announce(lost.Name+" is destroyed");
            cues.Play("Gate",lost.Position,.8f);
            projectiles.Burst(lost.Position+Vector3.up,2.4f);
        }
        // Whoever stands on the tower falls with it.
        void Topple()
        {
            var lost=Tower;
            Mourn(lost);
            Tower=null;pushers.Clear();
            if(!lost.Docked) return;
            Field.Ladders.RemoveAt(2);
            for(int i=0;i<lookouts.Count;i++)
            {
                var u=lookouts[i];
                if(!u.Present || !(u.Perched || u.Climbing)) continue;
                Plunge(u,Field.Point(Belfry.Lane+(i-1)*1.2f,-2));
            }
            lookouts.Clear();
        }
        void Plunge(Fighter u,Vector3 ground)
        {
            u.Tumble(ground);
            u.Stun(1.4f,true);
            var from=units.Find(o=>o.Present && o.Team!=u.Team);
            if(from) Damage(from,u,45,Wound.Blunt);
        }

        // An engine within reach of a swing that met nobody.
        bool Chop(Fighter unit)
        {
            if(!Plan.Walled || InLastStand || unit.Mounted && !Raiding) return false;
            var at=unit.Position+unit.transform.forward*1.1f;
            var mark=unit.Team==Stormers?null:Ram!=null && Ram.Near(at,.5f)?Ram:Engine!=null && Engine.Near(at,.5f)?Engine:Tower!=null && Tower.Near(at,.5f)?(Siegework)Tower:null;
            if(mark==null) return false;
            cues.Play("Shield",unit.Position,.6f);
            projectiles.Burst(at+Vector3.up,.5f,"+E0B07A");
            Wreck(at,.5f,unit==Player?unit.Heavy?34:16:6,unit.Team);
            return true;
        }

        public void HitWall(int power)
        {
            if(!Plan.Walled || InLastStand || Field.WallHP<=0) return;
            int half=Field.WallFull/2;
            bool sound=Field.WallHP>half;
            bool open=Field.Crack(power);
            projectiles.Burst(Field.Weak+Vector3.up*1.8f,2,"+C9BCA0");
            cues.Play("Gate",Field.Weak,.8f);
            if(!open){if(sound && Field.WallHP<=half) Announce("The wall is cracking");return;}
            projectiles.Burst(Field.Weak+Vector3.up,4,"+C9BCA0");
            Announce("The wall is breached");
            foreach(var u in units)
                if(u.Present && u.Perched && Field.OnBreach(u.Position.x)) Plunge(u,Field.Point(u.Position.x-Field.Center.x,6.4f));
            foreach(var u in units) if(u.Brain!=null) u.Brain.Think=u.Brain.Repath=0;
        }
        // A blow that lands on the old stretch.
        public bool OnWall(Vector3 at)=>Plan.Walled && !InLastStand && Field.WallHP>0 && Field.OnBreach(at.x) && Mathf.Abs(at.z-Field.Center.z-3)<2.6f;

        // Stones for whoever stands under the wall.
        public const int StonePile=14;
        public const float StoneReach=7;
        public int Stones {get;private set;}=StonePile;
        float heave=4;
        public bool CanDrop=>Plan.Walled && !InLastStand && Player.Perched && Player.Team!=Stormers && !Player.Bow;

        void UpdateStones(float dt)
        {
            heave-=dt;
            if(heave>0 || Stones<=0 || !Field.Closed) return;
            heave=.5f;
            Fighter thrower=null,mark=null;
            float best=StoneReach*StoneReach;
            foreach(var u in units)
            {
                if(u==Player || !u.Present || !u.Perched || u.Team==Stormers || u.Stagger>0 || u.Cooldown>.6f) continue;
                foreach(var foe in units)
                {
                    if(!foe.Present || foe.Team!=Stormers || foe.Perched || foe.Climbing || foe.Position.z-Field.Center.z is <-2.2f or >2.2f) continue;
                    float d=Vector3.ProjectOnPlane(foe.Position-u.Position,Vector3.up).sqrMagnitude;
                    if(d<best){best=d;thrower=u;mark=foe;}
                }
            }
            if(!thrower) return;
            Heave(thrower,mark.Position);
            heave=Plan.difficulty==Temper.Elite?7:9;
        }
        void Heave(Fighter by,Vector3 target)
        {
            Stones--;
            by.Shoot(by==Player?1.3f:2);
            projectiles.Drop(by,by.Position+Vector3.up*1.3f+Vector3.back*1.2f,target);
            cues.Play("Swing",by.Position,.5f);
        }
        void DropStone()
        {
            if(Stones<=0){Announce("No stones left");return;}
            var aim=projectiles.AimPoint(Player,chase.Aim);
            // Nobody can look straight down past the battlements, so a stone finds whoever is nearest to the aim.
            Fighter mark=null;
            float best=16;
            foreach(var u in units)
            {
                if(!u.Present || u.Team!=Stormers || u.Perched || Field.Inside(u.Position)) continue;
                float under=Vector3.ProjectOnPlane(u.Position-Player.Position,Vector3.up).sqrMagnitude;
                if(under>StoneReach*StoneReach) continue;
                float d=Mathf.Min(under,Vector3.ProjectOnPlane(u.Position-aim,Vector3.up).sqrMagnitude);
                if(d<best){best=d;mark=u;}
            }
            var way=Vector3.ProjectOnPlane(aim-Player.Position,Vector3.up);
            Heave(Player,mark?mark.Position:Field.Ground(Player.Position+Vector3.ClampMagnitude(way,StoneReach)));
        }

        // The last fight. Whoever still stands when the courtyard falls meets again in the great hall.
        public bool InHall {get;private set;}
        const int HallSide=8;
        float doorway;
        int hallFoes;
        readonly List<Fighter> lastGuard=new();
        // The best of the garrison never leave the hall.
        Roster household;

        // Part of a garrison waits in the hall from the beginning.
        Roster Garrison()
        {
            household=null;
            if(Plan.town || Plan.goal!=Goal.Siege || !Plan.hall || Plan.enemies.foot<6) return Plan.enemies;
            var yard=Plan.enemies.Copy();
            int n=Mathf.Clamp(yard.Total/4,2,8);
            household=new Roster(0,0);
            int elite=Mathf.Min(n,yard.elites[0]),veteran=Mathf.Min(n-elite,yard.veterans[0]);
            household.Add(0,n,veteran,elite);
            yard.elites[0]-=elite;yard.veterans[0]-=veteran;yard.foot-=n;
            return yard;
        }
        public int Waiting(Company team)
        {
            int n=0;
            foreach(var u in units) if(u.Away && u.Alive && u.Team==team) n++;
            if(!InLastStand && team==Company.Raider && household!=null) n+=household.Total;
            return n;
        }

        // False when the fight ends in the courtyard.
        bool LastStand()
        {
            if(InLastStand || (Plan.town ? streetGuard==0 : !Plan.hall || Leaderless || !Player.Alive)) return false;
            // Street reserves are real soldiers, even when nobody survived the courtyard.
            bool foes=Waiting(Company.Raider)>0;
            foreach(var u in units) if(u.Present && u.Team==Company.Raider && !u.Summoned && !u.Brain.Fleeing) foes=true;
            if(!foes) return false;
            bool ours=Stormers==Company.Guard;
            // One captain cannot hold a hall alone.
            if(!ours && Count(Company.Guard)+Waiting(Company.Guard)<3) return false;
            if(Player.Mounted) Player.Mount(false);
            Horse.Root.gameObject.SetActive(false);
            foreach(var s in strays) s.Root.gameObject.SetActive(false);
            strays.Clear();
            foreach(var d in drops) Destroy(d.Root.gameObject);
            drops.Clear();weaponNear=null;
            foreach(var f in fallenFlags)Destroy(f.flag.gameObject);
            fallenFlags.Clear();
            Field.Ladders.Clear();
            for(int side=0;side<2;side++) if(rites[side]!=null){Destroy(rites[side].Sign.gameObject);rites[side]=null;}
            CastTime=0;
            foreach(var u in units)
            {
                if(u==Player || !u.Present) continue;
                // Whoever has lost heart, and every spirit, stays behind.
                if(u.Summoned || u.Brain.Fleeing){u.Rout();continue;}
                if(u.Mounted) u.Mount(false);
                if(u.Ride!=null){u.Ride.Root.gameObject.SetActive(false);u.Ride=null;}
                u.StepOut();
            }
            InStreet=Plan.town;
            InHall=!InStreet;
            string banner=BattlePlan.Color(ours?Plan.opposing:Plan.allied);
            if(Player.Perched)Player.Descend(Field.Point(0,9));
            if(InStreet)Field.EnterStreet(banner,LargeTown);
            else Field.EnterHall(banner);
            if(household!=null)
            {
                foreach(var u in units) if(u.Lord<0 && u.Team==Company.Raider && u.Alive && u.Away) lastGuard.Add(u);
                for(int i=0;i<household.Total;i++)
                {
                    // The household is never made up of recruits.
                    var u=Spawn(Company.Raider,Role.Infantry,0,3,tier:Mathf.Max(1,household.TierAt(i)));
                    u.Slot=foeGroups[(int)u.Division]++;
                    if(Plan.difficulty==Temper.Elite) u.Train(15);
                    u.StepOut();
                }
                household=null;
            }
            hallFoes=Waiting(Company.Raider);
            foreach(var o in troopOrders){o.CancelSpecial();o.Order=Order.Charge;o.Priority=Group.All;o.Watch=o.OnFoot=o.HoldFire=false;}
            TakeBack();
            if(Player.Alive)
            {
                Player.Teleport(Field.Point(0,InStreet?(ours?-8:8):ours?-2.4f:2.2f),ours?0:180);
                Player.Crouch(false);
            }
            chase.Face(ours?0:180);
            for(int i=0;i<LastSide;i++){Admit(Company.Guard,i);Admit(Company.Raider,i);}
            if(Leaderless) NextWatched();
            Physics.SyncTransforms();
            doorway=5;Progress=0;
            hud.SetScreen(State);
            if(InStreet)Announce(ours?"They defend the street":"Hold the street");
            else Announce(ours?"Their last men stand in the great hall":"Hold the great hall. There is nowhere left to go");
            cues.Play("Horn");
            return true;
        }

        // The next one through the door: leaders first, then the strongest.
        bool Admit(Company team,int place)
        {
            if(Count(team)>=LastSide) return false;
            Fighter next=null;
            float best=float.MinValue;
            foreach(var u in units)
            {
                if(!u.Away || !u.Alive || u.Team!=team) continue;
                float worth=(u.Title!=null?400:0)+(u.Job==Role.Infantry?80:u.Job==Role.Cavalry?60:0)+40*u.Tier+u.Health-(lastGuard.Contains(u)?200:0);
                if(worth>best){best=worth;next=u;}
            }
            if(!next) return false;
            bool south=team==Stormers;
            float x=(place%5-2)*1.25f,z=(south?-4.2f:3)+(place/5)*(south?1.1f:-1.1f);
            // The captain's own people stand to the left and right, so the view stays clear.
            if(team==Company.Guard){x=(place%6<3?place%6-3.5f:place%6-1.5f)*1.2f;z=(south?-2.6f:2.4f)+(place/6)*(south?-1.2f:1.2f);}
            if(InStreet)
            {
                x=(place%8-3.5f)*1.8f;
                z=(south?-1:1)*(9+2*(place/8));
            }
            // Keep clear of the seat at the far end and of whoever already stands there.
            var at=Field.Point(x,z);
            for(int i=0;i<12;i++)
            {
                bool taken=false;
                foreach(var u in units) if(u.Present && Vector3.ProjectOnPlane(u.Position-at,Vector3.up).sqrMagnitude<.8f){taken=true;break;}
                if(!taken) break;
                at=Field.Point(-5+i%6*2,z+(i/6)*(south?1.2f:-1.2f));
            }
            next.StepIn(at,south?0:180);
            next.Courage=100;
            return true;
        }

        void ResolveHall(float dt)
        {
            doorway-=dt;
            if(doorway<=0)
            {
                doorway=2.2f;
                bool more=Admit(Company.Guard,1);
                more|=Admit(Company.Raider,3);
                if(more) Physics.SyncTransforms();
            }
            int left=Count(Company.Raider)+Waiting(Company.Raider);
            if(left==0){End(true);return;}
            // Attackers who lose two thirds of their number at the door go home.
            if(Stormers==Company.Raider && hallFoes>=6 && left*3<=hallFoes){Announce(InStreet?"The enemy gives up the street":"The enemy gives up the hall");End(true);return;}
            if(!Player.Alive && Count(Company.Guard)+Waiting(Company.Guard)==0) End(false);
        }
    }
}
