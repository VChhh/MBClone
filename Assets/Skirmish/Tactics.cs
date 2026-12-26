using UnityEngine;
using UnityEngine.AI;

namespace Briarwatch
{
    public sealed class Directive
    {
        public Order Order;
        public ArmOrder Weapons;
        public AssaultPost Post;
        public Defense Guard;
        public bool Spears;
        public Group Priority;
        public float Interval=>Spears?1.3f:Shape==Rank.Shieldwall?1.1f:Gap;
        public Rank Shape;
        public float Gap=1.65f;
        public Vector3 Point, Forward=Vector3.forward;
        // Watch: the ranks keep looking along Forward until the enemy reaches them.
        public bool HoldFire, OnFoot, Watch;
        // The division's own captain decides. Any order takes the division back.
        public bool Led;
        public Stance Advice;
        public float AdviceTime;
        public float PassUntil, VolleyAt;
        public bool Regrouping, Release;
        public void CancelSpecial()
        {
            Guard=Defense.Free;Spears=false;Post=AssaultPost.Auto;
            if(VolleyAt>0)HoldFire=false;
            PassUntil=VolleyAt=0;
            Regrouping=Release=false;
        }

        public Vector3 Offset(int i,int count)
        {
            int columns=Shape switch {
                Rank.Column => Mathf.Min(2,count),
                Rank.Square => Mathf.CeilToInt(Mathf.Sqrt(count)),
                // Large divisions stand wider, four ranks deep at most.
                _ => Mathf.Min(count,Mathf.Clamp(Mathf.CeilToInt(count*.25f),10,24))
            };
            if(Spears)columns=Mathf.Clamp((count+1)/2,1,16);
            columns=Mathf.Max(1,columns);
            int row=i/columns;
            float x=(i%columns)-(Mathf.Min(columns,count-row*columns)-1)*.5f;
            if(!Spears && Shape==Rank.Wedge)
            {
                // Successive chevrons keep a large group inside the arena.
                int flank=(i%11+1)/2;
                row=(i/11)*2+flank;
                x=i%11%2==0?flank:-flank;
            }
            return (Vector3.Cross(Vector3.up,Forward)*x-Forward*row)*Interval;
        }
    }

    public sealed class SoldierBrain
    {
        public readonly NavMeshPath Route=new();
        public float Think, Retaliate, Defend, Repath, Flank, Magic, Kick;
        public int StrikeIndex;
        public bool UseReserve;
        public float Charging;
        // A rider's charge, and how long a shield stays up against arrows. See Cavalry.cs.
        public Pass Pass;
        public float PassTime, Pinned, Cover;
        public Vector3 Beyond;
        public bool Struck;
        public Vector3 Waypoint;
        public bool Fleeing;
        public string Intent {get; private set;}
        public SoldierBrain(int index)
        {
            Think=index%5*.05f;
            StrikeIndex=index;
            Magic=1+index%4;
            Flank=index%2==0?-1:1;
        }

        public void ThinkAbout(Fighter unit,Skirmish game,float dt)
        {
            Think-=dt; Defend-=dt; Retaliate-=dt; Repath-=dt; Magic-=dt; Kick-=dt; Cover-=dt;
            // Nobody runs from the last fight in a hall.
            if (unit.Courage<18 && !Fleeing) Fleeing=!game.InLastStand;
            if (unit.Courage>=50) Fleeing=false;
            if(Think>0 && unit.Target && unit.Target.Present) return;
            Think=.23f;
            float best=float.PositiveInfinity;
            var marked=unit.Team==Company.Guard?game.Orders(unit.Under).Priority:Group.All;
            int chosen=-1;
            unit.Target=null;
            foreach(var other in game.Units)
            {
                if(!other.Present || unit.Team==other.Team) continue;
                float distance=(other.Position-unit.Position).sqrMagnitude;
                if(other.Perched && !unit.CanShoot) continue;
                // Out of reach overhead: only worth a look when nobody else is left.
                bool above=other.Aloft && !unit.CanShoot && other.Position.y-unit.Position.y>2;
                // While the gate stands, prefer enemies on the same side of the wall.
                bool separated=game.Field.Closed && !unit.Perched && game.Field.Inside(unit.Position)!=game.Field.Inside(other.Position);
                int priority=0;
                if(marked!=Group.All && !separated)
                {
                    // A soldier in contact must survive the melee before chasing the marked division.
                    if(distance<6.25f && !game.Field.Blocked(unit.Chest,other.Chest)) priority=2;
                    else if(other.Division==marked) priority=1;
                }
                if(unit.Mounted && other.Job is Role.Archer or Role.Mage) distance*=.56f;
                // Horses shy from pikes, and nobody on foot catches a rider who only wants to shoot.
                if(unit.Mounted && !other.Mounted && other.Gear.weapon.Has(Trait.Braces)) distance*=1.7f;
                if(!unit.Mounted && !unit.CanShoot && Skirmish.Harries(other)) distance*=3;
                if(separated) distance*=9;
                if(above) distance+=2500;
                if(priority<chosen || priority==chosen && distance>=best) continue;
                chosen=priority;best=distance;
                unit.Target=other;
            }
        }

        public Vector3 Travel(Fighter unit,Skirmish game,Vector3 goal,float speed,string intent)
        {
            Intent=intent;
            if(Repath<=0 || (Waypoint-unit.Position).sqrMagnitude<.55f)
            {
                Waypoint=game.Field.NextCorner(unit.Position,goal,Route);
                Repath=.28f;
            }
            var delta=Vector3.ProjectOnPlane(Waypoint-unit.Position,Vector3.up);
            return Vector3.ClampMagnitude(delta*3,speed);
        }
    }
}
