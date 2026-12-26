using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum AssaultPost { Auto, Ram, Left, Right, Tower, Cover }

    public sealed partial class Battlefield
    {
        // A player walking into the stair at either end travels along its slope.
        // The existing interact shortcut still works from the landing.
        public bool WalkStairs(Fighter u,float forward,float dt)
        {
            if(Ladders.Count<2 || InnerHP>0 || u.Mounted || u.Aloft || u.Stagger>0)return false;
            var p=u.Position-Center;
            if(Mathf.Abs(Mathf.Abs(p.x)-10.4f)>.85f)return false;
            const float floor=7.55f,top=2.65f;
            if(!u.Perched)
            {
                if(forward>=0 || p.z<floor-.55f || p.z>floor+.35f)return false;
            }
            else if(p.z<top-.1f || p.z>floor || p.z<=top+.01f && forward<=.01f)return false;
            float z=Mathf.Clamp(p.z+forward*dt*.65f,top,floor);
            if(z>=floor && forward>0)u.Descend(Point(p.x,floor+.12f));
            else u.Station(Point(p.x,z),WallTop*Mathf.Clamp01((floor-z)/3.65f));
            return true;
        }

        void BuildStairs(int side)
        {
            for(int n=0;n<9;n++)
            {
                float height=(n+1)*WallTop/9;
                m.Part(null,Wood,Point(side*10.4f,7.25f-n*.39f)+Vector3.up*(height*.5f),new(1.6f,height,.4f));
            }
            // The end of each walk opens onto a fighting platform.
            m.Part(null,"93816D",Point(side*26,2.8f)+Vector3.up*(WallTop-.16f),new(4.2f,.3f,3.4f));
            foreach(int n in new[]{-1,0,1})
                m.Part(null,"AA9378",Point(side*26+n*1.5f,1.18f)+Vector3.up*(WallTop+.3f),new(.8f,.6f,.45f));
        }
    }

    public sealed partial class Skirmish
    {
        public static string PostName(AssaultPost post)=>post switch {
            AssaultPost.Left=>"Left ladder",AssaultPost.Right=>"Right ladder",
            AssaultPost.Ram=>"Ram crew",AssaultPost.Tower=>"Siege tower",
            AssaultPost.Cover=>"Covering fire",_=>"Automatic"
        };

        public void AssignPost(Group group,AssaultPost post)
        {
            if(Plan.goal!=Goal.Siege || !Field.Closed || InLastStand)return;
            Issue(group,Order.Charge,Player.Position);
            foreach(var d in troopOrders)if(group==Group.All || d==Orders(group))d.Post=post;
            if(post!=AssaultPost.Auto)
                foreach(var d in troopOrders)if(group==Group.All || d==Orders(group))d.OnFoot=true;
            Announce(group+"   /   "+PostName(post));
        }

        bool AssignedPost(Fighter u,out Vector3 spot,out string task,out bool busy)
        {
            spot=Field.Door;task="Breach";busy=false;
            var d=Orders(u.Under);
            var post=d.Post;
            if(post==AssaultPost.Ram && Ram==null || post==AssaultPost.Tower && Tower==null)
            {
                d.Post=AssaultPost.Auto;
                Announce("Engine lost   /   Automatic");
                return false;
            }
            if(post==AssaultPost.Auto)return false;
            if(post==AssaultPost.Cover)
            {
                if(!u.CanShoot || !needCover && (!u.Target || Field.Blocked(u.Chest,u.Target.Chest)))return false;
                spot=Field.Point((u.Slot%8-3.5f)*2,-7-u.Slot/8*2);task="Cover";return true;
            }
            if(post==AssaultPost.Ram){spot=Ram.Station(u.Slot%5);task="Ram";return true;}
            if(post==AssaultPost.Tower && !Tower.Docked){spot=Tower.Station(u.Slot%3);task="Tower";return true;}
            int side=post==AssaultPost.Tower?2:post==AssaultPost.Left?0:1;
            spot=Field.Ladders[side].foot;task="Escalade";
            if(FreeLadder(u.Position)==side){Scale(u,side);busy=true;}
            return true;
        }

        void LeaveParapet(Fighter u)
        {
            u.Descend(Field.Ladders[u.Position.x<Field.Center.x?0:1].landing+Vector3.forward);
            u.StormingWall=false;
        }

        Fighter WallOpponent(Fighter u,float range)
        {
            Fighter mark=null;
            foreach(var v in units)
            {
                if(!v.Present || !v.Perched || v.Team==u.Team || (u.Position.x-Field.Center.x)*(v.Position.x-Field.Center.x)<0)continue;
                float gap=Vector3.Distance(u.Position,v.Position);
                if(gap>=range || Mathf.Abs(u.Position.y-v.Position.y)>1.3f)continue;
                if(Field.Breached && (u.Position.x-Field.Center.x-Battlefield.BreachX)*(v.Position.x-Field.Center.x-Battlefield.BreachX)<0)continue;
                range=gap;mark=v;
            }
            return mark;
        }
        bool WallCombat(Fighter u,float dt)
        {
            var v=WallOpponent(u,u.StormingWall?30:3);
            if(!v)
            {
                if(!u.StormingWall)return false;
                LeaveParapet(u);
                return true;
            }
            u.Bow=false;u.Blocking=false;
            var delta=Vector3.ProjectOnPlane(v.Position-u.Position,Vector3.up);
            u.Move(delta.magnitude>u.Reach*.75f?delta.normalized*4:Vector3.zero,delta.normalized,dt,Field);
            if(u.CanAttack && delta.magnitude<u.Reach && u.InArc(v))u.StartSwing();
            return true;
        }
    }
}
