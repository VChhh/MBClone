using UnityEngine;

namespace Briarwatch
{
    // Companions at the head of a division. They train it, keep it steady, and lead it when the player tells them to.
    public sealed partial class Skirmish
    {
        readonly Fighter[] chiefs=new Fighter[5];
        readonly bool[] steadied=new bool[5];
        float leadTimer;
        public Fighter Chief(Group group)=>(uint)group<5 && chiefs[(int)group] && chiefs[(int)group].Present?chiefs[(int)group]:null;

        // The captain who trained this division, if there is one on the field.
        Officer Trainer(CompanySetup division,out int level)
        {
            level=1;
            if(!OnExpedition) return Plan.deploy?division.captain:Officer.None;
            int who=Plan.heroes.FindIndex(h=>h.id==division.leader-1);
            if(division.leader==0 || who<0) return Officer.None;
            level=Plan.heroes[who].hero.level;
            return division.captain;
        }
        static void Coach(Loadout gear,Officer officer,int level)
        {
            switch(officer)
            {
                case Officer.Striker: gear.power+=2+level/5;break;
                case Officer.Rider: gear.riding+=3;break;
                case Officer.Marksman: gear.skill+=3+level/4;break;
                case Officer.Adept: gear.focus+=2+level/4;break;
            }
        }

        // The place of a leading companion at the start: a few steps in front of the division.
        bool TakeCharge(Fighter u,int id)
        {
            if(!OnExpedition) return false;
            int k=System.Array.FindIndex(Plan.formation,f=>f.leader==id+1);
            if(k<0 || Plan.friends[k]==0) return false;
            var group=(Group)(k+1);
            u.Heads=group;chiefs[k+1]=u;
            if(Plan.Walled) return true;
            Vector3 sum=Vector3.zero;int n=0;
            foreach(var o in units) if(o.Team==Company.Guard && o.Division==group && o!=u && o!=Player){sum+=o.Position;n++;}
            if(n>0) u.Teleport(ClearSpawn(Field.Clamp(sum/n+Vector3.forward*2.6f)),0);
            return true;
        }

        // Soldiers do not run as long as their own captain stands with them.
        float Trust(Fighter u)=>u.Team==Company.Guard && Chief(u.Under) is {} chief && chief!=u?.75f:1;
        void ChiefDown(Fighter chief)
        {
            foreach(var u in units) if(u.Present && u.Team==chief.Team && u.Under==chief.Heads) u.Courage-=10;
            Orders(chief.Heads).Led=false;
        }

        // Once in a battle a captain stops a division that is about to break.
        void Steady()
        {
            for(int g=1;g<5;g++)
            {
                var chief=Chief((Group)g);
                if(!chief || steadied[g] || chief.Stagger>0) continue;
                float courage=0;int n=0;
                foreach(var u in units) if(u!=chief && u.Present && u.Team==Company.Guard && u.Under==(Group)g){courage+=u.Courage;n++;}
                if(n<3 || courage/n>34) continue;
                steadied[g]=true;
                foreach(var u in units) if(u.Present && u.Team==Company.Guard && u.Under==(Group)g) u.Courage=Mathf.Min(100,u.Courage+28);
                chief.Cheer=1.6f;
                Announce((Group)g+"   /   "+chief.Title+" rallies them");
                cues.Play("Horn",chief.Position,.4f);
            }
        }

        // Hand one division to its captain. Any order takes it back.
        public void HandOver(Group group)
        {
            if(group==Group.All){HandOver();return;}
            var o=Orders(group);
            if(o.Led)
            {
                o.Led=false;o.Order=Order.Hold;o.Point=Field.Clamp(Whereabouts(o));
                Announce(group+"   /   You have the command");
                return;
            }
            if(Strength(group)==0){Announce("Nobody is left to lead");return;}
            TakeBack();
            o.CancelSpecial();o.Led=true;o.Advice=Stance.Line;o.AdviceTime=0;
            o.Priority=Group.All;o.HoldFire=o.OnFoot=o.Watch=false;
            leadTimer=0;
            Announce(group+"   /   "+(Chief(group) is {} chief?chief.Title+" leads":"The sergeants lead"));
            cues.Play("Horn",.3f);
        }

        Group Kind(Group group)
        {
            if(group<Group.Vanguard) return group;
            foreach(var u in units) if(u!=Player && u.Present && u.Team==Company.Guard && u.Under==group) return u.Division;
            return Group.Foot;
        }

        // Foot marches up in line and charges. Archers and mages stay behind the foot and out of reach.
        // Riders wait at the side until the lines have met, and then go for whoever shoots.
        void Captaincy(float dt)
        {
            leadTimer-=dt;
            foreach(var o in troopOrders) if(o.Led) o.AdviceTime+=dt;
            if(leadTimer>0) return;
            leadTimer=.5f;
            Steady();
            bool open=Field.Open && Plan.goal is Goal.Rout or Goal.Defend && !Plan.camp;
            for(int g=1;g<troopOrders.Length;g++)
            {
                var o=troopOrders[g];
                var group=(Group)g;
                if(!o.Led) continue;
                if(Strength(group)==0){o.Led=false;continue;}
                if(!open){o.Order=Order.Charge;continue;}
                if(!Middle(Company.Raider,out var them,out _)) continue;
                var us=Whereabouts(o);
                var ahead=Vector3.ProjectOnPlane(them-us,Vector3.up);
                ahead=ahead.sqrMagnitude<1?o.Forward:ahead.normalized;
                float near=float.PositiveInfinity;
                int shooters=0,mages=0;
                foreach(var e in units)
                {
                    if(!e.Present || e.Team!=Company.Raider) continue;
                    near=Mathf.Min(near,Vector3.ProjectOnPlane(e.Position-us,Vector3.up).magnitude);
                    if(e.Division==Group.Bows) shooters++;
                    if(e.Division==Group.Mystics) mages++;
                }
                var kind=Kind(group);
                var before=o.Advice;
                Vector3 stand=us;
                switch(kind)
                {
                    case Group.Foot:
                        o.Advice=o.Advice==Stance.Press && near<22 || near<13?Stance.Press:Stance.Line;
                        stand=us+ahead*5;
                        break;
                    case Group.Riders:
                        bool ready=Gap(Company.Guard)<4 || o.AdviceTime>20+Mathf.Max(0,Field.Opening-16)*.5f || near<9;
                        o.Advice=o.Advice==Stance.Press || ready?Stance.Press:Stance.Flank;
                        Middle(Company.Guard,out var middle,out _);
                        stand=middle+Vector3.Cross(Vector3.up,ahead)*15;
                        break;
                    default:
                        o.Advice=Stance.Hold;
                        int foot=Strength(Group.Foot);
                        if(foot>2 && kind!=Group.Foot) stand=Whereabouts(Orders(Group.Foot))-ahead*(near<8?9:5);
                        else stand=near<8?us-ahead*7:near>26?us+ahead*5:us;
                        break;
                }
                if(before!=o.Advice) o.AdviceTime=0;
                o.Order=o.Advice==Stance.Press?Order.Charge:Order.Hold;
                o.Priority=o.Advice==Stance.Press && kind==Group.Riders?shooters>1?Group.Bows:mages>1?Group.Mystics:Group.All:Group.All;
                o.Shape=Array(Company.Guard,kind,o.Advice);
                o.Forward=ahead;
                o.Point=Field.Clamp(stand);
            }
        }
    }
}
