using System;
using UnityEngine;

namespace Briarwatch
{
    // Food. Four kinds of goods feed the company, and a varied table keeps its spirits up.
    public sealed partial class Marches
    {
        public static bool Edible(int item)=>item is (int)TradeGood.Grain or >=(int)TradeGood.Fish and <=(int)TradeGood.Cheese;
        public int Food { get{int n=0;for(int i=0;i<cargo.Length;i++) if(Edible(i)) n+=cargo[i];return n;} }
        // Morale a day for each kind of food beyond the first.
        public int Variety { get{int n=-1;for(int i=0;i<cargo.Length;i++) if(Edible(i) && cargo[i]>0) n++;return Mathf.Max(0,n);} }
        public int Rations=>(Size+MilitiaCount+captives/2+herd/2+11)/12;

        // The cooks take from the largest store first.
        void Eat(int loads)
        {
            for(;loads>0;loads--)
            {
                int most=-1;
                for(int i=0;i<cargo.Length;i++) if(Edible(i) && cargo[i]>0 && (most<0 || cargo[i]>cargo[most])) most=i;
                if(most<0) return;
                cargo[most]--;
            }
        }

        // Campaigns from before there were nine goods kept six in a row for each settlement.
        const int OldGoods=6;
        static void Widen(ref int[] a)
        {
            if(a==null || a.Length!=9*OldGoods && a.Length!=15*OldGoods && a.Length!=Sites*OldGoods) return;
            int sites=a.Length/OldGoods;
            var wide=new int[sites*Goods];
            for(int s=0;s<sites;s++) for(int i=0;i<OldGoods;i++) wide[s*Goods+i]=a[s*OldGoods+i];
            a=wide;
        }
        // A town whose prices are known gets a first quote for the new goods.
        void QuoteNew()
        {
            if(marketDays?.Length!=Sites || quotes?.Length!=Sites*Goods) return;
            for(int s=0;s<Sites;s++)
                for(int i=OldGoods;i<Goods;i++)
                    if(marketDays[s]>0 && quotes[s*Goods+i]==0) quotes[s*Goods+i]=worth[i];
        }
    }
}
