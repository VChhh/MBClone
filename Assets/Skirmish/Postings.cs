using UnityEngine;

namespace Briarwatch
{
    public enum Defense { Free, Gate, Left, Right, Towers, Reserve }

    public sealed partial class Skirmish
    {
        public static string WatchName(Defense post)=>post switch {
            Defense.Left=>"Watch left ladder", Defense.Right=>"Watch right ladder",
            Defense.Towers=>"Hold the towers", Defense.Reserve=>"Yard reserve",
            Defense.Gate=>"Defend the gate", _=>"Automatic"
        };

        public bool CanPost=>Plan.goal==Goal.Hold && !InLastStand && !Raiding && OrdersAvailable;

        public void PostDefense(Group group,Defense post)
        {
            if(!CanPost)return;
            var point=post switch {
                Defense.Left=>Field.Ladders[0].landing,Defense.Right=>Field.Ladders[1].landing,
                Defense.Reserve=>Field.Point(0,14),_=>Field.Point(0,6.4f)
            };
            Issue(group,post==Defense.Free?Order.Charge:Order.Hold,point);
            foreach(var d in troopOrders)
            {
                if(group!=Group.All && d!=Orders(group))continue;
                d.Guard=post;
                if(post==Defense.Free)continue;
                d.Forward=Vector3.back;d.OnFoot=true;d.Watch=true;
            }
            Announce(group+"   /   "+WatchName(post));
        }

        // Give archers already on the parapet a route. Others go up the
        // inside stairs in turn. Keep the flanks clear of the gatehouse.
        bool TowerDuty(Fighter u,Directive d,float dt)
        {
            if(d.Guard==Defense.Free || !CanPost || u.Brain.Fleeing)return false;
            if(d.Guard!=Defense.Towers)
            {
                if(u.Perched)LeaveParapet(u);
                return false;
            }
            int side=u.Perched?(u.Position.x<Field.Center.x?-1:1):u.Slot%2==0?-1:1;
            if(!u.Perched)
            {
                if(u.Mounted)u.Mount(false);
                var stair=Field.Point(side*10.4f,7.55f);
                if(u.Target && (u.Position-u.Target.Position).sqrMagnitude<9)return false;
                if((u.Position-stair).sqrMagnitude>3)
                {
                    var walk=u.Brain.Travel(u,this,stair,4,"Stairs");
                    u.Move(walk,walk,dt,Field);
                }
                else u.Station(Field.Point(side*10.4f,2.65f),Battlefield.WallTop);
                return true;
            }
            if(WallCombat(u,dt))return true;
            float x=Field.Center.x+side*(26-u.Slot/2%13*1.55f);
            float next=Field.RampartStep(u.Position.x,Mathf.Clamp(x-u.Position.x,-3*dt,3*dt));
            if(Mathf.Abs(next-u.Position.x)>.001f && u.Stagger<=0)
            {
                var p=u.Position;p.x=next;u.transform.position=p;
                u.Move(Vector3.zero,Vector3.back,dt,Field);
            }
            else if(u.Shots>0 && !d.HoldFire)HoldRampart(u,u.Target,dt);
            else u.Move(Vector3.zero,Vector3.back,dt,Field);
            return true;
        }

        public void SpearRanks(Group group)
        {
            if(!OrdersAvailable || Inspecting)return;
            bool set=!Orders(group).Spears;
            Issue(group,Order.Hold,Player.Position+chase.Heading*Vector3.forward*3);
            foreach(var d in troopOrders)
            {
                if(group!=Group.All && d!=Orders(group))continue;
                d.Spears=set;
                if(set){d.OnFoot=true;d.Watch=true;}
            }
            Announce(set?"Brace spears":"Release spears");
        }

        // Keep points facing out. An incoming horse can break through the side
        // and infantry in contact still need the ordinary melee decisions.
        bool SetSpears(Fighter u,Directive d,bool armed,ref Vector3 v,ref Vector3 face)
        {
            if(!d.Spears || !armed || u.Mounted || u.Stagger>0 || u.Swing>0 || u.Brain.Fleeing)return false;
            var at=d.Point+d.Offset(u.Slot,groups[(int)u.Under]);
            if(Vector3.ProjectOnPlane(at-u.Position,Vector3.up).sqrMagnitude>1.6f)return false;
            foreach(var e in units)
            {
                if(!e.Present || !e.Mounted || e.Team==u.Team)continue;
                var gap=e.Position-u.Position;
                if(gap.sqrMagnitude>144 || Vector3.Dot(gap.normalized,d.Forward)<.55f)continue;
                v=Vector3.zero;face=d.Forward;u.Bow=false;u.Blocking=true;
                return true;
            }
            return false;
        }

        // Only the inspecting captain moves. The clock and all combat remain stopped.
        public bool Inspecting {get;private set;}
        string InspectionGoal=>"Inspect ranks   /   "+Selected+"   /   Interact to place   /   Attack to start";
        float MusterLimit=>Field.Center.z-Mathf.Max(5,Field.South*.45f);
        void StartInspection()
        {
            if(!Plan.inspect || Plan.waylay || Plan.singleCombat || !Field.Open || Plan.goal!=Goal.Rout ||
                InService || Plan.caravan!=null || Plan.camp)return;
            Inspecting=true;
            Selected=NextGroup(Group.All);
            TakeBack();
        }

        public void PlaceRanks()
        {
            if(!Inspecting || Selected==Group.All)return;
            var front=chase.Heading*Vector3.forward;
            Vector3 p=Player.Position+front*3;
            p.z=Mathf.Min(p.z,MusterLimit);
            Issue(Selected,Order.Hold,p);
            var d=Orders(Selected);
            foreach(var u in units)
            {
                if(u==Player || u.Team!=Company.Guard || u.Under!=Selected || !u.Present)continue;
                Vector3 desired=d.Point+d.Offset(u.Slot,groups[(int)Selected]);
                desired.z=Mathf.Min(desired.z,MusterLimit);
                var at=ClearSpawn(Field.Clamp(desired));
                if(at.z>MusterLimit || Field.Blocked(at+Vector3.up,at+Vector3.up*1.8f,.6f))continue;
                u.Teleport(at,chase.Heading.eulerAngles.y);
                if(u.Mounted)u.Ride.Follow(u,0);
            }
            Physics.SyncTransforms();
        }
        void InspectStep(float dt)
        {
            var c=Controls;
            if(c.Attack || c.Start)
            {
                Inspecting=false;
                Announce("Battle joined");cues.Play("Horn");
                return;
            }
            chase.Turn(Options.Turn(c.Pointer,c.Stick,dt));
            var move=chase.Heading*new Vector3(c.Move.x,0,c.Move.y)*(c.Sprint?8:5);
            if(Player.Position.z+move.z*dt>MusterLimit)move.z=0;
            Player.Move(move,chase.Heading*Vector3.forward,dt,Field);
            Player.Pose(dt);
            chase.Frame(Player,false,false,dt);
            if(c.GroupNext || c.Order)CycleGroup();
            if(c.Mount || c.Focus)PlaceRanks();
        }
    }
}
