using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Walls of ice, which stand for a while and then melt.
    public sealed partial class Battlefield
    {
        public const float IceTime=15;
        const float IceSize=1.5f, IcePitch=1.35f;
        const int IceBlocks=5;
        sealed class Ice
        {
            public readonly List<(GameObject body,Bounds bounds)> Blocks=new();
            public float Left=IceTime;
        }
        readonly List<Ice> ice=new();
        public int IceWalls=>ice.Count;

        // Where the blocks of a new wall would stand. Nobody may be frozen into it.
        List<Vector3> IceSpots(Vector3 at,Vector3 facing,IReadOnlyList<Fighter> units)
        {
            var along=Vector3.Cross(Vector3.up,facing).normalized;
            var spots=new List<Vector3>();
            for(int i=0;i<IceBlocks;i++)
            {
                var spot=Ground(at+along*((i-(IceBlocks-1)*.5f)*IcePitch));
                bool free=true;
                foreach(var u in units)
                    if(u.Present && Vector3.ProjectOnPlane(u.Position-spot,Vector3.up).sqrMagnitude<1.7f){free=false;break;}
                foreach(var w in walls) if(w.Contains(spot+Vector3.up)) free=false;
                if(free) spots.Add(spot);
            }
            return spots;
        }
        public bool RoomForIce(Vector3 at,Vector3 facing,IReadOnlyList<Fighter> units)=>IceSpots(at,facing,units).Count>=3;

        public void RaiseIce(Vector3 at,Vector3 facing,IReadOnlyList<Fighter> units)
        {
            var wall=new Ice();
            foreach(var spot in IceSpots(at,facing,units))
            {
                int k=wall.Blocks.Count;
                var size=new Vector3(IceSize,2.3f,IceSize);
                var body=Node(null,"Ice",spot+Vector3.up*size.y*.5f).gameObject;
                body.AddComponent<BoxCollider>().size=size;
                m.Part(body.transform,k%2==0?"BFEBF7":"A5DDF0",Vector3.zero,size);
                m.Part(body.transform,"D8F5FC",new(.1f,size.y*.5f+.15f,-.05f),new(.8f,.7f+k%3*.25f,.8f),'c',k%2==0?6:-7);
                wall.Blocks.Add((body,new Bounds(body.transform.position,size)));
            }
            foreach(var b in wall.Blocks) walls.Add(b.bounds);
            ice.Add(wall);
            Bake();
        }

        public void Thaw(float dt)
        {
            bool gone=false;
            for(int i=ice.Count-1;i>=0;i--)
            {
                ice[i].Left-=dt;
                if(ice[i].Left>0) continue;
                foreach(var (body,bounds) in ice[i].Blocks)
                {
                    body.SetActive(false);
                    Object.Destroy(body);
                    walls.Remove(bounds);
                }
                ice.RemoveAt(i);gone=true;
            }
            if(gone) Bake();
        }
    }

    // A ritual. Several mages stand together and call down a comet.
    public sealed class Rite
    {
        public Fighter Leader;
        public readonly List<Fighter> Circle=new();
        public Vector3 Target;
        public float Left, Beat;
        public Transform Sign;
    }

    // Spells that do more than fly and burst.
    public sealed partial class Skirmish
    {
        public const float WardTime=12, SpiritTime=30, BlinkRange=12, LightningRange=26, IceRange=18, RiteRange=40, RiteRest=60;
        public const int RiteLeast=3, RiteMost=5;
        const float RiteReach=10;

        // Where the captain looks, and a way to turn that view.
        public Ray View=>chase.Aim;
        public void Look(Vector2 degrees){chase.Turn(degrees);chase.Frame(Player,false,false,0);}

        float Grace(Fighter caster)=>caster.Gear.Has(Perk.WideGrace)?196:81;
        // A runestaff in the hand strengthens spells. Soldiers have less practice than the captain.
        int SpellForce(Fighter caster,int force)
        {
            if(caster.Gear.weapon.Has(Trait.Channels)) force=force*6/5;
            return (caster==Player?force:force/2)+caster.Gear.focus*3;
        }

        // Whether the spell would do anything. The captain pays no mana for one that would not.
        bool Feasible(Fighter caster,Art art,Vector3 target,out string why)
        {
            why=null;
            switch(art)
            {
                case Art.Lightning: if(!Mark(caster,target)) why="Nobody there to strike"; break;
                case Art.Icewall:
                    if(Vector3.ProjectOnPlane(target-caster.Position,Vector3.up).magnitude>IceRange) why="Too far away";
                    else if(!Field.RoomForIce(target,target-caster.Position,units)) why="No room for a wall of ice";
                    break;
                case Art.Blink: if(!Landing(target).HasValue) why="No room to land"; break;
                case Art.Summon: if(Spirits(caster)>=(caster==Player?2:1)) why="Your spirits are still here"; break;
                case Art.Comet:
                    int side=(int)caster.Team;
                    if(InHall){why="Not under a roof";break;}
                    if(rites[side]!=null || riteRest[side]>0) why="The mages must rest first";
                    else if((target-caster.Position).magnitude>RiteRange) why="Too far away";
                    else if(Gathered(caster).Count<RiteLeast) why="A ritual needs two mages near you";
                    break;
            }
            return why==null;
        }

        void Weave(Fighter caster,Art art,Vector3 target)
        {
            switch(art)
            {
                case Art.Lightning: Fork(caster,Mark(caster,target)); break;
                case Art.Icewall:
                    Field.RaiseIce(target,target-caster.Position,units);
                    projectiles.Burst(Field.Ground(target)+Vector3.up,3,"+BFEBF7");
                    break;
                case Art.Blink: Blink(Landing(target).Value); break;
                case Art.Summon: summons.Add(caster); break;
                case Art.Comet: BeginRite(caster,target); break;
                case Art.Ward:
                    foreach(var u in units)
                        if(u.Present && u.Team==caster.Team && (u.Position-caster.Position).sqrMagnitude<=Grace(caster)) u.Shelter(Worn(caster,u,30+caster.Gear.focus*4),WardTime);
                    projectiles.Burst(caster.Chest,4,"+8FC7FF");
                    if(caster==Player) Announce("Company shielded");
                    break;
            }
        }

        // Lightning strikes the enemy nearest to the aim, then leaps on, weaker each time.
        Fighter Mark(Fighter caster,Vector3 at)=>Closest(caster,at,caster.Chest,2.6f,LightningRange,null);
        Fighter Closest(Fighter caster,Vector3 at,Vector3 from,float reach,float range,List<Fighter> skip)
        {
            Fighter found=null;
            float best=reach*reach;
            foreach(var u in units)
            {
                if(!u.Present || u.Team==caster.Team || skip!=null && skip.Contains(u)) continue;
                float d=Mathf.Min((u.Chest-at).sqrMagnitude,(u.Position-at).sqrMagnitude);
                if(d>best || (u.Chest-from).sqrMagnitude>range*range || Field.Blocked(from,u.Chest)) continue;
                best=d;found=u;
            }
            return found;
        }
        void Fork(Fighter caster,Fighter target)
        {
            int force=SpellForce(caster,Plan.weather==Weather.Rain?72:60);
            var struck=new List<Fighter>();
            var from=caster.Chest+Vector3.up*.3f;
            for(int i=0;i<4 && target;i++)
            {
                projectiles.Arc(from,target.Chest);
                projectiles.Burst(target.Chest,.7f,"+D9CCFF");
                from=target.Chest;struck.Add(target);
                Damage(caster,target,Worn(caster,target,force),Wound.Fire);
                Wreck(from,.6f,force/2,caster.Team);
                force=Mathf.Max(1,force*7/10);
                target=Closest(caster,from,from,6,6,struck);
            }
        }

        // The place a short jump through the air leads to: along the aim, never through a wall or into somebody.
        Vector3? Landing(Vector3 toward)
        {
            var way=Vector3.ProjectOnPlane(toward-Player.Position,Vector3.up);
            float far=Mathf.Min(BlinkRange,way.magnitude);
            way=way.sqrMagnitude<.01f?Player.transform.forward:way.normalized;
            for(float d=far;d>=2;d-=.5f)
            {
                var spot=Field.Clamp(Player.Position+way*d);
                if(Vector3.ProjectOnPlane(spot-Player.Position,Vector3.up).magnitude<1.9f || Field.Blocked(Player.Chest,spot+Vector3.up*1.1f,.45f)) continue;
                bool taken=false;
                foreach(var u in units) if(u!=Player && u.Present && Vector3.ProjectOnPlane(u.Position-spot,Vector3.up).sqrMagnitude<.8f){taken=true;break;}
                if(!taken) return spot;
            }
            return null;
        }
        void Blink(Vector3 spot)
        {
            projectiles.Burst(Player.Chest,1.4f,"+E4C8FF");
            if(Player.Perched) Player.Descend(spot);
            else
            {
                if(Player.Aloft) spot.y=Mathf.Max(spot.y,Player.Position.y);
                Player.Teleport(spot,Player.transform.eulerAngles.y);
            }
            if(Player.Mounted) Player.Ride.Root.position=Player.Position;
            projectiles.Burst(Player.Chest,1.4f,"+E4C8FF");
        }

        // A spirit guard. It fights like a trained foot soldier and is no part of the army's numbers.
        readonly List<Fighter> summons=new();
        int Spirits(Fighter caster)
        {
            int n=0;
            foreach(var c in summons) if(c==caster) n++;
            foreach(var u in units) if(u.Master==caster && u.Present) n++;
            return n;
        }
        void Conjure(float dt)
        {
            foreach(var caster in summons)
            {
                if(!caster.Present) continue;
                var at=ClearSpawn(Field.Clamp(caster.Position+caster.transform.forward*1.8f));
                var kit=new Loadout{mail=Mail.Chain,weapon=Weapon.Sword,power=1+caster.Gear.focus,skill=2+caster.Gear.focus};
                var u=Spawn(caster.Team,Role.Infantry,at.x-Field.Center.x,at.z-Field.Center.z,kit,1,"+8FDCFF");
                u.transform.rotation=caster.transform.rotation;
                u.Master=caster;u.Lasting=SpiritTime;
                u.Slot=(u.Team==Company.Guard?groups:foeGroups)[(int)u.Division]++;
                projectiles.Burst(u.Chest,1.6f,"+8FDCFF");
                if(caster==Player) Announce("A spirit joins you");
            }
            if(summons.Count>0){summons.Clear();Physics.SyncTransforms();}
            foreach(var u in units)
            {
                if(!u.Summoned || u.Routed) continue;
                u.Lasting-=dt;
                if(u.Alive && u.Lasting>0) continue;
                projectiles.Burst(u.Chest,1.2f,"+8FDCFF");
                u.Rout();
            }
        }

        // One ritual a side. Whoever is hit falls out of the circle, and two casters at least must finish it.
        readonly Rite[] rites=new Rite[2];
        readonly float[] riteRest=new float[2];
        public Rite Ritual(Company team)=>rites[(int)team];
        public float RitualRest(Company team)=>riteRest[(int)team];

        List<Fighter> Gathered(Fighter leader)
        {
            var circle=new List<Fighter>{leader};
            foreach(var u in units)
                if(circle.Count<RiteMost && u!=leader && u!=Player && u.Present && u.Team==leader.Team && u.Job==Role.Mage && !u.Climbing && u.Stagger<=0 &&
                    !u.Brain.Fleeing && (u.Position-leader.Position).sqrMagnitude<RiteReach*RiteReach) circle.Add(u);
            return circle;
        }

        void BeginRite(Fighter leader,Vector3 target)
        {
            var rite=new Rite{Leader=leader,Target=Field.Ground(Field.Clamp(target))};
            rite.Circle.AddRange(Gathered(leader));
            rite.Left=7-.7f*(rite.Circle.Count-RiteLeast);
            foreach(var u in rite.Circle) if(u.Brain!=null) u.Brain.Charging=0;
            float radius=CometRadius(rite.Circle.Count);
            rite.Sign=Node(null,"Ritual",rite.Target+Vector3.up*.07f);
            for(int i=0;i<24;i++)
            {
                var turn=Quaternion.Euler(0,i*15,0);
                models.Part(rite.Sign,i%2==0?"+FFB347":"+E07BFF",turn*Vector3.forward*(i%3==0?radius*.6f:radius),new(.8f,.05f,.14f)).localRotation=turn;
            }
            rites[(int)leader.Team]=rite;
            if(leader==Player){CastTime=rite.Left;cues.Charge();}
            Announce(leader.Team==Company.Guard?"The ritual begins   /   Mages "+rite.Circle.Count:"The enemy begins a ritual. Strike their mages");
        }

        public static float CometRadius(int casters)=>4.5f+.5f*casters;
        public static int CometForce(int casters)=>40+20*casters;
        bool Chanting(Fighter u)=>(int)u.Team<2 && rites[(int)u.Team]!=null && rites[(int)u.Team].Circle.Contains(u);
        void Drop(Fighter u)
        {
            if(Chanting(u)) rites[(int)u.Team].Circle.Remove(u);
        }

        void UpdateRites(float dt)
        {
            for(int side=0;side<2;side++)
            {
                riteRest[side]=Mathf.Max(0,riteRest[side]-dt);
                var rite=rites[side];
                if(rite==null) continue;
                rite.Circle.RemoveAll(u=>!u.Present || u!=Player && (u.Flash>0 || u.Stagger>0 || u.Brain.Fleeing));
                bool broken=rite.Circle.Count<2;
                rite.Left-=dt;
                rite.Sign.Rotate(0,50*dt,0);
                if(!broken && rite.Left>0)
                {
                    rite.Beat-=dt;
                    if(rite.Beat>0) continue;
                    rite.Beat=.45f;
                    foreach(var u in rite.Circle) projectiles.Arc(u.Chest,rite.Circle[0].Chest+Vector3.up*3);
                    continue;
                }
                rite.Sign.gameObject.SetActive(false);
                Destroy(rite.Sign.gameObject);
                rites[side]=null;
                riteRest[side]=broken?RiteRest/3:RiteRest;
                if(rite.Circle.Contains(Player)){CastTime=0;cues.Stop();}
                if(broken) Announce(side==0?"The ritual is broken":"The enemy ritual is broken");
                else projectiles.Comet(rite.Circle.Contains(rite.Leader)?rite.Leader:rite.Circle[0],rite.Target,rite.Circle.Count);
            }
        }

        // A comet hurts soldiers, engines and walls alike. It is weakest at the edge.
        public void Crash(Fighter caster,Vector3 at,int casters)
        {
            float radius=CometRadius(casters);
            int force=CometForce(casters);
            if(caster!=Player) force=force*3/5;
            foreach(var u in units)
            {
                if(!u.Present) continue;
                float d=Vector3.ProjectOnPlane(u.Position-at,Vector3.up).magnitude;
                if(d>radius || !u.Perched && Field.Blocked(at+Vector3.up*1.4f,u.Chest,.01f)) continue;
                bool foe=u.Team!=caster.Team || Plan.friendlyFire;
                Damage(caster,u,Worn(caster,u,force*Mathf.Lerp(1,.5f,d/radius)+caster.Gear.focus*3),Wound.Fire);
                if(!foe || !u.Present) continue;
                u.Stun(.9f,!u.Mounted);
                u.Ignite(caster,caster==Player?6:3);
            }
            // Engines and walls catch the whole force.
            Wreck(at,radius*.8f,casters*90,caster.Team);
            if(Plan.Walled && caster.Team==Stormers)
            {
                if(Vector3.ProjectOnPlane(Field.Weak-at,Vector3.up).magnitude<radius) HitWall(casters*110);
                if(Vector3.ProjectOnPlane(Field.Door-at,Vector3.up).magnitude<radius) HitGate(casters*80);
            }
            projectiles.Burst(at+Vector3.up*.5f,radius,"+FF7837");
            projectiles.Burst(at+Vector3.up*1.6f,radius*.7f,"+E07BFF");
            cues.Play("Gate",at,1);
        }

        // What a soldier's spell is worth right now, and where it should go.
        bool Useful(Fighter u,Art art,Fighter enemy,float distance,out Vector3 target)
        {
            target=u.Chest;
            switch(art)
            {
                case Art.Rally: return u.Haste<=0;
                case Art.Ward:
                    if(distance>14) return false;
                    int bare=0;
                    foreach(var f in units) if(f.Present && f.Team==u.Team && !f.Sheltered && (f.Position-u.Position).sqrMagnitude<=Grace(u)) bare++;
                    return bare>=3;
                case Art.Summon: return distance<20 && Spirits(u)==0;
                case Art.Icewall:
                    // Ice only helps against somebody who has to walk, and it must not stop friends.
                    if(Plan.Walled || enemy.Loaded || distance<6 || distance>15) return false;
                    target=Field.Ground(Vector3.Lerp(u.Position,enemy.Position,.5f));
                    foreach(var f in units) if(f!=u && f.Present && f.Team==u.Team && (f.Position-target).sqrMagnitude<20) return false;
                    return Field.IceWalls<3 && Field.RoomForIce(target,enemy.Position-u.Position,units);
                case Art.Comet: return Constellation(u,out target);
                case Art.Lightning: target=enemy.Chest;return Mark(u,target);
                default: target=enemy.Chest;return FieldKit.Attack(art);
            }
        }

        // The thickest crowd of enemies that none of the caster's friends stands in.
        bool Constellation(Fighter leader,out Vector3 target)
        {
            target=leader.Position;
            int side=(int)leader.Team;
            if(InHall || rites[side]!=null || riteRest[side]>0 || Elapsed<6 || Gathered(leader).Count<RiteLeast) return false;
            int best=2;
            foreach(var e in units)
            {
                if(!e.Present || e.Team==leader.Team || e.Perched) continue;
                float far=(e.Position-leader.Position).sqrMagnitude;
                if(far<100 || far>RiteRange*RiteRange*.8f) continue;
                int crowd=0;
                foreach(var o in units)
                {
                    if(!o.Present) continue;
                    float d=(o.Position-e.Position).sqrMagnitude;
                    if(d>30) continue;
                    if(o.Team==leader.Team){crowd=0;break;}
                    crowd++;
                }
                if(crowd<=best) continue;
                best=crowd;target=e.Position;
            }
            return best>2;
        }
    }
}
