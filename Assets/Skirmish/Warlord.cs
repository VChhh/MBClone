using UnityEngine;

namespace Briarwatch
{
    public enum Stance { Press, Line, Hold, Flank, Regroup, Withdraw }

    // The enemy commander. It uses the same orders and formations as the player, in the open, around a
    // banner and on both sides of a wall. Small bands, recruits and armies that lost their lord have none.
    public sealed partial class Skirmish
    {
        public Stance Stance {get;private set;}
        readonly Directive[] foeOrders={new(),new(),new(),new(),new()};
        readonly int[] foeGroups=new int[5];
        float stanceTime, warTimer;
        int foeStart;
        readonly Rank[] shapes=new Rank[5];
        bool regrouped;
        Vector3 stand;
        public bool Commanded=>!Raiding && Plan.goal!=Goal.Duel && Plan.difficulty!=Temper.Recruit && foeStart>=8 && !beheaded && !InLastStand && !Surprised;

        void RaiseWarlord(int[] slots)
        {
            for(int i=0;i<5;i++) foeGroups[i]=slots[i];
            foeStart=Count(Company.Raider);
            regrouped=false;warTimer=0;
            Stance=Stance.Press;
            if(!Commanded) return;
            OpenOrders();
        }

        public Nature? EnemyNature=>Commanded && OnExpedition && operation==Operation.Meet && World.foe>=0 &&
            Plan.goal==Goal.Rout && Field.Open && !Plan.waylay && !Plan.camp?Marches.NatureOf(World.foe):null;
        bool trap;
        Vector3 trapLine;

        void OpenOrders()
        {
            int riders=foeGroups[(int)Group.Riders],shooters=foeGroups[(int)Group.Bows]+foeGroups[(int)Group.Mystics];
            Middle(Company.Raider,out stand,out int n);
            formed=false;
            // The garrison of a keep has its posts already. A storm must not wait: archers lose a duel with a wall.
            if(Plan.Walled) return;
            if(Plan.goal==Goal.Control){stand=Field.Objective;Take(Stance.Hold);return;}
            trap=EnemyNature==Nature.Greedy;
            Take(EnemyNature switch {
                Nature.Bold=>Stance.Press,Nature.Kind=>Stance.Hold,Nature.Proud=>Stance.Flank,
                Nature.Greedy=>Stance.Hold,_=>riders*4>=n?Stance.Flank:shooters*5>=n*2?Stance.Hold:Stance.Line});
            // Draw the enemy towards a stationary center, then spring the wing from a grove.
            if(trap)
            {
                trapLine=Field.Clamp(stand+Vector3.right*15+Vector3.back*6);
                float best=18;
                foreach(var grove in Field.Groves)
                {
                    var cover=Field.Point(grove.x,grove.y);
                    float distance=Vector3.Distance(cover,trapLine);
                    if(distance>=best || cover.z<Field.Center.z)continue;
                    best=distance;trapLine=cover;
                }
                return;
            }
            // Whoever waits for the enemy waits on a hill if there is one.
            if(Stance==Stance.Hold && Field.HighGround(stand,Vector3.back,26,out var top)) stand=top;
        }

        bool Middle(Company team,out Vector3 at,out int n)
        {
            at=Vector3.zero;n=0;
            foreach(var u in units) if(u.Present && u.Team==team){at+=u.Position;n++;}
            if(n>0) at/=n;
            return n>0;
        }

        void Take(Stance next)
        {
            Stance=next;stanceTime=0;
            if(next==Stance.Press && Elapsed>1) Shout(Company.Raider);
            if(next==Stance.Withdraw) Announce(Plan.goal==Goal.Hold?"The enemy lifts the assault":"The enemy withdraws");
            if(next!=Stance.Regroup) return;
            Announce("The enemy falls back to regroup");
            foreach(var u in units) if(u.Present && u.Team==Company.Raider) u.Courage=Mathf.Min(100,u.Courage+30);
        }

