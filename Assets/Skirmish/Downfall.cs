using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // A house that has lost all its land has a little time to win some back. After that it is only a name.
    public sealed partial class Marches
    {
        public const int Reprieve=15;
        // Days without land for each house, or minus the day on which it ended.
        public int[] landless={0,0,0};
        public bool Gone(House h)=>h!=House.Free && landless[(int)h]<0;
        public int FellOn(House h)=>Gone(h)?-landless[(int)h]:0;
        public static readonly House[] Great3={House.Tide,House.Thorn,House.Ash};

        void Downfall()
        {
            foreach(var h in Great3)
            {
                int i=(int)h;
                if(landless[i]<0) continue;
                if(LandsOf(h)>0)
                {
                    if(landless[i]>0) Tell($"House {h} holds land again.");
                    landless[i]=0;
                    continue;
                }
                if(++landless[i]==1) Tell($"House {h} has lost its last settlement. It has {Reprieve} days to win land back.");
                if(landless[i]>Reprieve) End(h);
            }
        }

        void End(House h)
        {
            int i=(int)h,won=0;
            for(int s=0;s<Sites;s++) if(Origin(s)==h && places[s].owner==side) won++;
            bool mine=side==h && !unsworn;
            if(Hired && Employer==h) Dismissed();
            landless[i]=-day;
            peaceUntil[i]=alliedUntil[i]=tradeUntil[i]=0;bounty[i]=0;tribute[i]=0;
            if(call==i || call>=0 && callOn==i) call=-1;
            if(offer==i) offer=-1;
            if(motion is Motion.War or Motion.Peace or Motion.Trade or Motion.Alliance && subject==i) Close();
            strifes.RemoveAll(s=>s.attacker==h || s.defender==h);
            if(foe>=0 && lords[foe].house==h) foe=-1;
            if(mine){unsworn=true;Turn(h,House.Free);}
            var homes=new List<House>();
            foreach(var o in Great3) if(!Gone(o)) homes.Add(o);
            for(int k=0;k<lords.Length;k++)
            {
                var l=lords[k];
                if(l.house!=h) continue;
                l.under=l.follow=l.called=0;
                bool friend=k==spouse || l.favor>=12;
                if(friend && !unsworn) l.house=side;
                // Too proud to bow to anybody else, or nobody is left to bow to.
                else if(homes.Count==0 || NatureOf(k)==Nature.Proud){Exile(l);continue;}
                else l.house=homes[Fortune(1800+k,homes.Count)];
                if(l.cell>0) continue;
                int home=Nearest(l.at,s=>places[s].owner==l.house);
                if(home<0) l.held=5; else {l.at=home;if(l.held==0 && l.men<7) l.men=7;}
            }
            Tell($"House {h} is no more. Its lords have gone their own ways.");
            message=mine?$"House {h} is no more. You ride for yourself now.":$"House {h} is no more.";
            if(won<4 || mine) return;
            renown+=15;message+="   Everybody knows whose work it was.   +15 renown";
        }
        // A lord who has left the country and does not come back.
        void Exile(Lord l){l.gone=true;l.men=0;l.cell=0;l.held=999;l.favor=0;}

        // Where the people of a place turn when they throw out their ruler.
        House Refuge(int site)
        {
            var h=Origin(site);
            if(!Gone(h)) return h;
            int near=Nearest(site,s=>places[s].owner!=places[site].owner && places[s].owner!=House.Free);
            return near<0?places[site].owner:places[near].owner;
        }
        // A living house for somebody who wants to leave another one: an enemy of the player if there is any.
        House? Elsewhere(House not)
        {
            foreach(var h in new[]{House.Thorn,House.Ash,House.Tide}) if(h!=not && !Gone(h) && AtWar(side,h)) return h;
            foreach(var h in new[]{House.Ash,House.Tide,House.Thorn}) if(h!=not && !Gone(h)) return h;
            return null;
        }

        bool Outlived()
        {
            if(landless?.Length!=3) landless=new int[3];
            foreach(var l in lords) if(l.gone) Exile(l);
            return true;
        }
    }
}
