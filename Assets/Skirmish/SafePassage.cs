using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Passage { MarchOut, Evacuate }

    public sealed partial class Marches
    {
        public bool CanParley=>Besieging && !Barred && !afield && !Safe && Fortified && !OnCampaign;
        public int EvacuationCost=>60+Site.troops*6;
        public int RetreatSite=>Nearest(here,i=>i!=here && places[i].owner==Site.owner && SiegeOf(i)==null);
        int WallStrength
        {
            get
            {
                int force=Site.troops;
                foreach(int i in LordsAt(here))if(lords[i].house==Site.owner && i!=spouse)force+=lords[i].men/2;
                return force;
            }
        }

        public bool Accepts(Passage offer)
        {
            if(!CanParley || ReadyCount<=0)return false;
            return offer switch {
                Passage.MarchOut=>RetreatSite>=0 && campDays>=1 && ReadyCount>=WallStrength*2,
                Passage.Evacuate=>crowns>=EvacuationCost && ReadyCount>=WallStrength,
                _=>false};
        }

        public bool Negotiate(Passage offer)
        {
            if(!Accepts(offer))return false;
            var old=Site.owner;
            int dest=RetreatSite;
            bool paid=offer==Passage.Evacuate;
            int cost=paid?EvacuationCost:0;
            // The armed column can reinforce another garrison. Under paid terms the men disband.
            int moved=paid?0:Mathf.Clamp(Quarters(dest)-places[dest].troops,0,Site.troops);
            if(moved>0)places[dest].troops+=moved;
            crowns-=cost;
            if(dest>=0)foreach(int i in LordsAt(here))
            {
                var lord=lords[i];
                if(lord.house!=old || FightOf(i)!=null)continue;
                lord.at=dest;lord.At=Map[dest];
            }
            Conquer();
            Honor(paid?2:1);
            renown+=paid?1:3;
            string report=Site.name+"   /   "+(paid?"Evacuation   /   -"+cost+" crowns":
                "Safe passage   /   "+moved+" men   /   "+places[dest].name);
            Tell(report);Advance();if(!Barred)message=report;
            Triumph();
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        void SiegeTermsPage()
        {
            var w=World;
            var r=Book("Siege terms");
            if(!w.CanParley){Write(r,-310,"Lay siege to an enemy keep or town.",19);return;}
            Write(r,-175,w.Site.name+"   /   "+w.ReadyCount+" men   /   "+w.crowns+" crowns",20,Accent);
            void Term(int row,string name,string help,bool available,System.Action act)
            {
                int y=-240-row*131;
                Button(r,name,Top,0,y,620,()=>{if(available)Change(act);},available);
                Wrap(r,y-58,help,17,Quiet,930,63);
            }
            Term(0,"Demand surrender","Wait two days and overwhelm a weakened garrison.",w.WouldYield,w.Demand);
            Term(1,"Safe passage","Wait a day and outnumber them two to one. Soldiers may reinforce another garrison.",
                w.Accepts(Passage.MarchOut),()=>w.Negotiate(Passage.MarchOut));
            Term(2,"Evacuation   /   "+w.EvacuationCost+" crowns","Match the defenders and fund their departure. The garrison disbands.",
                w.Accepts(Passage.Evacuate),()=>w.Negotiate(Passage.Evacuate));
        }
    }
}
