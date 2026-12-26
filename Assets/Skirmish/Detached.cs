using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Duty { Guard, Hunt, Escort }

    // Soldiers of the player who ride under a companion.
    [Serializable]
    public sealed class Party
    {
        public int hero, post;
        public Duty duty;
        public Roster men=new(0,0);
        public float x, y;
        public Vector2 At { get=>new(x,y); set{x=value.x;y=value.y;} }
    }

    // The player's own soldiers away from the company: stationed in settlements, or led by companions.
    public sealed partial class Marches
    {
        public const int MostParties=2, PartyCost=40;
        static Roster[] Barracks(){var a=new Roster[Sites];for(int i=0;i<Sites;i++) a[i]=new Roster(0,0);return a;}
        public Roster[] posted=Barracks();
        public List<Party> parties=new();
        // Own soldiers who joined the current battle from outside the company, and how many each group sent.
        [NonSerialized] readonly List<(Roster home,Roster sent)> kin=new();

        public int Defenders(int site)=>places[site].troops+posted[site].Total;
        public Party Leads(int companion)=>parties.Find(p=>p.hero==companion);
        public Convoy Escorts(int companion)=>convoys.Find(c=>c.lead==companion+1);
        public bool Abroad(int companion)=>heroes[companion].heldBy>0 || Leads(companion)!=null || Escorts(companion)!=null || heroes[companion].herald>0;
        public bool Beside(Party p)=>(p.At-Spot).sqrMagnitude<42*42;
        public int Command(Party p)=>Mathf.Min(30,10+heroes[p.hero].level*2+craft[0]*2);

        public static int Count(Roster r,int kind,int tier)=>tier==2?r.elites[kind]:tier==1?r.veterans[kind]:r.Recruits(kind);
        static void Shift(Roster from,Roster to,int kind,int tier,int n)
        {
            if(tier==2) from.elites[kind]-=n;
            if(tier==1) from.veterans[kind]-=n;
            from[kind]-=n;
            to.Add(kind,n,tier==1?n:0,tier==2?n:0);
        }
        // The least experienced are the first to fall.
        static void Fall(Roster r,int kind,int n)
        {
            for(;n>0 && r[kind]>0;n--) Shift(r,new Roster(0,0),kind,r.Recruits(kind)>0?0:r.veterans[kind]>0?1:2,1);
        }
        static void Fall(Roster r,int n)
        {
            for(;n>0 && r.Total>0;n--)
            {
                int most=0;
                for(int k=1;k<4;k++) if(r[k]>r[most]) most=k;
                Fall(r,most,1);
            }
        }
        // As many as there is room for come back to the company. The rest go home.
        int Rejoin(Roster r)
        {
            int back=0;
            for(int tier=2;tier>=0;tier--) for(int k=0;k<4;k++)
            {
                int n=Mathf.Min(Count(r,k,tier),Limit-Size);
                if(n<=0) continue;
                Shift(r,troops,k,tier,n);back+=n;
            }
            for(int k=0;k<4;k++) r[k]=0;
            return back;
        }

        // Moves soldiers between the company and the garrison here. A negative number takes them back.
        public void Station(int kind,int tier,int n)
        {
            if(Away()) return;
            if(n>0 && !Rules(here)){message="You can only station soldiers where you rule or hold a fief.";return;}
            Exchange(posted[here],kind,tier,n,Quarters(here),"the garrison of "+Site.name);
        }
        public void Assign(int companion,int kind,int tier,int n)
        {
            var p=Leads(companion);
            if(p==null) return;
            if(!Beside(p)){message=Notables.Pal(companion)+" is too far away.";return;}
            Exchange(p.men,kind,tier,n,Command(p),Notables.Pal(companion)+"'s party");
        }
        void Exchange(Roster other,int kind,int tier,int n,int most,string name)
        {
            if((uint)kind>3 || (uint)tier>2) return;
            bool give=n>0;
            var from=give?troops:other;
            int room=give?most-other.Total:Limit-Size;
            n=Mathf.Min(Mathf.Abs(n),Count(from,kind,tier));
            if(n==0) return;
            if(room<=0){message=give?$"No more than {most} fit into {name}.":Full;return;}
            n=Mathf.Min(n,room);
            RollCall();
            Shift(from,give?other:troops,kind,tier,n);
            RollCall();
            message=give?$"{n} joined {name}.":$"{n} came back from {name}.";
        }

        // A companion rides out with some of the company, two parties at most.
        public void Entrust(int companion)
        {
            if((uint)companion>=Friends || !Fit(companion)){message="That companion is not free.";return;}
            if(parties.Count>=MostParties){message="Two parties are as many as you can keep track of.";return;}
            if(troops.Total<8){message="You need eight soldiers to split the company.";return;}
            if(!Pay(PartyCost)) return;
            var p=new Party{hero=companion,post=here,At=Spot+new Vector2(12,-10)};
            for(int left=4;left>0;left--)
            {
                int most=0;
                for(int k=1;k<4;k++) if(troops[k]>troops[most]) most=k;
                Shift(troops,p.men,most,troops.Recruits(most)>0?0:troops.veterans[most]>0?1:2,1);
            }
            parties.Add(p);
            RollCall();
            message=Notables.Pal(companion)+" now leads four soldiers. Send more along, and give orders.";
        }
        public void Direct(int companion,Duty duty,int post)
        {
            var p=Leads(companion);
            if(p==null || (uint)post>=Sites) return;
            p.duty=duty;p.post=post;
            string name=Notables.Pal(companion);
            message=duty switch {Duty.Escort=>name+" will ride with you.",Duty.Hunt=>$"{name} will hunt raiders near {places[post].name}.",_=>$"{name} will guard {places[post].name}."};
        }
        // The next settlement of one's own side to look after.
        public int NextPost(int from)
        {
            for(int k=1;k<=Sites;k++) if(places[(from+k)%Sites].owner==side) return (from+k)%Sites;
            return here;
        }
        public void Recall(int companion)
        {
            var p=Leads(companion);
            if(p==null) return;
            if(!Beside(p)){p.duty=Duty.Escort;message=Notables.Pal(companion)+" is on the way back to you.";return;}
            int had=p.men.Total,back=Rejoin(p.men);
            parties.Remove(p);
            message=Notables.Pal(companion)+" is back with the company."+(had>back?$" There was no room for {had-back} soldiers.":"");
        }

        // Half pay for a quiet life behind a wall. Parties draw full pay.
        int PayAbroad { get {
            int n=0;
            foreach(var r in posted) n+=r.Total;
            n=(n+2)/4;
            foreach(var p in parties) n+=p.men.Total/2+p.men.riders+p.men.mystics;
            return n;
        } }
        void Desert()
        {
            if(troops.Total>0){LeaveRanks(troops,0,Spot);return;}
            for(int i=0;i<posted.Length;i++)
                if(posted[i].Total>0){LeaveRanks(posted[i],i+1,Map[i]);return;}
            foreach(var p in parties)if(p.men.Total>1){LeaveRanks(p.men,-p.hero-1,p.At);return;}
        }

        void Ride(float hours)
        {
            for(int i=parties.Count-1;i>=0;i--)
            {
                var p=parties[i];
                if(p.duty==Duty.Escort && (p.At-Spot).sqrMagnitude<60*60){p.At=Spot+new Vector2(-18-i*8,-12);continue;}
                var goal=p.duty==Duty.Escort?Spot:Map[p.post];
                int threat=-1;
                for(int k=0;k<lords.Length;k++)
                    if(lords[k].held==0 && lords[k].men>0 && Enemy(k) && (lords[k].At-p.At).sqrMagnitude<70*70 && (threat<0 || lords[k].men>lords[threat].men)) threat=k;
                int prey=-1;
                if(p.duty==Duty.Hunt)
                    for(int k=0;k<bands.Count;k++)
                        if(bands[k].men<=p.men.Total+2 && (bands[k].At-Map[p.post]).sqrMagnitude<190*190 &&
                            (prey<0 || (bands[k].At-p.At).sqrMagnitude<(bands[prey].At-p.At).sqrMagnitude)) prey=k;
                bool outmatched=threat>=0 && lords[threat].men>p.men.Total;
                int refuge=outmatched?Nearest(Closest(p.At),s=>places[s].owner==side):-1;
                if(refuge>=0) goal=Map[refuge]; else if(prey>=0) goal=bands[prey].At;
                p.At=Vector2.MoveTowards(p.At,goal,16*Ease(LandAt(p.At))*hours);
                int site=Closest(p.At);
                bool sheltered=places[site].owner==side && (Map[site]-p.At).sqrMagnitude<Touch*Touch;
                if(threat>=0 && !sheltered && (lords[threat].At-p.At).sqrMagnitude<Touch*Touch) {Brawl(p,lords[threat],null);continue;}
                for(int k=bands.Count-1;k>=0;k--)
                    if(k!=raid && !sheltered && (bands[k].At-p.At).sqrMagnitude<Touch*Touch){Brawl(p,null,bands[k]);break;}
            }
        }

        // A party meets a lord or a band without the captain.
        void Brawl(Party p,Lord lord,Band band)
        {
            string name=Notables.Pal(p.hero),place=places[Closest(p.At)].name;
            float ours=(Might(p.men)+2.5f+heroes[p.hero].level*.4f)*(.85f+Fortune(600+p.hero+(int)hour,30)*.01f);
            float theirs=(lord?.men ?? band.men)*(lord!=null?1.15f:1);
            float ratio=Mathf.Min(ours,theirs)/Mathf.Max(.1f,Mathf.Max(ours,theirs));
            if(ours>=theirs)
            {
                Fall(p.men,Mathf.RoundToInt(p.men.Total*(1-Mathf.Sqrt(1-ratio*ratio))*.6f));
                if(lord!=null){Scatter(lord);Tell($"{name} drove {lord.name} away near {place}.");}
                else
                {
                    int take=band.men*5;crowns+=take;Forget(bands.IndexOf(band));
                    Tell($"{name} beat {band.men} raiders near {place} and sent you {take} crowns.");
                }
                Teach(p.hero,25);
                if(p.men.Total>0) return;
            }
            else
            {
                if(lord!=null) lord.men=Mathf.Max(3,lord.men-Mathf.RoundToInt(ours*.4f)); else band.Reduce(Mathf.Max(2,band.men-Mathf.RoundToInt(ours*.4f)));
                Fall(p.men,Mathf.CeilToInt(p.men.Total*.6f));
            }
            int home=Rejoin(p.men);
            heroes[p.hero].rest=6;parties.Remove(p);
            Tell($"{name}'s party was beaten near {place}. {home} soldiers made it back.");
        }
        void Forget(int band)
        {
            if(band<0) return;
            bands.RemoveAt(band);
            if(raid==band) raid=-1; else if(raid>band) raid--;
            if(toBand==band) toBand=-1; else if(toBand>band) toBand--;
        }

        // Once a day: parties find recruits in friendly places, and garrisons on lost land come home.
        void Quarter()
        {
            for(int i=0;i<Sites;i++)
                if(posted[i].Total>0 && places[i].owner!=side){int n=Rejoin(posted[i]);Tell($"Your garrison left {places[i].name}. {n} soldiers came back.");}
            foreach(var p in parties)
            {
                if(day%3!=p.hero%3 || p.men.Total>=Command(p)) continue;
                int site=Closest(p.At);
                if((Map[site]-p.At).sqrMagnitude<30*30 && !Hostile(places[site].owner)){Blend(side);p.men.Add(day%2,1,0,0);Blend(Origin(site));}
            }
        }

        bool Accounted()
        {
            if(posted?.Length!=Sites) posted=Barracks();
            for(int i=0;i<Sites;i++){posted[i]??=new Roster(0,0);posted[i].Resize(60);}
            parties??=new();
            var seen=new HashSet<int>();
            parties.RemoveAll(p=>p?.men==null || (uint)p.hero>=Friends || !Has(p.hero) || !seen.Add(p.hero) || (uint)p.post>=Sites || float.IsNaN(p.x+p.y));
            foreach(var p in parties)
            {
                p.men.Resize(30);
                if(!Enum.IsDefined(typeof(Duty),p.duty)) p.duty=Duty.Guard;
                int seat=Array.IndexOf(governor,p.hero);
                if(seat>=0) governor[seat]=-1;
            }
            foreach(var c in convoys) if(c.lead<0 || c.lead>Friends || c.lead>0 && (!Has(c.lead-1) || !seen.Add(c.lead-1))) c.lead=0;
            return parties.Count<=4;
        }
    }

    public sealed partial class BattleHud
    {
        void Report(RectTransform r,float y)=>Label(r,Top,0,y,900,44,17,Accent).text=battle.SaveProblem??World.message;

        // Everyone who travels along or could: what they are good at, what they think, and what they are doing.
        int fellow=-1;
        void RetinuePage()
        {
            Overlay=true;
            var w=World;
            if(fellow<0) for(int i=Marches.Friends-1;i>=0;i--) if(w.Has(i)) fellow=i;
            fellow=Mathf.Clamp(fellow,0,Marches.Friends-1);
            var r=Page("Companions",Middle,0,0,1150,664);
            Button(r,"Back",Top,-486,-49,130,WorldPage);
            Write(r,-48,"COMPANIONS",28,Accent);
            void Do(Action act){act();battle.SaveWorld();RetinuePage();}
            for(int i=0;i<Marches.Friends;i++)
            {
                int n=i;
                Slim(Button(r,Notables.Pal(i)+"   /   "+(w.VassalOf(i)>=0?"Your vassal":w.Has(i)?"Level "+w.heroes[i].level:"Not with you"),Top,-390,-108-i*40,320,()=>{fellow=n;RetinuePage();},i==fellow),36);
            }
            int id=fellow;
            var card=Box(r,Top,170,-328,770,476,"1C3944");
            var f=Marches.Fellows[id];
            var h=w.heroes[id];
            var p=w.Leads(id);var c=w.Escorts(id);
            int seat=Array.IndexOf(w.governor,id),post=Array.IndexOf(w.office,id+1),head=Array.FindIndex(w.formation,o=>o.leader==id+1);
            bool here=w.Has(id);
            Write(card,-30,Notables.Pal(id)+"   /   "+Notables.Title(Notables.Friend(id)),24,Accent);
            string about=w.VassalOf(id)>=0?"Now a lord of yours.":!here?w.day<h.away?"Rode away. Nobody can say where.":"Not with you. Look around "+w.places[w.Lodging(id)].name+".":
                p!=null?$"Leads {p.men.Total} of {w.Command(p)} men near {w.places[w.Near(p)].name}":
                c!=null?"Leads the caravan to "+w.places[c.to].name:
                seat>=0?"Governs "+w.places[seat].name:
                h.herald>0?$"Speaks for you until day {h.herald}":
                h.heldBy>0?"Held by   /   "+World.lords[h.heldBy-1].name:h.rest>0?$"Recovering for {h.rest} more days":head>=0?"With the company   /   Leads the "+DivisionName(head).ToLowerInvariant():"With the company";
            Write(card,-66,about,17);
            float y=-112;
            void Line(string label,string text)
            {
                Label(card,Top,-270,y,190,34,16,Quiet).text=label;
                Label(card,Top,100,y,500,34,17,Cream).text=text;
                y-=36;
            }
            Line("Craft",f.Craft+"   /   "+Marches.OfficeUse(f.Craft));
            Line("In command",Marches.Suits(f.Style,Group.All)+"");
            if(here)
            {
                Line("Mood",Marches.Humor(h.mood));
                Line("Likes",Marches.ActName(f.Likes));
                Line("Cannot stand",Marches.ActName(f.Hates));
                Line("Friend and rival",Notables.Pal(f.Friend)+"   /   "+Notables.Pal(f.Rival));
            }
            else if(w.VassalOf(id)<0) Line("Price",w.Asks(id)==0?"Joins a friend for nothing":w.Asks(id)+" crowns");
            void Cell(int k,int row,string text,Action act,bool on=false)=>Slim(Button(card,text,Top,-249+k*249,-366-row*58,238,act,on),50);
            if(here)
            {
                Cell(0,0,"Office   /   "+(post<0?"none":((Office)post).ToString()),()=>Do(()=>w.Entitle(id)),post>=0);
                Cell(1,0,"Talk",()=>Talk(Notables.Friend(id)));
                Cell(2,0,"Equipment",()=>KitPage(true,5+id));
                if(p!=null)
                {
                    Cell(0,1,p.duty switch {Duty.Escort=>"Rides with you",Duty.Hunt=>"Hunts raiders",_=>"Guards"},()=>Do(()=>w.Direct(id,(Duty)(((int)p.duty+1)%3),p.post)),true);
                    if(p.duty!=Duty.Escort) Cell(1,1,w.places[p.post].name,()=>Do(()=>w.Direct(id,p.duty,w.NextPost(p.post))));
                    else if(w.Beside(p)) Cell(1,1,"Exchange soldiers",()=>ExchangePage(id));
                    Cell(2,1,w.Beside(p)?"Back to the company":"Recall",()=>Do(()=>w.Recall(id)));
                    if(p.duty!=Duty.Escort && w.Beside(p)) Slim(Button(card,"Exchange soldiers",Top,249,-312,238,()=>ExchangePage(id)),46);
                }
                else if(w.Fit(id)) Cell(0,1,$"Lead a party   {Marches.PartyCost}",()=>Do(()=>w.Entrust(id)));
                if(p==null && w.CanHerald(id) && w.renown>=Marches.HeraldAt) Cell(1,1,$"Speak for me   /   {Marches.Herald} days",()=>Do(()=>w.SendHerald(id)));
            }
            Report(r,-616);
        }

        // Soldiers by rank, with the company on one side and a garrison (-1) or a companion's party on the other.
        void ExchangePage(int companion)
        {
            Overlay=true;
            var w=World;
            bool garrison=companion<0;
            var p=garrison?null:w.Leads(companion);
            if(!garrison && p==null){RetinuePage();return;}
            var other=garrison?w.posted[w.here]:p.men;
            var r=Page("Exchange",Middle,0,0,1150,640);
            Button(r,"Back",Top,-486,-49,130,garrison?WorldPage:RetinuePage);
            Write(r,-48,garrison?"GARRISON":"SOLDIERS",28,Accent);
            Write(r,-92,$"Company {w.Size} of {w.Limit}   /   "+(garrison?$"Your soldiers here {other.Total} of {w.Quarters(w.here)}   /   Defenders {w.Site.troops}":$"{Notables.Pal(companion)} {other.Total} of {w.Command(p)}"),17,Quiet);
            void Move(int kind,int tier,int n)
            {
                if(garrison) w.Station(kind,tier,n); else w.Assign(companion,kind,tier,n);
                battle.SaveWorld();ExchangePage(companion);
            }
            for(int k=0;k<4;k++) for(int t=0;t<3;t++)
            {
                int kind=k,tier=t;
                var card=Box(r,Top,-376+t*376,-170-k*106,362,98,"1C3944");
                Write(card,-22,$"{Marches.RankName(w.Kin(k),k,t)}   /   {Marches.Count(w.troops,k,t)} with you, {Marches.Count(other,k,t)} there",16);
                for(int b=0;b<4;b++)
                {
                    int n=new[]{-5,-1,1,5}[b];
                    Slim(Button(card,n<0?$"Take {-n}":$"Give {n}",Top,-129+b*86,-65,80,()=>Move(kind,tier,n)),42);
                }
            }
            Report(r,-590);
        }

        // Caravans: where they trade and who leads them.
        void CaravanPage()
        {
            Overlay=true;
            var w=World;
            var r=Page("Caravans",Middle,0,0,1150,560);
            Button(r,"Back",Top,-486,-49,130,WorldPage);
            Write(r,-48,"CARAVANS",28,Accent);
            Wrap(r,-102,"A caravan trades between two places. Far and wealthy places pay more. Raiders rarely trouble a caravan that a companion leads.",16,Quiet,900,44);
            void Do(Action act){act();battle.SaveWorld();CaravanPage();}
            for(int i=0;i<2;i++)
            {
                int n=i;
                var card=Box(r,Top,0,-196-i*134,1100,124,"1C3944");
                if(i>=w.convoys.Count)
                {
                    Slim(Button(card,$"Send a caravan   {Marches.ConvoyCost}",Top,0,-62,380,()=>Do(()=>w.Outfit()),i==w.convoys.Count),50);
                    continue;
                }
                var c=w.convoys[i];
                Write(card,-26,$"Near {w.places[c.at].name}, on the way to {w.places[c.to].name}",17);
                Slim(Button(card,"From   /   "+w.places[c.from].name,Top,-412,-82,250,()=>Do(()=>w.Route(n,false))),50);
                Slim(Button(card,"To   /   "+w.places[c.goal].name,Top,-150,-82,250,()=>Do(()=>w.Route(n,true))),50);
                Slim(Button(card,"Leader   /   "+(c.lead>0?Notables.Pal(c.lead-1):"none"),Top,125,-82,276,()=>Do(()=>w.Escort(n))),50);
                Slim(Button(card,$"Sell   /   {Marches.ConvoyCost/2}",Top,400,-82,250,()=>Do(()=>w.Disband(n))),50);
            }
            Report(r,-510);
        }
    }
}
