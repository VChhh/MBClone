using System;
using UnityEngine;

namespace Briarwatch
{
    // How the people of a settlement feel about whoever rules them, what a conqueror does to them, and revolts.
    public sealed partial class Marches
    {
        // 0 is open hatred, 100 devotion.
        public const int Restless=30, Rising=25;
        static int[] Settled(){var a=new int[Sites];Array.Fill(a,70);return a;}
        public int[] loyal=Settled();
        // The next day on which grain or the hangman can calm a place.
        public int[] calmed=new int[Sites];
        // The settlement taken last, and the day it fell.
        public int taken=-1, takenDay;

        // People follow a claimant to their own house as if the ruler had never changed.
        public bool Foreign(int site)=>places[site].owner!=Origin(site) && !(places[site].owner==House.Free && Claims(Origin(site)));
        // Where the mood of a place is heading.
        public int Devotion(int site)
        {
            // People get used to a new ruler sooner when there is no old one to wait for.
            int n=!Foreign(site)?75:Gone(Origin(site))?60:45;
            if(Rules(site))
            {
                n+=(governor[site]>=0?10:0)-(tax-1)*8+Lawful(site)+(Built(site,Works.Granary)?5:0)+Mathf.Clamp(standing[site]/2,-12,15)+Mathf.Clamp(honor/10,-6,6);
                // A new crown has to be believed.
                if(Crowned) n+=Mathf.Clamp((right-40)/4,-10,15);
            }
            // Where others rule there are good years and bad ones.
            else if(Foreign(site)) n-=(site*7+day/30*11+fate%30)%30;
            return Mathf.Clamp(Burned(site)?n-15:n,5,100);
        }
        public static string MoodOf(int loyalty)=>loyalty<Rising?"Close to revolt":loyalty<45?"Restless":loyalty<65?"Quiet":"Loyal";

        void Unrest()
        {
            for(int i=0;i<Sites;i++)
            {
                int before=loyal[i];
                loyal[i]+=Math.Sign(Devotion(i)-loyal[i]);
                bool own=places[i].owner==side;
                if(own && before>=Restless && loyal[i]<Restless) Tell("The people of "+places[i].name+" are restless.");
                if(loyal[i]>=Rising || !Foreign(i) || Burned(i) || i==camp || SiegeOf(i)!=null) continue;
                // Nobody rises while the company is in town, or against walls full of soldiers.
                if(own && i==here && !afield || Defenders(i)>=14+(Rising-loyal[i])/2) continue;
                // The three old keeps are never handed to the player's side by somebody else.
                var to=Refuge(i);
                if(Great(i) && to==side || to==places[i].owner) continue;
                if(Fortune(950+i,100)>=10+Rising-loyal[i]) continue;
                var ruler=places[i].owner;
                Change(i,to,8);
                Tell($"{places[i].name} rose against House {ruler} and {(to==Origin(i)?"returned to":"joined")} House {to}.");
            }
        }

        // The first day after a conquest belongs to the captain. Doing nothing changes nothing.
        public bool Deciding=>taken>=0 && taken==here && !afield && places[taken].owner==side && day<=takenDay+1;
        public int Loot=>(60+Site.prosperity*45)*(Site.type==SiteType.Town?3:2)/2;
        void Seized(){taken=here;takenDay=day;}
        public void Spare()
        {
            if(!Deciding) return;
            taken=-1;
            loyal[here]=Mathf.Min(100,loyal[here]+20);Favor(here,8);
            Opinion(Nature.Kind,2);Feel(Act.Mercy,6);Honor(2);
            message="Nobody was harmed, and the market opened the next morning.   +20 loyalty, +8 standing";
        }
        public void Plunder()
        {
            if(!Deciding) return;
            int take=Loot;
            taken=-1;crowns+=take;morale=Mathf.Min(100,morale+10);
            Site.prosperity=Mathf.Max(1,Site.prosperity-1);Site.stock=0;
            loyal[here]=Mathf.Max(0,loyal[here]-15);Favor(here,-15);
            Regard(Origin(here),-6);Opinion(Nature.Kind,-3);Opinion(Nature.Greedy,1);Feel(Act.Raid,8);Honor(-3);
            message=$"The company took what it could carry.   +{take} crowns, +10 morale, -15 loyalty";
            Tell("You plundered "+Site.name+".");
        }
        public void Ruin()
        {
            if(!Deciding) return;
            int take=Loot*3/2;
            taken=-1;crowns+=take;renown=Mathf.Max(0,renown-3);
            Site.prosperity=1;works[here]=0;rising[here]=0;Site.troops=Mathf.Min(Site.troops,3);
            Burn(here,20);
            loyal[here]=5;Favor(here,-40);
            Regard(Origin(here),-15);Opinion(Nature.Kind,-8);Feel(Act.Raid,16);Honor(-8);Recognize(-5);
            message=$"{Site.name} burned for two days.   +{take} crowns. Nobody will live off this land for twenty days.";
            Tell("You burned "+Site.name+" to the ground.");
        }

        // Two ways to calm a place: bread, or fear.
        public const int Bread=4;
        bool Soothing()
        {
            if(afield || !Rules(here)){message="Go there first.";return false;}
            if(day<calmed[here]){message=$"Give them time. You can act again on day {calmed[here]}.";return false;}
            if(loyal[here]>=80){message="They are content already.";return false;}
            return true;
        }
        public void Feed()
        {
            if(!Soothing()) return;
            if(cargo[0]<Bread){message=$"That needs {Bread} grain. You hold {cargo[0]}.";return;}
            cargo[0]-=Bread;calmed[here]=day+5;
            loyal[here]=Mathf.Min(100,loyal[here]+12);Favor(here,3);Feel(Act.Mercy,2);Honor(1);
            message="Bread was handed out on the square.   +12 loyalty, +3 standing";
        }
        public void Punish()
        {
            if(!Soothing()) return;
            if(Defenders(here)+Size<12){message="You need more soldiers for that.";return;}
            calmed[here]=day+8;
            loyal[here]=Mathf.Min(100,Mathf.Max(loyal[here],Restless)+8);Favor(here,-8);
            Opinion(Nature.Kind,-2);Opinion(Nature.Proud,1);Honor(-2);
            message="Three men hang by the gate. The town is quiet.   -8 standing";
        }

        bool Governable()
        {
            if(loyal?.Length!=Sites) loyal=Settled();
            if(calmed?.Length!=Sites) calmed=new int[Sites];
            for(int i=0;i<Sites;i++) loyal[i]=Mathf.Clamp(loyal[i],0,100);
            if(taken>=Sites) taken=-1;
            return true;
        }
    }
}