        void UpdateWarlord(float dt)
        {
            if(!Commanded) return;
            if(Plan.waylay && Elapsed-dt<10)OpenOrders();
            stanceTime+=dt;warTimer-=dt;
            if(warTimer>0) return;
            warTimer=.5f;
            if(!Middle(Company.Raider,out var us,out int foes) || !Middle(Company.Guard,out var them,out int friends)) return;
            var ahead=Vector3.ProjectOnPlane(them-us,Vector3.up);
            ahead=ahead.sqrMagnitude<1?Vector3.back:ahead.normalized;
            float gap=Gap(Company.Raider);
            // Marching up takes longer on a larger field.
            float march=Mathf.Max(0,Field.Opening-16);
            bool open=Plan.goal is Goal.Rout or Goal.Defend;
            if(trap && Stance==Stance.Hold && (gap<15 || stanceTime>=14+march*.25f || foes<foeStart*.85f))
            {
                trap=false;
                Take(Stance.Press);Announce("The enemy springs an ambush");
            }
            if(!open) Siegecraft(us,foes,friends,gap);
            else switch(Stance)
            {
                case Stance.Press:
                    if(!regrouped && Plan.goal==Goal.Rout && reserves==0 && foes<=foeStart*.45f && friends>foes*1.4f)
                    {
                        regrouped=true;stand=Field.Clamp(us-ahead*9);
                        Take(Stance.Regroup);
                    }
                    else if(regrouped && foes<=foeStart*.3f && friends>foes*2.5f) Take(Stance.Withdraw);
                    break;
                case Stance.Line:
                    stand=us+ahead*5;
                    if(gap<13 || stanceTime>(Plan.goal==Goal.Defend?9:25)+march*.5f) Take(Stance.Press);
                    break;
                case Stance.Hold: if(gap<11 || stanceTime>(Plan.goal==Goal.Defend?12:38)+march*.6f || foes<foeStart*.8f) Take(Stance.Press); break;
                case Stance.Flank:
                    // The foot walks up meanwhile, so that both arrive together.
                    if(march>10) stand=us+ahead*5;
                    if(gap<9 || stanceTime>9+march*.3f) Take(Stance.Press);
                    break;
                case Stance.Regroup: if(stanceTime>6) Take(friends>foes*2.5f?Stance.Withdraw:Stance.Press); break;
            }
            var right=Vector3.Cross(Vector3.up,ahead);
            for(int g=1;g<5;g++) shapes[g]=Array(Company.Raider,(Group)g,Stance);
            for(int g=1;g<5;g++)
            {
                var d=foeOrders[g];
                d.Order=Stance==Stance.Press?Order.Charge:Stance==Stance.Withdraw?Order.Retreat:Order.Hold;
                d.Shape=shapes[g];
                d.Forward=ahead;
                // A commander without cavalry sends the foot on the wide approach.
                bool wing=g==(int)(foeGroups[(int)Group.Riders]>0?Group.Riders:Group.Foot);
                if(trap && Stance==Stance.Hold && wing){d.Point=trapLine;continue;}
                if(wing && Stance==Stance.Flank && EnemyNature==Nature.Proud)
                {d.Point=Field.Clamp(them+right*(19+march*.15f));continue;}
                d.Point=Field.Clamp((Group)g switch {
                    Group.Riders=>Stance==Stance.Flank?them+right*(17+march*.12f):stand+right*(11+Mathf.Max(0,foes-40)*.25f),
                    Group.Bows=>stand-ahead*1.5f,Group.Mystics=>stand-ahead*3,_=>stand});
            }
        }

        // Garrisons, storming parties and soldiers around a banner.
        bool formed;
        void Siegecraft(Vector3 us,int foes,int friends,float gap)
        {
            bool few=foes<=foeStart*.45f && friends>foes*1.4f;
            switch(Plan.goal)
            {
                case Goal.Siege:
                    // Once the gate is down the garrison closes ranks before the banner, and later makes a last stand there.
                    if(Field.Closed) return;
                    stand=Field.Objective+Vector3.back*1.5f;
                    if(!formed){formed=true;Take(Stance.Line);}
                    else if(Stance==Stance.Line && (gap<4 || stanceTime>16)) Take(Stance.Press);
                    else if(Stance==Stance.Press && !regrouped && few){regrouped=true;Take(Stance.Regroup);}
                    else if(Stance==Stance.Regroup && stanceTime>7) Take(Stance.Press);
                    break;
                case Goal.Hold:
                    if(Stance==Stance.Press && Field.Closed && foes<=foeStart*.3f && friends>foes*1.8f) Take(Stance.Withdraw);
                    break;
                default:
                    // The ring only has to be held, so they wait there for the company to come.
                    stand=Field.Objective;
                    if(Stance==Stance.Hold && (gap<7 || foes<foeStart*.75f)) Take(Stance.Press);
                    else if(Stance==Stance.Press && !regrouped && few){regrouped=true;Take(Stance.Regroup);}
                    else if(Stance==Stance.Regroup && stanceTime>6) Take(Stance.Press);
                    break;
            }
        }

        string StanceName=>Stance is Stance.Line or Stance.Hold && shapes[1]==Rank.Shieldwall?"Shieldwall":Stance==Stance.Hold && shapes[1]==Rank.Square?"Square against horses":Stance switch {
            Stance.Line=>"Advance in line",Stance.Hold=>"Hold and shoot",Stance.Flank=>"Ride around the flank",
            Stance.Regroup=>"Regroup",Stance.Withdraw=>"Withdraw",_=>attackFlanks?"Pin and flank":"Attack"};

        // How far soldiers can make out a target.
        public float Sight=>Plan.weather==Weather.Fog?13:Plan.hour==Hour.Night?16:Field.Open?60:30;

        // How close one side has come to the other. Large armies ask each soldier for the enemy he has picked.
        float Gap(Company team)
        {
            var other=team==Company.Guard?Company.Raider:Company.Guard;
            float gap=float.PositiveInfinity;
            bool many=units.Count>90;
            foreach(var a in units)
            {
                if(!a.Present || a.Team!=team || a==Player) continue;
                if(many){if(a.Target && a.Target.Present) gap=Mathf.Min(gap,(a.Position-a.Target.Position).sqrMagnitude);continue;}
                foreach(var b in units) if(b.Present && b.Team==other) gap=Mathf.Min(gap,(a.Position-b.Position).sqrMagnitude);
            }
            return Mathf.Sqrt(gap);
        }
    }
}
