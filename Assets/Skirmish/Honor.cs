using System;
using UnityEngine;

namespace Briarwatch
{
    // What people think of the captain: honor, which deeds win and lose, and the right to rule, which a new crown needs.
    public sealed partial class Marches
    {
        public int honor, right;
        void Honor(int change)=>honor=Mathf.Clamp(honor+change,-100,100);
        void Recognize(int change,string why=null)
        {
            int before=right;
            right=Mathf.Clamp(right+change,0,100);
            if(why!=null && right!=before) Tell($"{why}   {(right>before?"+":"-")}{Mathf.Abs(right-before)} right to rule");
        }
        public static string HonorOf(int honor)=>honor>=40?"Admired":honor>=15?"Respected":honor>-15?"Unproven":honor>-40?"Distrusted":"Feared";
        public static string RightOf(int right)=>right>=70?"A true ruler":right>=40?"Accepted":right>=20?"Tolerated":"An upstart";
        // Only somebody who rules under their own banner is measured by it.
        public bool Crowned=>side==House.Free && !unsworn && cause==0;

        // Kind and proud lords look at what somebody has done, the others at what they have.
        int Esteem(int lord)=>NatureOf(lord) is Nature.Kind or Nature.Proud?honor/8:0;
        // Every sixth day honor pulls those lords a little, up or down.
        void Reputation()
        {
            if(day%6!=1) return;
            for(int i=0;i<lords.Length;i++)
            {
                if(NatureOf(i) is not (Nature.Kind or Nature.Proud) || i==spouse) continue;
                if(honor>=15 && lords[i].favor<15) lords[i].favor++;
                if(honor<=-15 && lords[i].favor>-15) lords[i].favor--;
            }
            // Lords follow a weak claim for a while, and then they count.
            if(!Crowned) return;
            for(int i=0;i<lords.Length;i++) if(lords[i].house==side && i!=spouse && lords[i].hero==0) lords[i].favor+=right<20?-1:right>=70 && lords[i].favor<20?1:0;
        }

        // A companion spreads the word for a week. Each does it once.
        public const int Herald=6, HeraldAt=20;
        public bool CanHerald(int companion)=>Fit(companion) && heroes[companion].herald==0;
        public void SendHerald(int companion)
        {
            var h=heroes[companion];
            if(h.herald<0){message="I have told everybody I know. Twice.";return;}
            if(!CanHerald(companion)){message="Finish what you gave me to do first.";return;}
            if(renown<HeraldAt){message=$"There is not much to tell yet.   Needs {HeraldAt} renown";return;}
            h.herald=day+Herald;
            message=$"I will ask in every hall why it should not be you. Expect me on day {h.herald}.";
        }
        void Heralds()
        {
            for(int i=0;i<Friends;i++)
            {
                var h=heroes[i];
                if(h.herald<=0 || day<h.herald) continue;
                h.herald=-1;
                if(!Has(i)) continue;
                Recognize(5+(h.mood>=80?2:0)+h.level/5,Notables.Pal(i)+" is back and has spoken for you.");
            }
        }

        bool Honored()
        {
            honor=Mathf.Clamp(honor,-100,100);right=Mathf.Clamp(right,0,100);
            foreach(var h in heroes) if(h!=null && h.herald>day+Herald) h.herald=day+Herald;
            return true;
        }
    }
}
