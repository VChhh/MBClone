using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public bool FreeCompanion(int id)=>Has(id) && heroes[id].heldBy==0;

        public bool SeizeCompanion(int hero,int lord)
        {
            if((uint)hero>=Friends || !Has(hero) || Abroad(hero) || Array.IndexOf(governor,hero)>=0 || heroes[hero].rest<=0 ||
               (uint)lord>=lords.Length || lords[lord].gone || lords[lord].held>0)return false;
            var h=heroes[hero];h.heldBy=lord+1;h.releaseDay=day+8;
            Tell(Notables.Pal(hero)+"   /   Held by   /   "+lords[lord].name);
            return true;
        }

        void CheckCaptivity(int i)
        {
            var h=heroes[i];
            if(h.heldBy==0)return;
            int id=h.heldBy-1;
            if(!Has(i) || (uint)id>=lords.Length || lords[id].gone || lords[id].held>0 ||
               h.releaseDay<=day || h.releaseDay>day+8)ReturnCompanion(i);
        }

        void ReturnCompanion(int i)
        {
            heroes[i].heldBy=heroes[i].releaseDay=0;
            Tell(Notables.Pal(i)+"   /   Returned from captivity");
        }

        // One lord in the column, or prisoners of the same house. Never spend a distant dungeon.
        public int ExchangeSize(int id,int hero,int offer)
        {
            if(Barred || Marching || (uint)id>=lords.Length || offer < -1 || hero < -1)return 0;
            var l=lords[id];
            if(l.held>0 || l.gone || l.men<=0 || l.cell>0 || Ally(l.house))return 0;
            if(offer>=0)
            {
                if((uint)offer>=lords.Length || lords[offer].house!=l.house || lords[offer].cell!=1 ||
                   lords[offer].held<=0 || offer==id)return 0;
            }
            else if(captives<(hero<0?2:4) || chainsOf!=(int)l.house)return 0;
            if(hero>=0)return (uint)hero<Friends && Has(hero) && heroes[hero].heldBy==id+1 && heroes[hero].releaseDay>day?1:0;
            return Mathf.Max(0,Mathf.Min(offer>=0?5:1,l.bound,Limit-Size));
        }

        public bool ExchangePrisoners(int id,int hero,int offer)
        {
            int n=ExchangeSize(id,hero,offer);
            if(n==0)return false;
            if(offer<0)
            {
                int price=hero<0?2:4;
                Fall(Chained,price);captives-=price;
            }
            else Unchain(lords[offer],2);
            if(hero>=0)ReturnCompanion(hero);
            else
            {
                lords[id].bound-=n;
                Blend(side);troops.foot+=n;Blend(side);RollCall();
            }
            message="Prisoner exchange   /   "+(hero>=0?Notables.Pal(hero):n+" men");
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        void PrisonerOffers(int page)
        {
            var w=World;var r=Book("Prisoner exchange");
            var offers=new List<(string,Action)>();
            void Offer(int id,int hero,int price)
            {
                int count=w.ExchangeSize(id,hero,price);
                if(count<=0)return;
                string give=price<0?(hero<0?"2":"4")+" prisoners":w.lords[price].name;
                string get=hero<0?count+" men":Notables.Pal(hero);
                offers.Add((w.lords[id].name+"   /   "+give+"  →  "+get,()=>Change(()=>w.ExchangePrisoners(id,hero,price))));
            }
            var held=new List<string>();
            for(int i=0;i<Marches.Friends;i++)
                if(w.heroes[i].heldBy>0)held.Add(Notables.Pal(i)+"   /   "+w.lords[w.heroes[i].heldBy-1].name+"   /   "+(w.heroes[i].releaseDay-w.day)+" days");
            for(int id=0;id<w.lords.Length;id++)
            {
                for(int hero=-1;hero<Marches.Friends;hero++)
                {
                    if(hero>=0 && w.heroes[hero].heldBy!=id+1)continue;
                    Offer(id,hero,-1);
                    for(int p=0;p<w.lords.Length;p++)if(w.lords[p].cell==1)Offer(id,hero,p);
                }
            }
            Write(r,-171,"Send prisoners of their house or a lord in your column.",17,Quiet);
            if(offers.Count==0)Write(r,-262,"No exchange is available.",19);
            for(int i=0;i<5 && page*5+i<offers.Count;i++)
            {
                var (label,action)=offers[page*5+i];
                Slim(Button(r,label,Top,0,-223-i*60,870,action),50);
            }
            Wrap(r,-522,string.Join("     ",held),16,Accent,965,60);
            TurnLedger(r,page,offers.Count,PrisonerOffers);
        }
    }
}
