using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Law { None, Levy, Markets, Justice }
    [Flags] public enum Works { None=0, Market=1, Granary=2, Barracks=4, Walls=8 }
    public enum Shop { None, Smithy, Weavery, Winery }

    // A trading party the player owns. It walks between two friendly places and pays on arrival.
    [Serializable]
    public sealed class Convoy
    {
        public int at, to, road;
        // Both ends of the route, and the companion who leads it plus one.
        public int from=-1, goal=-1, lead;
    }

    // Ruling and trade: buildings, governors, land grants, laws, feasts, rebellion, workshops and caravans.
    public sealed partial class Marches
    {
        static int[] Nobody(){var a=new int[Sites];Array.Fill(a,-1);return a;}
        public int[] grant=Nobody(), governor=Nobody();
        public int[] works=new int[Sites], rising=new int[Sites], ready=new int[Sites];
        public Law law;
        public int lawDay, hostDay, feast=-1, feastEnds, feasted=-1;
        public int[] glut=new int[Sites*Goods];
        public int[] pleas={0,0,0};
        public int[] shops=new int[Sites];
        public List<Convoy> convoys=new();

        public bool Ruler=>side==House.Free && !unsworn || marshal;
        public bool Rules(int site)=>places[site].owner==side && (Ruler || fief[site]);
        public bool Built(int site,Works w)=>(works[site]&(int)w)!=0;
        // Garrison the settlement grows to by itself, and the most it can hold.
        // Walls are manned more heavily the longer the war goes on.
        public int Quarters(int site)=>(places[site].type switch {SiteType.Village=>11+Mathf.Min(5,day/40),SiteType.Town=>16+Mathf.Min(16,day/12),_=>22+Mathf.Min(18,day/12)})+
            (Built(site,Works.Barracks)?6:0)+(law==Law.Levy && places[site].owner==side?4:0);
        public int Wealth(int site)=>Built(site,Works.Market)?6:4;

        public int Yield(int site)
        {
            var p=places[site];
            if(p.owner!=side || Burned(site)) return 0;
            int n=p.prosperity*(tax+(fief[site]?2:0))+(Built(site,Works.Granary)?3:0)+(governor[site]>=0?2+heroes[governor[site]].level/3:0);
            if(grant[site]>=0) n/=2;
            return law==Law.Justice?n*4/5:n;
        }
        public int Income
        {
            get
            {
                int n=0;
                for(int i=0;i<Sites;i++) n+=(Wanted(side)?0:Yield(i))+Takings(i);
                return n+(Hired?hirePay:0)+Tolls;
            }
        }

        // Every change of owner goes through here, so grants and governors never outlive it.
        void Change(int site,House to,int men)
        {
            var p=places[site];
            bool kept=p.owner==to;
            p.owner=to;p.troops=men;
            if(kept) return;
            if(posted[site].Total>0){Tell($"Your garrison of {posted[site].Total} in {p.name} is lost.");posted[site]=new Roster(0,0);}
            fief[site]=false;grant[site]=-1;rising[site]=0;
            loyal[site]=Foreign(site)?40:75;
            if(governor[site]>=0){heroes[governor[site]].rest=2;governor[site]=-1;}
        }

        public static int WorkCost(Works w)=>w switch {Works.Market=>120,Works.Granary=>90,Works.Barracks=>110,_=>150};
        public static string WorkUse(Works w)=>w switch {
            Works.Market=>"more prosperity",Works.Granary=>"+3 crowns a day",Works.Barracks=>"six more defenders",_=>"a stronger gate"};
        public bool Fits(int site,Works w)=>w!=Works.Walls || places[site].type!=SiteType.Village;
        public void Build(int site,Works w)
        {
            if(!Rules(site)){message="Only a ruler or the holder of a fief can build here.";return;}
            if(rising[site]!=0){message=$"The builders are busy until day {ready[site]}.";return;}
            if(Built(site,w) || !Fits(site,w)){message="There is nothing more to build there.";return;}
            if(!Pay(WorkCost(w))) return;
            rising[site]=(int)w;ready[site]=day+5;
            message=$"{w}: work has begun in {places[site].name}. Ready on day {ready[site]}.";
        }

        // A governing companion stays behind instead of marching with the company.
        public void Appoint(int site)
        {
            if(!Rules(site)){message="Only a ruler or the holder of a fief can appoint a governor.";return;}
            int next=governor[site]+1;
            while(next<Friends && !(Has(next) && !Abroad(next) && Array.IndexOf(governor,next)<0)) next++;
            governor[site]=next<Friends?next:-1;
            message=next<Friends?Notables.Pal(next)+" now governs "+places[site].name+".":"Nobody governs "+places[site].name+".";
        }

        public void Grant(int site,int lord)
        {
            if(!Ruler){message="Only a ruler can grant land.";return;}
            if((uint)lord>=lords.Length || lords[lord].house!=side || places[site].owner!=side || grant[site]>=0 || Capital(site)){message="That land cannot be granted.";return;}
            grant[site]=lord;fief[site]=false;
            foreach(var l in lords) if(l.house==side && l!=lords[lord]) l.favor-=3;
            lords[lord].favor+=25;
            message=$"{places[site].name} now belongs to {lords[lord].name}.   +25 favor";
            Tell(lords[lord].name+" was granted "+places[site].name+".");
        }

        public static string LawUse(Law l)=>l switch {
            Law.Levy=>"larger garrisons, less goodwill",Law.Markets=>"cheaper goods at home",Law.Justice=>"growing goodwill, a fifth less income",_=>"no special law"};
        public void Decree()
        {
            if(!Ruler){message="Only a ruler can set the law.";return;}
            if(day<lawDay){message=$"The council will not change the law again before day {lawDay}.";return;}
            law=(Law)(((int)law+1)%4);lawDay=day+8;
            // Nobody was asked.
            foreach(int i in Seats()) if(Taste(i,Motion.Law,(int)law,-1)<0) lords[i].favor--;
            message="New law: "+law+", "+LawUse(law)+".";
        }

        public void Host()
        {
            if(Away()) return;
            if(!Rules(here) || Site.type==SiteType.Village){message="Hold a feast in a town or keep that you rule.";return;}
            if(day<hostDay){message=$"Everyone is still full. Wait until day {hostDay}.";return;}
            if(cargo[(int)TradeGood.Wine]<2){message="A feast needs two loads of wine.";return;}
            if(!Pay(100)) return;
            Feel(Act.Feast,8);
            cargo[(int)TradeGood.Wine]-=2;hostDay=day+15;renown+=4;morale=Mathf.Min(100,morale+15);
            foreach(var l in lords) if(l.house==side && l.held==0) l.favor+=8;
            Tell("You held a feast in "+Site.name+".");
            Advance();
            message="The feast lasted until morning.   +8 favor with your lords, +4 renown";
        }
        public bool Feasting=>feast==here && day<=feastEnds && feasted!=feastEnds && Welcome;
        public void Attend()
        {
            if(!Feasting) return;
            Feel(Act.Feast,5);
            feasted=feastEnds;renown++;morale=Mathf.Min(100,morale+8);
            var host=Site.owner;
            foreach(var l in lords) if(l.house==host && l.held==0) l.favor+=5;
            Advance();
            message="You were seen, fed and argued with.   +5 favor with the lords of House "+host;
        }

        void Reign()
        {
            for(int i=0;i<Sites;i++)
            {
                if(rising[i]!=0 && day>=ready[i])
                {
                    works[i]|=rising[i];
                    if((Works)rising[i]==Works.Market) places[i].prosperity=Mathf.Min(Wealth(i),places[i].prosperity+1);
                    Tell($"{(Works)rising[i]} finished in {places[i].name}.");
                    rising[i]=0;
                }
                if((day+i)%9==0) places[i].prosperity=Mathf.Clamp(places[i].prosperity+1,1,Mathf.Max(places[i].prosperity,Wealth(i)));
                if(day%4==0 && places[i].owner==side && law==Law.Justice) Favor(i,1);
                if(day%4==0 && places[i].owner==side && law==Law.Levy) Favor(i,-1);
            }
            for(int i=0;i<glut.Length;i++) glut[i]-=Math.Sign(glut[i]);
            if(day%12==0) for(int i=0;i<3;i++) pleas[i]=Mathf.Max(0,pleas[i]-1);
            if(day>feastEnds) feast=-1;
            if(day%15==0)
            {
                int host=day/15%3;
                if(places[capitals[host]].owner!=House.Free)
                {
                    feast=capitals[host];feastEnds=day+4;
                    Tell("House "+places[feast].owner+" holds a feast in "+places[feast].name+" until day "+feastEnds+".");
                }
            }
            if(Ruler && day%6==0) Loyalty();
            Trading();
            Unrest();
        }

        // Lords without land grow restless under a ruler. The unhappiest leave, with any land they hold.
        void Loyalty()
        {
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.house!=side || i==spouse) continue;
                if(Array.IndexOf(grant,i)<0) l.favor--;
                if(l.favor==-9) Tell(l.name+" is restless and speaks against you.");
                if(l.favor>-12) continue;
                var to=side!=House.Thorn && AtWar(side,House.Thorn)?House.Thorn:side==House.Ash?House.Tide:House.Ash;
                l.house=to;l.favor=-20;l.follow=0;
                string land="";
                for(int s=0;s<Sites;s++) if(grant[s]==i){Change(s,to,places[s].troops);land=" with "+places[s].name;}
                Tell($"{l.name} rebelled and joined House {to}{land}.");
            }
        }

        // Trade.
        static readonly int[] worth={12,23,34,17,20,40,14,19,16};
        public static readonly int Goods=worth.Length;
        public static bool Exports(int site,SiteType type,int item)=>item<3?(int)type==(item+1)%3:
            item==3?site is 2 or 6 or 22:item==4?site is 0 or 4 or 17:item==5?site is 5 or 7 or 21:
            item==6?site is 3 or 9 or 15:item==7?site is 6 or 11 or 20:site is 1 or 10 or 23;
        public int Load { get { int n=0; foreach(int c in cargo) n+=c; return n; } }
        public int Wagons=>24+Size/2+craft[1]*4+4*Helps(Office.Quartermaster)+(Perked(Perk.PackTrain)?12:0);

        public int Takings(int site)
        {
            if(shops[site]==0 || Hostile(places[site].owner) || Producing(site)) return 0;
            bool suited=(Shop)shops[site]==(site switch {0 or 18=>Shop.Weavery,4 or 15=>Shop.Smithy,_=>Shop.Winery});
            return 6+places[site].prosperity+(suited?4:0);
        }
        public const int ShopCost=260, ConvoyCost=220;
        public void OpenShop(Shop kind)
        {
            if(!AtGuild()) return;
            if(shops[here]!=0 && kind!=Shop.None)return;
            if(Stored(here)>0){message="Empty the warehouse before selling the workshop.";return;}
            if(shops[here]!=0){crowns+=ShopCost/2;shops[here]=0;processGoods[here]=false;message="You sold the workshop for "+ShopCost/2+" crowns.";return;}
            if(kind==Shop.None || !Pay(ShopCost)) return;
            shops[here]=(int)kind;message=$"The {kind.ToString().ToLowerInvariant()} is yours. It earns about {Takings(here)} crowns a day.";
        }
        int NextTown(int from)
        {
            for(int k=1;k<towns.Length;k++)
            {
                int to=towns[(Array.IndexOf(towns,from)+k)%towns.Length];
                if(to!=from && !Hostile(places[to].owner)) return to;
            }
            return -1;
        }
        public void Outfit()
        {
            if(Site.type!=SiteType.Town || !Welcome){message="Caravans set out from friendly towns.";return;}
            if(convoys.Count>=2){message="Two caravans are as many as you can manage.";return;}
            int to=NextTown(here);
            if(to<0){message="There is no second friendly town to trade with. Buy a truce first.";return;}
            if(!Pay(ConvoyCost)) return;
            convoys.Add(new Convoy{at=here,to=to,from=here,goal=to});
            message="Your caravan left for "+places[to].name+".";
        }
        // Moves one end of a route to the next friendly place.
        public void Route(int convoy,bool end)
        {
            if((uint)convoy>=convoys.Count) return;
            var c=convoys[convoy];
            int old=end?c.goal:c.from,fixedEnd=end?c.from:c.goal;
            for(int k=1;k<Sites;k++)
            {
                int s=(old+k)%Sites;
                if(s==fixedEnd || Hostile(places[s].owner)) continue;
                bool bound=c.to==old;
                if(end) c.goal=s; else c.from=s;
                if(bound) c.to=s;
                message=$"The caravan now trades between {places[c.from].name} and {places[c.goal].name}.";
                return;
            }
            message="There is nowhere else it could go.";
        }
        // The next free companion leads the caravan, or nobody.
        public void Escort(int convoy)
        {
            if((uint)convoy>=convoys.Count) return;
            var c=convoys[convoy];
            int next=c.lead;
            while(next<Friends && !Fit(next)) next++;
            c.lead=next<Friends?next+1:0;
            message=c.lead>0?Notables.Pal(next)+" rode off to lead the caravan.":"The caravan travels with hired guards.";
        }
        public void Disband(int convoy)
        {
            if((uint)convoy>=convoys.Count) return;
            convoys.RemoveAt(convoy);crowns+=ConvoyCost/2;message="You sold the wagons and the mules.";
        }
        void Trading()
        {
            for(int i=convoys.Count-1;i>=0;i--)
            {
                var c=convoys[i];
                if(c.at==c.to || Hostile(places[c.to].owner))
                {
                    int next=c.at==c.goal || c.to==c.goal && c.at!=c.from?c.from:c.goal;
                    // War closed that end of the route. Wait for better times.
                    if(next==c.at || Hostile(places[next].owner)) continue;
                    c.to=next;c.road=0;
                }
                var d=Distances(c.to);
                for(int s=0;s<Sites;s++) if(Linked(c.at,s) && d[s]<d[c.at]){c.at=s;break;}
                c.road++;
                if(EnemyNear(c.at) && Chance(200+i)<(c.lead>0?4:14)){if(c.lead>0) heroes[c.lead-1].rest=5;Tell("Raiders took your caravan near "+places[c.at].name+".");convoys.RemoveAt(i);continue;}
                if(c.at!=c.to) continue;
                int gain=22+c.road*9+places[c.at].prosperity*3+craft[1]*3+(Perked(Perk.Caravaneer)?10:0)+(c.lead>0?8+heroes[c.lead-1].level*2:0);
                if(Trading(places[c.at].owner)) gain+=gain/3;
                crowns+=gain;Tell($"Your caravan reached {places[c.at].name} and earned {gain} crowns.");
            }
        }

        // Captured soldiers can join the company, one a day at first and more with leadership.
        public int enlistDay, enlisted;
        public void Enlist()
        {
            if(captives==0){message="You hold no prisoners.";return;}
            if(Size>=Limit){message=Full;return;}
            if(enlistDay!=day){enlistDay=day;enlisted=0;}
            if(enlisted>craft[0]){message="No more of them are willing today.";return;}
            if(!Pay(6)) return;
            Blend(side);
            captives--;enlisted++;troops[0]++;Blend(Rival(here));morale=Mathf.Max(0,morale-3);
            message="A prisoner took your colors. The others are not pleased.   -3 morale";
        }

        bool Governed()
        {
            foreach(var a in new[]{grant,governor,works,rising,ready,shops}) if(a?.Length!=Sites) return false;
            if(pleas?.Length!=3 || !Enum.IsDefined(typeof(Law),law)) return false;
            if(cargo.Length<Goods) Array.Resize(ref cargo,Goods);
            if(glut?.Length!=Sites*Goods) glut=new int[Sites*Goods];
            for(int i=0;i<Sites;i++)
            {
                if(grant[i]>=lords.Length || governor[i]>=Friends || (uint)shops[i]>3) return false;
                if(governor[i]>=0 && !Has(governor[i])) governor[i]=-1;
            }
            convoys??=new();
            convoys.RemoveAll(c=>c==null || (uint)c.at>=Sites || (uint)c.to>=Sites);
            foreach(var c in convoys)
            {
                // Before routes could be chosen, caravans went from town to town.
                if((uint)c.goal>=Sites) c.goal=c.to;
                if((uint)c.from>=Sites || c.from==c.goal) c.from=c.goal==0?4:0;
            }
            return feast<Sites;
        }
    }
}
