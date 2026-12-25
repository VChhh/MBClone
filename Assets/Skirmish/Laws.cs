using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Law { None, Levy, Markets, Justice, Tithe, Rights, Muster, Wardens, Granaries, Council }

    // The laws of the player's side. Any number can stand at once. Each one gives something and costs something.
    public sealed partial class Marches
    {
        public const int LawCount=9, LawRest=6, WardenPay=10;
        // One bit for each law.
        public int laws;
        // Campaigns from before laws could stand together had this one.
        public Law law;
        public int lawDay;

        public bool Stands(Law l)=>l!=Law.None && (laws>>(int)l&1)!=0;
        public int LawsInForce { get { int n=0; for(int i=1;i<=LawCount;i++) if(Stands((Law)i)) n++; return n; } }
        public static string LawName(Law l)=>l switch {Law.Levy=>"The levy",Law.Tithe=>"The tithe",Law.Rights=>"Old rights",Law.Muster=>"Common muster",Law.Wardens=>"Road wardens",Law.Council=>"Open council",_=>l.ToString()};
        public static string LawUse(Law l)=>l switch {
            Law.Levy=>"larger garrisons, less goodwill",Law.Markets=>"cheaper goods at home, less from towns",Law.Justice=>"growing goodwill, a fifth less income",
            Law.Tithe=>"a quarter more income, grumbling lords",Law.Rights=>"conquered people calm down and pay less",Law.Muster=>"lords gather men faster, people resent it",
            Law.Wardens=>"safer roads, ten crowns a day",Law.Granaries=>"cheaper food at home, less from villages",Law.Council=>"content lords, two votes fewer for you",_=>"no special law"};

        void Enact(Law l)
        {
            bool ends=Stands(l);
            laws^=1<<(int)l;lawDay=day+LawRest;
            message=ends?$"{LawName(l)}: the law has ended.":$"New law: {LawName(l)}, {LawUse(l)}.";
            Tell(message);
        }
        // A ruler can decide alone, and the lords remember it.
        public void Decree(Law l)
        {
            if(l==Law.None || !Enum.IsDefined(typeof(Law),l)) return;
            if(!Ruler){message="Only a ruler can set the law.";return;}
            if(day<lawDay){message=$"The council will not change the law again before day {lawDay}.";return;}
            foreach(int i in Seats()) if(Taste(i,Motion.Law,(int)l,-1)<0) lords[i].favor--;
            Enact(l);
        }
        // What one lord thinks of a law, or of ending it.
        int Leaning(Law l,Func<int,int,int,int,int> by)
        {
            int n=l switch {
                Law.Levy=>by(-3,3,1,-1),Law.Markets=>by(1,-1,-1,4),Law.Justice=>by(4,0,1,-3),Law.Tithe=>by(-3,-1,-4,3),Law.Rights=>by(4,-2,-2,-1),
                Law.Muster=>by(-2,4,2,-1),Law.Wardens=>by(2,-1,1,2),Law.Granaries=>by(3,-1,-1,1),Law.Council=>by(2,1,4,1),_=>0};
            return Stands(l)?-n:n;
        }

        // What the laws add to and take from the crowns of one settlement.
        int Taxed(int site,int n)
        {
            var type=places[site].type;
            if(Stands(Law.Markets) && type==SiteType.Town) n-=2;
            if(Stands(Law.Granaries) && type==SiteType.Village) n-=1;
            if(Stands(Law.Rights) && Foreign(site)) n-=n/4;
            if(Stands(Law.Justice)) n=n*4/5;
            return Mathf.Max(0,n);
        }
        // A quarter of everything the land pays.
        int Tithed(int rents)=>Stands(Law.Tithe)?rents/4:0;
        int Lawful(int site)=>(Stands(Law.Justice)?10:0)-(Stands(Law.Levy)?8:0)-(Stands(Law.Tithe)?6:0)-(Stands(Law.Muster)?6:0)+(Stands(Law.Rights) && Foreign(site)?12:0);
        public int WardenCost=>Ruler && Stands(Law.Wardens)?WardenPay:0;
        bool Warded(Vector2 at)=>Stands(Law.Wardens) && places[Closest(at)].owner==side;

        void Justice()
        {
            for(int i=0;i<Sites && day%4==0;i++)
            {
                if(places[i].owner!=side) continue;
                if(Stands(Law.Justice)) Favor(i,1);
                if(Stands(Law.Levy)) Favor(i,-1);
            }
            foreach(var l in lords)
            {
                if(l.house!=side || l.held>0) continue;
                if(Stands(Law.Tithe) && day%12==0) l.favor--;
                if(Stands(Law.Council) && day%6==0 && l.favor<25) l.favor++;
            }
        }
        void Lawbook()
        {
            if(!Enum.IsDefined(typeof(Law),law)) law=Law.None;
            if(law!=Law.None) laws|=1<<(int)law;
            law=Law.None;laws&=(1<<LawCount+1)-2;
        }
    }

    public sealed partial class BattleHud
    {
        void LawPage()
        {
            var w=World;
            Overlay=true;land=null;
            var r=Page("Laws",Middle,0,0,1100,650);
            Button(r,"Back",Top,-461,-49,130,WorldPage);
            Write(r,-48,"THE LAWS OF YOUR LANDS",28,Accent);
            Write(r,-88,w.day<w.lawDay?$"The council will not change the law again before day {w.lawDay}.":w.Ruler?"You can decide alone. Lords who dislike it will remember.":"Put a law to the vote on the page for envoys.",15,Quiet);
            void Do(Action act){act();battle.SaveWorld();LawPage();}
            for(int i=1;i<=Marches.LawCount;i++)
            {
                var l=(Law)i;
                bool on=w.Stands(l);
                var row=Box(r,Top,0,-128-(i-1)*50,1020,46,on?"24434F":"1A3540");
                Label(row,Middle,-390,0,210,40,18,on?Accent:Cream,TextAnchor.MiddleLeft).text=Marches.LawName(l);
                Label(row,Middle,-20,0,500,40,16,Quiet,TextAnchor.MiddleLeft).text=Marches.LawUse(l);
                if(w.Ruler) Slim(Button(row,on?"End this law":"Make it law",Middle,400,0,200,()=>Do(()=>w.Decree(l)),on),40);
                else Label(row,Middle,400,0,200,40,16,on?Accent:Quiet).text=on?"In force":"Not in force";
            }
            Report(r,-612);
        }
    }
}
