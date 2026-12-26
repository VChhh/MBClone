using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // Villagers on the way to market, or a house's traders. They follow the roads.
    [Serializable]
    public sealed class Traveler
    {
        public int id, from, to, next, item, load;
        public bool trader;
        public House house;
        public float x, y;
        public Vector2 At { get=>new(x,y); set{x=value.x;y=value.y;} }
    }

    // Ordinary people on the roads, and villages that burn. Prices and prosperity follow both.
    public sealed partial class Marches
    {
        public const int RoadBase=300, MostTravelers=20, BurnDays=8;
        public List<Traveler> travelers=new();
        public int walked;
        // The day until which a village lies burned.
        public int[] burned=new int[Sites];
        [NonSerialized] int toFolk=-1;

        public bool Burned(int site)=>burned[site]>day;
        public Traveler Folk(int id)=>travelers.Find(t=>t.id==id);

        int MarketOf(int village)
        {
            var owner=places[village].owner;
            return Nearest(village,s=>Town(s) && !AtWar(owner,places[s].owner));
        }
        int LocalGood(int site)
        {
            for(int k=0;k<Goods;k++) if(Exports(site,places[site].type,k)) return k;
            return 0;
        }
        int Along(int at,int to)
        {
            var d=Distances(to);
            for(int s=0;s<Sites;s++) if(Linked(at,s) && d[s]<d[at]) return s;
            return at;
        }
        void SetOut(int from,int to,bool trader)
        {
            if(to<0 || to==from || travelers.Count>=MostTravelers) return;
            var t=new Traveler{id=walked=(walked+1)%100000,from=from,to=to,next=Along(from,to),trader=trader,house=places[from].owner,
                item=trader?Fortune(900+from,Goods):LocalGood(from),load=trader?4:2};
            t.At=Map[from];
            travelers.Add(t);
        }

        // Once a day some villages load a cart, and each house may send a trader to another town.
        void Set()
        {
            for(int i=0;i<Sites;i++)
            {
                if(travelers.Exists(t=>t.from==i)) continue;
                if(places[i].type==SiteType.Village && !Burned(i) && Fortune(1000+i,100)<30) SetOut(i,MarketOf(i),false);
                if(Town(i) && Fortune(1100+i,100)<20)
                {
                    int to=towns[(Array.IndexOf(towns,i)+1+Fortune(1200+i,towns.Length-1))%towns.Length];
                    if(!AtWar(places[i].owner,places[to].owner)) SetOut(i,to,true);
                }
            }
        }

        void Walk(float hours)
        {
            for(int i=travelers.Count-1;i>=0;i--)
            {
                var t=travelers[i];
                t.At=Vector2.MoveTowards(t.At,Map[t.next],(t.trader?13:11)*hours);
                var thieves=bands.Find(b=>(b.At-t.At).sqrMagnitude<Touch*Touch);
                if(thieves!=null && (t.At-Map[t.next]).sqrMagnitude>900 && (t.At-Map[t.from]).sqrMagnitude>900)
                {
                    thieves.calm=Mathf.Max(thieves.calm,day+1);
                    if(!t.trader && Fortune(1300+t.id%50,3)==0) places[t.from].prosperity=Mathf.Max(1,places[t.from].prosperity-1);
                    if(t.house==side || Sees(t.At)) Tell($"Raiders robbed {(t.trader?"traders":"villagers")} from {places[t.from].name}.");
                    travelers.RemoveAt(i);
                    continue;
                }
                if((t.At-Map[t.next]).sqrMagnitude>1) continue;
                if(t.next!=t.to){t.next=Along(t.next,t.to);continue;}
                // Their goods reach the stalls.
                places[t.to].stock=Mathf.Min(12,places[t.to].stock+t.load/2);
                glut[t.to*Goods+t.item]=Mathf.Min(16,glut[t.to*Goods+t.item]+t.load);
                if(t.trader || Fortune(1400+t.id%50,4)==0) places[t.from].prosperity=Mathf.Min(Mathf.Max(places[t.from].prosperity,Wealth(t.from)),places[t.from].prosperity+1);
                travelers.RemoveAt(i);
            }
        }

        // Fire takes a village's goods, its trade and its people's trust in whoever should have been there.
        void Burn(int site,int days=BurnDays)
        {
            burned[site]=day+days;
            places[site].stock=0;places[site].prosperity=Mathf.Max(1,places[site].prosperity-1);
            travelers.RemoveAll(t=>t.from==site && !t.trader && (t.At-Map[site]).sqrMagnitude<900);
        }
        // A lord too weak to take a village, or too greedy to want it, burns it instead.
        bool Ravage(int site,House attacker,int force)
        {
            if(places[site].type!=SiteType.Village || Burned(site) || force<8) return false;
            int lead=-1;
            foreach(int i in LordsAt(site)) if(lords[i].house==attacker && (lead<0 || lords[i].men>lords[lead].men)) lead=i;
            if(lead<0) return false;
            int will=NatureOf(lead) switch {Nature.Greedy=>45,Nature.Bold=>25,Nature.Proud=>15,_=>0};
            if(Fortune(1500+site,100)>=will) return false;
            Burn(site);lords[lead].men+=2;
            Tell($"{lords[lead].name} burned {places[site].name}.");
            return true;
        }

        public void Hail(int id)
        {
            var t=Folk(id);
            if(t==null || !Sees(t.At)){message="You have lost sight of them.";return;}
            if(Leave(t.At)){toFolk=id;message=t.trader?"Riding to meet the traders.":"Riding to meet the villagers.";}
        }
        string FolkName(Traveler t)=>t==null?"Nobody":t.trader?"Traders from "+places[t.from].name:"Villagers from "+places[t.from].name;
        string FolkTitle(Traveler t)=>t==null?"":$"House {t.house}   /   On the way to {places[t.to].name}   /   {t.load} {Good(t.item)}";
        Speech Chat(Traveler t)
        {
            var s=new Speech();
            if(t==null){s.Line="They have gone on.";return s;}
            bool foe=Hostile(t.house);
            s.Line=foe?"Please. We only want to reach the market.":t.trader?"Good roads, captain. Better ones with you on them.":"Bless you, captain. We were afraid you were somebody else.";
            int price=Mathf.Max(3,worth[t.item]*3/4);
            if(t.load>0 && !foe) s.Add($"Sell me a load of {Good(t.item)}.   {price} crowns",()=>
            {
                if(Load>=Wagons){message="Your wagons are full.";return;}
                if(!Pay(price)) return;
                t.load--;cargo[t.item]++;message="They were glad to carry less.";
            });
            if(!foe) s.Add("What have you seen on the road?",()=>message=Rumor());
            if(!Ally(t.house) && !CanFightForCart(t)) s.Add("Leave the cart, and go.",()=>
            {
                int crownsTaken=t.trader?80:15,room=Mathf.Max(0,Mathf.Min(t.load,Wagons-Load));
                crowns+=crownsTaken;cargo[t.item]+=room;travelers.Remove(t);
                Favor(t.from,-12);Opinion(Nature.Kind,-3);Feel(Act.Crime,8);
                if(!foe) bounty[(int)t.house]+=60;
                message=$"You took {crownsTaken} crowns and {room} loads."+(foe?"":$" House {t.house} will hear of it.");
            });
            return s;
        }

        bool Peopled()
        {
            if(burned?.Length!=Sites) burned=new int[Sites];
            travelers??=new();
            travelers.RemoveAll(t=>t==null || (uint)t.from>=Sites || (uint)t.to>=Sites || (uint)t.next>=Sites || (uint)t.item>=Goods || (uint)t.house>3 || float.IsNaN(t.x+t.y));
            return true;
        }
    }
}
