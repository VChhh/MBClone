using UnityEngine;

namespace Briarwatch
{
    // Facing a direction, and handing the command to somebody else for a while.
    public sealed partial class Skirmish
    {
        // Turn the ranks where the captain looks. They keep their ground, and watch that way until the next order.
        public void Face(Group group)
        {
            TakeBack();
            var forward=chase.Heading*Vector3.forward;
            foreach(var o in troopOrders)
            {
                if(group!=Group.All && o!=Orders(group)) continue;
                // A charge has no ranks to turn, so it stops where it is.
                if(o.Order is Order.Charge or Order.Retreat){o.Order=Order.Hold;o.Point=Field.Clamp(Whereabouts(o));}
                o.CancelSpecial();o.Priority=Group.All;
                o.Led=false;
                o.Forward=forward;
                o.Watch=true;
            }
            Regroup=Orders(Group.All).Order==Order.Follow;
            foreach(var unit in units)
                if(unit.Team==Company.Guard && (group==Group.All || unit.Under==group) && unit.Brain!=null) unit.Brain.Think=unit.Brain.Repath=0;
            Announce(group+"   /   Face that way");
            cues.Play("Horn",.3f);
        }

        // The middle of the soldiers who follow these orders.
        Vector3 Whereabouts(Directive order)
        {
            var sum=Vector3.zero;int n=0;
            foreach(var u in units)
                if(u!=Player && u.Present && u.Team==Company.Guard && (order==Orders(Group.All) || Orders(u.Under)==order)){sum+=u.Position;n++;}
            return n==0?Player.Position:sum/n;
        }

        // Somebody else commands the company. The captain is free to fight, and any order takes the command back.
        public bool Delegated {get;private set;}
        float adviceTimer, adviceTime;
        bool rallied;
        public Stance Advice {get;private set;}

        string Lieutenant
        {
            get
            {
                foreach(var u in units) if(u.Present && u.Champion>=0 && u.Team==Company.Guard) return u.Title;
                return null;
            }
        }

        public void HandOver()
        {
            if(Delegated){TakeBack();Announce("You have the command");return;}
            if(Count(Company.Guard)<2){Announce("Nobody is left to lead");return;}
            Delegated=true;
            foreach(var o in troopOrders) o.Led=false;
            adviceTimer=adviceTime=0;
            Advise(Stance.Press);
            var who=Lieutenant;
            Announce(who==null?"Your sergeants lead the company":who+" leads the company");
            cues.Play("Horn",.3f);
        }
        void TakeBack()=>Delegated=false;
        // On a large field a company that simply runs forward arrives in pieces. Until the captain gives
        // a first order, the sergeants keep it together.
        const int LedFrom=8;
        void StandReady()
        {
            if(!Field.Open || Plan.goal!=Goal.Rout || Plan.deploy || Plan.camp || Count(Company.Guard)<=LedFrom) return;
            Delegated=true;
            adviceTimer=adviceTime=0;
            Advise(Stance.Press);
            Announce("Your sergeants lead until you give an order");
        }

        void Advise(Stance next)
        {
            Advice=next;adviceTime=0;
            foreach(var o in troopOrders){o.CancelSpecial();o.Priority=Group.All;o.HoldFire=o.OnFoot=o.Watch=false;}
        }

        // The lieutenant shoots while it pays, walks up in line, then charges. Beaten soldiers close ranks once.
        // Around walls and banners a charge already sends everyone to the right place.
        void Counsel(float dt)
        {
            if(!Delegated) return;
            adviceTimer-=dt;adviceTime+=dt;
            if(adviceTimer>0) return;
            adviceTimer=.5f;
            if(!Middle(Company.Guard,out var us,out int friends) || !Middle(Company.Raider,out var them,out int foes)) return;
            var ahead=Vector3.ProjectOnPlane(them-us,Vector3.up);
            ahead=ahead.sqrMagnitude<1?Vector3.forward:ahead.normalized;
            float gap=Gap(Company.Guard),march=Mathf.Max(0,Field.Opening-16);
            int shooters=0;
            foreach(var a in units)
            {
                if(!a.Present || a.Team!=Company.Guard || a==Player) continue;
                if(a.Loaded) shooters++;
            }
            if(Plan.goal is Goal.Rout or Goal.Defend)
            {
                bool outshoot=shooters*3>=friends && !(Commanded && Stance==Stance.Hold);
                switch(Advice)
                {
                    case Stance.Press:
                        if(adviceTime<1 && gap>14) Advise(outshoot || Plan.camp?Stance.Hold:Stance.Line);
                        else if(!rallied && friends<foes*.6f && gap<9){rallied=true;Advise(Stance.Regroup);Announce("Close ranks");}
                        break;
                    case Stance.Line: if(gap<12 || adviceTime>20+march*.5f) Advise(Stance.Press); break;
                    case Stance.Hold: if(gap<8 || adviceTime>(Plan.camp?45:18)+march*.5f) Advise(Stance.Press); break;
                    case Stance.Regroup: if(adviceTime>7) Advise(Stance.Press); break;
                }
            }
            else if(Advice!=Stance.Press) Advise(Stance.Press);
            for(int g=0;g<troopOrders.Length;g++)
            {
                var o=troopOrders[g];
                o.Order=Advice==Stance.Press?Order.Charge:Order.Hold;
                o.Shape=Array(Company.Guard,Kind((Group)g),Advice);
                // In a camp everybody already has a place behind the stakes.
                if(Plan.camp && Advice==Stance.Hold) continue;
                o.Forward=ahead;
                if(Advice==Stance.Hold && adviceTime>.6f || Advice==Stance.Press) continue;
                o.Point=Field.Clamp(us+ahead*(Advice==Stance.Line?5:0)+(o==Orders(Group.Riders)?Vector3.Cross(Vector3.up,ahead)*10:Vector3.zero));
            }
            Regroup=false;
        }

        // Skills the captain uses in this battle. Riding in circles teaches only so much a day.
        readonly float[] exerted=new float[8];
        const float MostExertion=150;
        void Exert(int skill,float points)
        {
            if(!OnExpedition || points<=0) return;
            int before=(int)exerted[skill];
            exerted[skill]=Mathf.Min(MostExertion,exerted[skill]+points);
            if(World.Exercise(skill,(int)exerted[skill]-before)) Announce(Marches.Skills[skill]+" improved   /   "+World.Skill(skill));
        }
    }

    // A captain gets better at whatever the captain does. Talents still raise any skill at once.
    public sealed partial class Marches
    {
        public int[] effort=new int[8];
        // Practice alone goes this far. After that only talents help.
        public const int MostByUse=10;
        public static int Effort(int skill)=>120*(skill+1);

        public bool Exercise(int skill,int points)
        {
            if((uint)skill>7 || points<=0 || Skill(skill)>=MostByUse) return false;
            effort[skill]+=points;
            int need=Effort(Skill(skill));
            if(effort[skill]<need) return false;
            effort[skill]=Skill(skill)+1>=MostByUse?0:effort[skill]-need;
            Raise(skill);
            Tell($"{Skills[skill]} improved to {Skill(skill)}.");
            return true;
        }
        void Raise(int skill)
        {
            switch(skill){case 0:gear.power++;break;case 1:gear.skill++;break;case 2:gear.focus++;break;case 3:gear.riding++;break;default:craft[skill-4]++;break;}
        }
        bool EffortValid()
        {
            if(effort?.Length!=8) effort=new int[8];
            for(int i=0;i<8;i++) effort[i]=Skill(i)>=MostByUse?0:Mathf.Clamp(effort[i],0,Effort(Skill(i))-1);
            return true;
        }
    }
}
