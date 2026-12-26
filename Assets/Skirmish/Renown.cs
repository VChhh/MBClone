using System;
using UnityEngine;

namespace Briarwatch
{
    // First steps of a campaign, in the order the guide suggests them.
    [Flags] public enum Lesson { None=0, Grain=1, Hire=2, March=4, Win=8, Train=16, Talent=32, Work=64, Truce=128, Siege=256, All=511 }

    // What a name is worth: company size, ranks, sworn oaths, battles fought without the captain, and the guide.
    public sealed partial class Marches
    {
        public const int SwearAt=30, MarshalAt=60, BannerAt=100;
        public const int MostMen=80;
        // Soldiers follow a name. Leadership, land and rank add to it.
        public int Limit=>Mathf.Clamp(16+renown/5+craft[0]*3+Fiefs*2+(Ruler?4:0)+(Perked(Perk.Banneret)?4:0),16,MostMen);
        string Full=>Limit>=MostMen?"The company is full.":$"No more than {Limit} will follow you yet. Win renown or learn leadership.";

        // Neighbors who fear one ruler stop fighting each other.
        public bool league;
        void Fear()
        {
            bool feared=Lands>=14 || Holds==3;
            if(feared && !league) Tell("The other houses have made peace with each other. They are afraid of you.");
            if(!feared && league) Tell("The alliance against you has fallen apart.");
            league=feared;
            if(!league) return;
            for(int a=0;a<3;a++) for(int b=a+1;b<3;b++)
                if((House)a!=side && (House)b!=side) pacts[a+b-1]=Mathf.Max(pacts[a+b-1],day+2);
        }

        // Oaths are asked for twice, because they cost everything that belongs to the old one.
        House? vow;
        public bool Vowed(House h)=>vow==h;
        public void Vow(House h)
        {
            bool free=h==House.Free;
            if(vow==h || (free?side==House.Free && !unsworn || renown<BannerAt:!CanSwear(h)))
            {
                vow=null;
                if(free) Renounce(); else Swear(h);
                return;
            }
            vow=h;
            message=unsworn?(free?"You would raise a banner of your own, and every house would hear of it.":"You would bind yourself to House "+h+".")+" Choose again if you mean it.":(side==House.Free?"You would give up your own banner":"You would leave House "+side+" as an enemy")+", with every office you hold. Choose again if you mean it.";
        }

        // Fights the company can take on by itself: anything in the open.
        public bool CanSend(Operation op)=>op is Operation.Patrol or Operation.Ambush or Operation.Sortie or Operation.Raid ||
            op==Operation.Meet && !(Shielded && Fortified) || op is Operation.Claim or Operation.Guard && !Fortified;
        public static float Might(Roster r)
        {
            float sum=0;
            for(int i=0;i<4;i++) sum+=(i switch {0=>1,1=>1.05f,2=>1.6f,_=>1.35f})*(r[i]+r.veterans[i]*.45f+r.elites[i]*1.1f);
            return sum;
        }
        float Company()
        {
            float sum=Might(troops);
            for(int i=0;i<Friends;i++) if(Fit(i)) sum+=2.5f+heroes[i].level*.4f;
            return sum*(.8f+morale*.003f)*.9f;
        }
        // How the company's chances look against a number of enemies.
        public string Outlook(int foes)
        {
            float edge=(Company()+MilitiaCount*.75f)/Mathf.Max(1,Might(Army(House.Tide,Odds(foes))));
            return edge>=1.5f?"good odds":edge>=1.05f?"fair odds":"poor odds";
        }
        // The captain stays behind. It is quicker, costs more soldiers and earns less renown.
        public bool Send(Operation op)
        {
            var plan=new BattlePlan();
            if(challenge || stakeRows!=null || !CanSend(op)){message="You have to lead this one yourself.";return false;}
            if(!Plan(op,plan)) return false;
            plan.Validate();
            float ours=Company()+Might(plan.friends)-Might(troops)-plan.volunteers.Count*.25f+(plan.support==null?0:Might(plan.support))+helpers.Count*3,theirs=Might(plan.enemies)*(1+.6f*plan.waves)+(plan.relief==null?0:Might(plan.relief))+plan.lords.FindAll(l=>l.foe).Count*3;
            ours*=.85f+Chance(400+day)*.003f;
            bool won=ours>=theirs;
            float cost=won?Mathf.Clamp(1-Mathf.Sqrt(1-Mathf.Pow(theirs/ours,2)),.04f,.8f)*.8f:.45f+.3f*Mathf.Min(1,theirs/Mathf.Max(1,ours)-1);
            var lost=new Roster(0,0);
            float owed=0;
            for(int i=0;i<4;i++)
            {
                owed+=plan.friends[i]*cost;
                lost[i]=Mathf.Min(plan.friends[i],Mathf.RoundToInt(owed));
                owed-=lost[i];
            }
            Finish(op,won,0,0,lost,sent:true,caught:Chance(401)<50);
            return true;
        }

        // The guide.
        public Lesson learned;
        public bool unguided;
        void Learn(Lesson l)=>learned|=l;
        public string Guide { get {
            if(unguided) return null;
            for(int i=1;i<=(int)Lesson.Siege;i<<=1)
                if((learned&(Lesson)i)==0) return (Lesson)i switch {
                    Lesson.Grain=>"Buy food on the Market page. The company eats every day.",
                    Lesson.Hire=>"Hire a soldier on the Company page. Your renown limits how many will follow you.",
                    Lesson.March=>"Click a place or open ground on the map to march there. Roads are quickest.",
                    Lesson.Win=>"Win a battle. Hunt raiders near a settlement, or click a red band in sight.",
                    Lesson.Train=>"Battles earn training points. Raise a soldier to veteran on the Company page.",
                    Lesson.Talent=>"Each new level gives a talent. Spend it on the Captain page.",
                    Lesson.Work=>"Ask people for work on the People page. Lords offer it too.",
                    Lesson.Truce=>unsworn?"Lords pay for swords. Meet one and ask for a contract, or live from the work people offer.":"Two wars at once are hard. Buy a truce on the Council page.",
                    _=>"Lay siege to an enemy keep. Timber builds a ram, and time starves the garrison."
                };
            return null;
        } }
        public int GuideStep { get { int n=1; for(int i=1;i<=(int)Lesson.Siege && (learned&(Lesson)i)!=0;i<<=1) n++; return n; } }
        public const int GuideSteps=9;
    }
}
