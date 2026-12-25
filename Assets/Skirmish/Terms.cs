using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Peace at a price both sides can name: a sum, a tribute, land, or prisoners who go home.
    public sealed partial class Marches
    {
        // Crowns a day that each house pays, or is paid when below zero, for as long as the peace lasts.
        public int[] tribute={0,0,0};
        // What the current offer holds besides crowns: a daily sum, and a settlement that changes hands, or -1.
        public int offerDaily, offerSite=-1;

        public int Paid(House h)=>h!=House.Free && h!=side && !unsworn && peaceUntil[(int)h]>day?tribute[(int)h]:0;
        public int ArmsOf(House h)=>Arms(h);
        public int Tribute { get { int n=0; foreach(var h in Great3) n+=Paid(h); return n; } }

        public int LandWorth(int site)=>(places[site].type switch {SiteType.Village=>120,SiteType.Town=>320,_=>260})+places[site].prosperity*25+places[site].troops*4;
        public bool Cedable(int site)=>(uint)site<Sites && !Capital(site) && !Great(site) && SiegeOf(site)==null;
        int Jailed(House h){int n=0;foreach(int i in Kept()) if(lords[i].house==h) n++;return n;}
        // What a house wants to be given before it makes peace. Below zero it would rather pay.
        public int Asks(House h)
        {
            int wars=0;
            foreach(var o in Great3) if(o!=side && AtWar(h,o)) wars++;
            int n=(Arms(h)-Arms(side))*4+60-regard[(int)h]-60*wars+20*pleas[(int)h];
            if(landless[(int)h]>0) n-=150;
            return Mathf.Clamp(n,-500,700);
        }
        // What a proposal is worth to them. Positive crowns and tribute are what they would pay.
        public int Bid(House h,int sum,int daily,int site,bool home)
        {
            int n=-sum-daily*Peace*3/4+(home?110*Jailed(h):0);
            if(Cedable(site)) n+=places[site].owner==side?LandWorth(site):places[site].owner==h?-LandWorth(site)*5/4:0;
            return n;
        }
        public string Unfit(House h,int sum,int daily,int site)
        {
            if(!Ruler) return "Only a marshal or a ruler makes terms.";
            if(h==House.Free || h==side || !AtWar(side,h)) return $"You are not at war with House {h}.";
            if(league) return $"House {h} is afraid of you.";
            if(site>=0 && (!Cedable(site) || places[site].owner!=side && places[site].owner!=h)) return "That land cannot change hands.";
            if(site>=0 && places[site].owner==h && LandsOf(h)<2) return $"House {h} will not give up its last home.";
            return sum<0 && crowns<-sum?"You need "+-sum+" crowns.":null;
        }
        public void Treat(House h,int sum,int daily,int site,bool home)
        {
            var why=Unfit(h,sum,daily,site);
            if(why!=null){message=why;return;}
            if(Bid(h,sum,daily,site,home)<Asks(h)){message=$"House {h} sent your envoy back. It wants more than that.";return;}
            pleas[(int)h]++;
            Sign(h,sum,daily,site,home);
        }
        void Sign(House h,int sum,int daily,int site,bool home)
        {
            crowns=Mathf.Max(0,crowns+sum);
            if(site>=0 && Cedable(site))
            {
                bool theirs=places[site].owner==h;
                if(theirs || places[site].owner==side)
                {
                    Change(site,theirs?side:h,places[site].troops);
                    if(theirs && side==House.Free) fief[site]=true;
                    Tell($"{places[site].name} now belongs to House {places[site].owner}.");
                }
            }
            Settle(h,home);
            tribute[(int)h]=daily;
            message=$"Peace with House {h} for {Peace} days."+(daily>0?$"   They pay {daily} crowns a day.":daily<0?$"   You pay {-daily} crowns a day.":"");
            Tell(message);
        }
        // A settlement of theirs beside one of ours, or the other way round, that could seal a peace.
        int Border(House from,House to)
        {
            int best=-1;
            for(int s=0;s<Sites;s++)
            {
                if(places[s].owner!=from || places[s].type!=SiteType.Village || !Cedable(s) || grant[s]>=0) continue;
                for(int o=0;o<Sites;o++) if(Linked(s,o) && places[o].owner==to && (best<0 || LandWorth(s)<LandWorth(best))) best=s;
            }
            return best;
        }
        // Turns a sum into the kind of payment a house would rather make or take.
        void Shape(House h,int sum)
        {
            offerCrowns=sum;offerDaily=0;offerSite=-1;
            int way=Fortune(830+(int)h,3);
            if(way==1 && Mathf.Abs(sum)>=60){offerDaily=sum/15;offerCrowns=0;}
            if(way!=2 || Mathf.Abs(sum)<180 || !Ruler) return;
            int land=sum>0?LandsOf(h)>2?Border(h,side):-1:LandsOf(side)>3?Border(side,h):-1;
            if(land<0) return;
            offerSite=land;offerCrowns=sum>0?Mathf.Max(0,sum-LandWorth(land)):Mathf.Min(0,sum+LandWorth(land));
        }
        public string OfferTitle
        {
            get
            {
                var parts=new List<string>();
                if(offerCrowns!=0) parts.Add(offerCrowns>0?$"they pay {offerCrowns}":$"you pay {-offerCrowns}");
                if(offerDaily!=0) parts.Add(offerDaily>0?$"they pay {offerDaily} a day":$"you pay {-offerDaily} a day");
                if(offerSite>=0) parts.Add((places[offerSite].owner==side?"you give ":"they give ")+places[offerSite].name);
                return parts.Count==0?"no payment":string.Join("   /   ",parts);
            }
        }

        bool Negotiable()
        {
            if(tribute?.Length!=3) tribute=new int[3];
            for(int i=0;i<3;i++) tribute[i]=Mathf.Clamp(tribute[i],-200,200);
            if(offerSite>=0 && !Cedable(offerSite)) offerSite=-1;
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        // The proposal on the table: a sum, a daily tribute, a settlement and the prisoners.
        int draftSum, draftDaily, draftSite=-1;
        bool draftHome=true;
        void TermsPage(House h)
        {
            var w=World;
            if(!w.AtWar(w.side,h)){draftSum=draftDaily=0;draftSite=-1;WorldPage();return;}
            Overlay=true;land=null;
            var r=Page("Terms",Middle,0,0,900,600);
            Button(r,"Back",Top,-361,-49,130,WorldPage);
            Write(r,-48,"PEACE WITH HOUSE "+h.ToString().ToUpperInvariant(),28,Accent);
            Write(r,-88,$"Their soldiers {w.ArmsOf(h)}   /   Yours {w.ArmsOf(w.side)}   /   Regard {w.regard[(int)h]}",16,Quiet);
            void Do(Action act){act();battle.SaveWorld();TermsPage(h);}
            void Line(int row,string text,params (string text,Action act)[] steps)
            {
                var box=Box(r,Top,0,-146-row*62,820,54,"1A3540");
                Label(box,Middle,-190,0,400,46,18,Cream,TextAnchor.MiddleLeft).text=text;
                for(int i=0;i<steps.Length;i++){var act=steps[i].act;Slim(Button(box,steps[i].text,Middle,366-(steps.Length-1-i)*98,0,92,()=>Do(act)),42);}
            }
            static string Pays(int n,string rest,string none)=>n==0?none:n>0?$"They pay {n} crowns{rest}":$"You pay {-n} crowns{rest}";
            Line(0,Pays(draftSum," at once","No payment at once"),("- 50",()=>draftSum=Mathf.Max(-1000,draftSum-50)),("+ 50",()=>draftSum=Mathf.Min(1000,draftSum+50)));
            Line(1,Pays(draftDaily," a day","No daily tribute"),("- 2",()=>draftDaily=Mathf.Max(-40,draftDaily-2)),("+ 2",()=>draftDaily=Mathf.Min(40,draftDaily+2)));
            if(draftSite>=0 && (!w.Cedable(draftSite) || w.places[draftSite].owner!=h && w.places[draftSite].owner!=w.side)) draftSite=-1;
            Line(2,draftSite<0?"No land changes hands":(w.places[draftSite].owner==h?"They give ":"You give ")+w.places[draftSite].name,("Theirs",()=>draftSite=Next(h)),("Yours",()=>draftSite=Next(w.side)),("None",()=>draftSite=-1));
            Line(3,draftHome?"Their captured lords go home":"You keep the captured lords",("Change",()=>draftHome=!draftHome));
            int bid=w.Bid(h,draftSum,draftDaily,draftSite,draftHome),ask=w.Asks(h);
            var why=w.Unfit(h,draftSum,draftDaily,draftSite);
            Write(r,-408,why??(bid>=ask?"They would sign this.":bid*2>=ask && ask>0 || ask-bid<120?"They want a little more.":"They want much more."),20,why==null && bid>=ask?Accent:Danger);
            Slim(Button(r,"Propose these terms",Top,0,-460,420,()=>Do(()=>w.Treat(h,draftSum,draftDaily,draftSite,draftHome)),bid>=ask && why==null),54);
            Write(r,-510,$"The peace lasts {Marches.Peace} days, and so does a tribute.",15,Quiet);
            Report(r,-562);
            int Next(House of)
            {
                for(int k=1;k<=Marches.Sites;k++){int s=(Mathf.Max(0,draftSite)+k)%Marches.Sites;if(w.places[s].owner==of && w.Cedable(s)) return s;}
                return -1;
            }
        }
    }
}
