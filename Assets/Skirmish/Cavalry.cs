using UnityEngine;

namespace Briarwatch
{
    // How a rider spends the time between two blows: up to the enemy, through him, and away for the next charge.
    public enum Pass { Approach, Through, Wheel, Brawl }

    // Mounted soldiers in the open. Lancers gallop through the ranks and turn for another charge. Riders with
    // bows and javelins circle out of reach until they have nothing left to shoot.
    public sealed partial class Skirmish
    {
        // Seconds before a lance is ready again, and how much of its speed a horse keeps when it runs somebody down.
        const float LanceRest=1, Shoved=.9f;
        // How far riders go on behind the enemy, and the room they need for the next charge.
        const float RideOn=9, RunUp=10;

        // A horse turns in a curve. It never moves sideways.
        static Vector3 Rein(Fighter u,Vector3 way,float speed)
        {
            way.y=0;
            if(way.sqrMagnitude<.01f) return Vector3.zero;
            way.Normalize();
            float turn=Vector3.Dot(u.transform.forward,way);
            return (u.transform.forward*.55f+way*.45f).normalized*(speed*Mathf.Lerp(.45f,1,(turn+1)*.5f));
        }

        float Gait(Fighter u)=>(9+u.Gear.riding*.67f)*(u.Ride!=null?Mathf.Min(1.1f,u.Ride.Pace):1);

        // Returns false when the rider should fight where he is.
        bool Gallop(Fighter u,Fighter enemy,float distance,float dt)
        {
            if(!u.Mounted || !Field.Open || !enemy) return false;
            var ai=u.Brain;
            ai.PassTime+=dt;
            ai.Pinned=u.Speed<2.4f && u.Stagger<=0?ai.Pinned+dt:0;
            var toward=Vector3.ProjectOnPlane(enemy.Position-u.Position,Vector3.up);
            bool past=Vector3.Dot(toward,u.transform.forward)<0;
            void Next(Pass pass){ai.Pass=pass;ai.PassTime=0;ai.Pinned=0;}
            switch(ai.Pass)
            {
                case Pass.Approach:
                    if(ai.Struck || distance<2.6f && (past || u.Speed>5))
                    {
                        ai.Struck=false;
                        ai.Beyond=Field.Clamp(u.Position+u.transform.forward*RideOn);
                        Next(Pass.Through);
                    }
                    else if(distance<4 && ai.Pinned>.3f) Next(Pass.Brawl);
                    // Too close to gain speed. Ride out first.
                    else if(distance<5 && u.Speed<4.5f && ai.PassTime>.5f) Next(Pass.Wheel);
                    break;
                case Pass.Through:
                    ai.Struck=false;
                    if(ai.Pinned>.35f) Next(Pass.Brawl);
                    else if((ai.Beyond-u.Position).sqrMagnitude<9 || ai.PassTime>2.2f) Next(distance<RunUp?Pass.Wheel:Pass.Approach);
                    break;
                case Pass.Wheel:
                    if(ai.Pinned>.9f) Next(Pass.Brawl);
                    else if(distance>=RunUp || ai.PassTime>2.6f) Next(Pass.Approach);
                    break;
                default:
                    if(ai.PassTime>1.8f) Next(Pass.Wheel);
                    return false;
            }
            Vector3 way;
            if(ai.Pass==Pass.Approach) way=ai.Travel(u,this,Field.Clamp(enemy.Position+enemy.Motion*Mathf.Min(1,distance/14)),20,"Charge");
            else if(ai.Pass==Pass.Through) way=ai.Travel(u,this,ai.Beyond,20,"Ride through");
            else
            {
                // Away from the enemy, and along the edge where the field ends.
                var away=-toward.normalized+u.transform.forward*.6f;
                var goal=u.Position+away.normalized*8;
                var safe=Field.Clamp(goal);
                if((safe-goal).sqrMagnitude>4) safe=Field.Clamp(u.Position+Vector3.Cross(Vector3.up,toward.normalized)*(ai.Flank*9));
                way=ai.Travel(u,this,safe,20,"Turn");
            }
            var v=Rein(u,way,Gait(u));
            AvoidCrowd(u,ref v,1.52f);
            u.Blocking=false;
            u.Move(v,way,dt,Field);
            // Strike whoever comes within reach on the way. A couched lance needs no swing.
            if(u.CanAttack && !u.Couched && distance<u.Reach*.9f && u.InArc(enemy) && Mathf.Abs(enemy.Position.y-u.Position.y)<2.4f)
            {
                u.LowStrike=enemy.Mounted;
                u.StartSwing(false,past || ai.StrikeIndex++%2==0?Line.Right:Line.Left);
            }
            return true;
        }

