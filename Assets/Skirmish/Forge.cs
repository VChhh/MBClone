using System;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public int forged, lastForged;
        public int[] supplied=new int[Sites];
        public int OrderPeriod=>(day-1)/4+1;
        public Weapon Commission=>(Weapon)((here+OrderPeriod-1)%4);
        public bool Filled=>supplied[here]==OrderPeriod;
        public Grade Workmanship=>forged>=4?Grade.Fine:Grade.Plain;
        // Special parts take one more load each.
        public static int IronNeeded(Weapon kind,int blade)=>IronNeeded(kind)+(blade>0?1:0);
        public static int WoodNeeded(Weapon kind,int grip)=>WoodNeeded(kind)+(grip>0?1:0);
        public static int IronNeeded(Weapon kind)=>kind is Weapon.Sword or Weapon.Maul?2:1;
        public static int WoodNeeded(Weapon kind)=>kind is Weapon.Pike or Weapon.Axe?2:1;
        public int Fee=>IronNeeded(Commission)*23+WoodNeeded(Commission)*17+(Workmanship==Grade.Fine?55:35);
        public void Forge(Weapon kind,bool deliver,int blade=0,int grip=0)
        {
            if((uint)kind>3 || (uint)blade>2 || (uint)grip>2 || !AtGuild()) return;
            if(deliver) blade=grip=0;
            if(deliver && (Filled || kind!=Commission)){message="There is no open order for that weapon.";return;}
            if(lastForged==day){message="The forge is cooling until tomorrow.";return;}
            if(!deliver && pack.Count>=PackSize){message="Make room in your pack first.";return;}
            int iron=IronNeeded(kind,blade),wood=WoodNeeded(kind,grip);
            if(cargo[(int)TradeGood.Iron]<iron || cargo[(int)TradeGood.Timber]<wood)
            {
                message=$"Bring {iron} iron and {wood} timber to the forge.";
                return;
            }
            cargo[(int)TradeGood.Iron]-=iron;
            cargo[(int)TradeGood.Timber]-=wood;
            var made=new Item(0,(int)kind,Workmanship,blade,grip);
            if(deliver)
            {
                int fee=Fee;
                supplied[here]=OrderPeriod;
                crowns+=fee;Gain(20);Favor(here,4);
                message=$"Order delivered   /   +{fee} crowns   /   +20 XP   /   +4 standing";
            }
            else
            {
                pack.Add(made);
                message="Forged "+made.Name+".";
            }
            forged++;lastForged=day;
        }

        public void Smelt(int index)
        {
            if(!AtGuild() || (uint)index>=pack.Count) return;
            if(pack[index].slot!=0){message="Only melee weapons can be smelted.";return;}
            if(Load>=Wagons){message="Your wagons are full.";return;}
            pack.RemoveAt(index);
            cargo[(int)TradeGood.Iron]++;
            message="Recovered one load of iron.";
        }

        bool ForgeValid()=>supplied?.Length==Sites && Array.TrueForAll(supplied,x=>x>=0 && x<=OrderPeriod)
            && lastForged>=0 && lastForged<=day && forged>=0 && forged<=lastForged;
    }
}
