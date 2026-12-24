using System;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public const int StorageLimit=12;
        public int[] stores=new int[Sites*Goods];
        public bool[] processGoods=new bool[Sites];

        public int Stored(int site)
        {
            int held=0;
            for(int item=0;item<Goods;item++) held+=stores[site*Goods+item];
            return held;
        }
        public static TradeGood Material(Shop type)=>type==Shop.Weavery?TradeGood.Salt:TradeGood.Timber;
        public static TradeGood Product(Shop type)=>type switch {
            Shop.Smithy=>TradeGood.Iron,Shop.Weavery=>TradeGood.Silk,_=>TradeGood.Wine
        };

        public void Transfer(int item,bool store)
        {
            if(!AtGuild() || shops[here]==0 || (uint)item>=Goods) return;
            int index=here*Goods+item;
            if(store)
            {
                if(cargo[item]<=0){message="None in inventory.";return;}
                if(Stored(here)>=StorageLimit){message="The warehouse is full.";return;}
                cargo[item]--;stores[index]++;
                message="Stored one load of "+Good(item)+".";
            }
            else
            {
                if(stores[index]<=0){message="None in storage.";return;}
                if(Load>=Wagons){message="Your wagons are full.";return;}
                cargo[item]++;stores[index]--;
                message="Collected one load of "+Good(item)+".";
            }
        }

        public void Production()
        {
            if(!AtGuild() || shops[here]==0) return;
            processGoods[here]=!processGoods[here];
            message=processGoods[here]?"The workshop will use supplies from storage.":"The workshop will pay you in crowns.";
        }

        // Never pay both the regular workshop income and the product on the same day.
        public bool Producing(int site)=>shops[site]!=0 && processGoods[site] && !Hostile(places[site].owner) &&
            stores[site*Goods+(int)Material((Shop)shops[site])]>0;

        void ProcessStock()
        {
            for(int site=0;site<Sites;site++)
            {
                if(!Producing(site))continue;
                var type=(Shop)shops[site];
                stores[site*Goods+(int)Material(type)]--;
                stores[site*Goods+(int)Product(type)]++;
            }
        }

        bool WarehousesValid()
        {
            if(stores?.Length!=Sites*Goods || processGoods?.Length!=Sites ||
               Array.Exists(stores,n=>n<0 || n>StorageLimit)) return false;
            for(int site=0;site<Sites;site++)
            {
                if(Stored(site)>StorageLimit)return false;
                if(shops[site]==0 && (Stored(site)!=0 || processGoods[site]))return false;
            }
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        void WarehousePage()
        {
            var w=World;
            int site=w.here;
            var shop=(Shop)w.shops[site];
            var r=MarketPanel("Warehouse","WAREHOUSE",WorldPage);
            Write(r,-139,$"{w.Site.name}   /   {shop}   /   Storage {w.Stored(site)} of {Marches.StorageLimit}   /   Wagons {w.Load} of {w.Wagons}",18);
            for(int i=0;i<Marches.Goods;i++)
            {
                int n=i;
                var card=Box(r,Top,-353+i%3*353,-210-i/3*95,337,88,"19353F");
                Label(card,Top,-108,-20,110,32,17,Accent).text=((TradeGood)i).ToString();
                Label(card,Top,50,-20,220,32,14,Cream).text=$"Carried {w.cargo[i]}    /    Stored {w.stores[site*Marches.Goods+i]}";
                void Move(bool store)=>AtCounter(()=>w.Transfer(n,store),WarehousePage);
                Slim(Button(card,"Store",Top,-81,-62,150,()=>Move(true)),38);
                Slim(Button(card,"Collect",Top,81,-62,150,()=>Move(false)),38);
            }
            Label(r,Top,-196,-493,650,44,19,Accent).text=$"Daily recipe    /    {Marches.Material(shop)}    >    {Marches.Product(shop)}";
            Slim(Button(r,w.processGoods[site]?"Switch to crowns":"Make goods",Top,349,-493,342,
                ()=>AtCounter(w.Production,WarehousePage),true),48);
            Write(r,-549,"One load in, one load out. On days without production you earn the usual income.",16,Quiet);
            Write(r,-611,battle.SaveProblem??w.message,17,Accent,72);
        }
    }
}