        public static bool Harries(Fighter u)=>u.Mounted && u.Loaded && u.Job!=Role.Captain;

        // Around the enemy at the distance their weapon likes, shooting all the while.
        bool Harry(Fighter u,Fighter enemy,float distance,float dt)
        {
            if(!Field.Open || !enemy || !Harries(u)) return false;
            var ai=u.Brain;
            bool thrown=Weaponry.Of(u.Gear.ranged).thrown;
            float reach=Mathf.Min(thrown?11:19,Sight);
            var toward=Vector3.ProjectOnPlane(enemy.Position-u.Position,Vector3.up).normalized;
            ai.PassTime+=dt;
            Vector3 way=toward;
            if(distance<reach+12)
            {
                way=Vector3.Cross(Vector3.up,toward)*ai.Flank+toward*Mathf.Clamp((distance-reach)/4,-1.8f,1.4f);
                var goal=u.Position+way.normalized*8;
                // Turn round at the edge of the field and in front of a wall.
                if(ai.PassTime>1.5f && ((Field.Clamp(goal)-goal).sqrMagnitude>4 || Field.Blocked(u.Position+Vector3.up,goal+Vector3.up,.6f)))
                {
                    ai.Flank=-ai.Flank;ai.PassTime=0;
                }
            }
            way=ai.Travel(u,this,Field.Clamp(u.Position+way.normalized*8),20,"Skirmish");
            var v=Rein(u,way,Gait(u)*.85f);
            AvoidCrowd(u,ref v,1.52f);
            u.Bow=true;u.Blocking=false;
            u.Move(v,way,dt,Field);
            if(!u.CanAttack || distance>reach+5 || Field.Blocked(u.Chest,enemy.Chest)) return true;
            u.Shots--;
            // Nobody aims as well from a galloping horse.
            float turn=u.Shots*2.4f+u.Slot,wide=Mathf.Min(1.3f,u.Speed*distance*.0055f);
            projectiles.Launch(u,enemy.Chest+enemy.Motion*(distance/40)+new Vector3(Mathf.Sin(turn),Mathf.Cos(turn*1.7f)*.4f,Mathf.Cos(turn))*wide,false);
            Alarm(enemy);
            cues.Play("Bow",u.Position,.35f);
            u.Shoot(Weaponry.Of(u.Gear.ranged).rest*1.15f);
            return true;
        }

        // Somebody shoots at this soldier. Whoever stands close raises a shield as well.
        const float UnderFire=1.6f, Neighbours=2.6f;
        void Alarm(Fighter at)
        {
            var centre=Cell(at.Position);
            for(int x=centre.x-1;x<=centre.x+1;x++)
                for(int z=centre.y-1;z<=centre.y+1;z++)
                    if(cells.TryGetValue(new Vector2Int(x,z),out var cell))
                        foreach(var mate in cell)
                            if(mate.Team==at.Team && mate.Brain!=null && (mate.Position-at.Position).sqrMagnitude<Neighbours*Neighbours) mate.Brain.Cover=UnderFire;
        }
        // Soldiers on foot walk behind their shields as long as arrows come and no enemy is close.
        bool TakesCover(Fighter u,float distance)=>u.Brain.Cover>0 && distance>5 && !u.Mounted && u.ShieldUp && u.Swing<=0 && u.Cooldown<=0 && u.Stagger<=0 &&
            (u.Team==Company.Guard || Plan.difficulty!=Temper.Recruit);

        // The shape in which a division meets what the other side has: shields against arrows, a square
        // against horses, a wedge for riders.
        Rank Array(Company team,Group group,Stance stance)
        {
            if(stance==Stance.Regroup) return Rank.Square;
            if(group==Group.Riders) return stance is Stance.Flank or Stance.Line?Rank.Wedge:Rank.Line;
            if(group!=Group.Foot || !Field.Open) return Rank.Line;
            int foes=0,shooters=0,riders=0,shields=0,foot=0;
            foreach(var u in units)
            {
                if(!u.Present) continue;
                if(u.Team==team){if(u.Division==Group.Foot && u!=Player){foot++;if(u.ShieldUp) shields++;}continue;}
                foes++;
                if(u.Mounted) riders++;
                if(u.Loaded) shooters++;
            }
            if(foot<4 || foes==0) return Rank.Line;
            if(riders*3>=foes && stance==Stance.Hold) return Rank.Square;
            return shooters*4>=foes && shields*2>=foot?Rank.Shieldwall:Rank.Line;
        }
    }
}
