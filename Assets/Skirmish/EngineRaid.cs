using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        // One battle, one set of people and siegeworks. Never activate a reserve
        // that was already off the field when the party went out.
        readonly List<(Fighter unit,Vector3 home,bool wall,bool borrowed)> posts=new();
        public bool Raiding {get;private set;}
        const float AlarmTime=14;
        bool sounded;
        float sabotage;
        bool AtGate=>Vector3.ProjectOnPlane(Player.Position-Field.Point(0,-1),Vector3.up).sqrMagnitude<16;
        string RaidMission=>(sounded?"Reinforcements":$"Alarm in   {Mathf.CeilToInt(AlarmTime-Elapsed)} s")+"   /   "+
            (Ram==null && Tower==null && Engine==null?"Return to the gate":"Wreck engines and return to the gate");

        void BeginRaid()
        {
            if(Ram==null && Tower==null && Engine==null)return;
            Raiding=true;
            var party=units.FindAll(u=>u!=Player && u.Team==Company.Guard && u.Present && !u.Perched && u.Title==null);
            party.Sort((a,b)=>b.Mounted.CompareTo(a.Mounted));
            int riders=0,guards=0;
            foreach(var u in units)
            {
                if(u==Player || !u.Present)continue;
                int slot=party.IndexOf(u);
                bool ride=slot>=0 && slot<4;
                posts.Add((u,u.Position-Vector3.up*(u.Perched?Battlefield.WallTop:.04f),u.Perched,ride && !u.Mounted));
                if(ride)
                {
                    var at=Field.Point((riders%2==0?-1:1)*(2+riders/2*2.5f),-3);
                    u.Teleport(at,180);
                    if(u.Ride==null)u.Ride=new Steed(models,at);
                    u.Mount(true);
                    u.Ride.Root.position=u.Position;
                    riders++;
                }
                else if(u.Team==Stormers && guards<Mathf.Min(5,Mathf.Max(1,Plan.enemies.Total/3)) && u.Lord<0)
                {
                    u.Teleport(Field.Point((guards-2)*3,-18),0);
                    guards++;
                }
                else
                {
                    u.StepOut();
                    if(u.Ride!=null)u.Ride.Root.gameObject.SetActive(false);
                }
            }
            Player.Teleport(Field.Point(0,-5.5f),180);
            Horse.Root.SetPositionAndRotation(Player.Position,Player.transform.rotation);
            Player.Mount(true);
            Number();
            Announce("Use beside engines to sabotage them");
        }

        void RaidStep()
        {
            if(sounded || Elapsed<AlarmTime)return;
            sounded=true;
            foreach(var (u,home,_,_) in posts)
            {
                if(!u.Away || u.Team!=Stormers)continue;
                u.StepIn(home,0);
                if(u.Ride!=null)u.Ride.Root.gameObject.SetActive(true);
            }
            cues.Play("Horn");
            Announce("Reinforcements");
        }

        Siegework NearbyWorks()
        {
            if(Ram!=null && Ram.Near(Player.Position,1.4f))return Ram;
            if(Tower!=null && Tower.Near(Player.Position,1.4f))return Tower;
            if(Engine!=null && Engine.Near(Player.Position,1.4f))return Engine;
            return null;
        }
        string RaidReach()
        {
            if(AtGate)return "Return to the gate";
            var target=NearbyWorks();
            return target==null?null:"Sabotage   /   "+target.Name+"   /   "+target.Health;
        }
        bool RaidUse()
        {
            if(AtGate){EndRaid();return true;}
            var target=NearbyWorks();
            if(target==null)return false;
            if(Elapsed>=sabotage && Player.CanAttack)
            {
                sabotage=Elapsed+1.5f;
                cues.Play("Shield",target.Position,.8f);
                projectiles.Burst(target.Position+Vector3.up,1.4f,"+E0B07A");
                Wreck(target.Position,0,180,Player.Team);
            }
            return true;
        }

        void EndRaid()
        {
            Raiding=false;
            if(Player.Mounted)Player.Mount(false);
            rideSpeed=0;
            Player.Ride=Horse;
            Horse.Root.position=Field.Point(3,12);
            if(Player.Alive)Player.StepIn(Field.Point(0,9),180);
            foreach(var (u,home,wall,borrowed) in posts)
            {
                if(!u.Alive || u.Routed)continue;
                if(borrowed)
                {
                    if(u.Mounted)u.Mount(false);
                    if(u.Ride!=null)u.Ride.Root.gameObject.SetActive(false);
                    u.Ride=null;
                }
                u.StepIn(home,u.Team==Stormers?0:180);
                if(wall)u.Perch(Battlefield.WallTop);
                if(u.Ride!=null){u.Ride.Root.position=u.Position;u.Ride.Root.gameObject.SetActive(true);}
                u.Target=null;
                u.Brain.Think=u.Brain.Repath=0;
            }
            posts.Clear();
            Number();
            Issue(Group.All,Order.Charge,Player.Position);
            chase.Face(180);
            Physics.SyncTransforms();
            Announce("The assault begins");
        }
    }
}
