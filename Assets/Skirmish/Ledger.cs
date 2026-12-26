using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // What the company has done so far.
    [Serializable]
    public sealed class Tally
    {
        public int won, lost, fled, downed, buried, conquered, captured, champion, bouts, work;
        public int outnumbered,trained,tenure;
    }

    // The campaign's record, books, and bouts in the practice yard.
    public sealed partial class Marches
    {
        public Tally tally=new();

        // Books. Each one teaches a skill once, a few pages every evening.
        public const int BookPrice=160, BookDays=10;
        public static readonly string[] Books={"The Weight of the Blade","Forty Ways to Aim","The Quiet Flame","Horses and Their Opinions",
            "Speeches That Were Short","The Honest Scale","Needle and Thread","Roads Nobody Drew"};
        public int library, studied, reading=-1, leafed;
        public bool Owns(int book)=>(library>>book&1)!=0;
        public bool Knows(int book)=>(studied>>book&1)!=0;
        // Two titles a town, and others after twelve days.
        public bool OnShelf(int book)
        {
            if(afield || Site.type!=SiteType.Town || !Welcome) return false;
            int first=(here*3+day/12)%Books.Length;
            return book==first || book==(first+3)%Books.Length;
        }
        public void BuyBook(int book)
        {
            if((uint)book>=Books.Length || Owns(book)) return;
            if(!OnShelf(book)){message="Nobody sells that one here. Try another town.";return;}
            if(!Pay(BookPrice)) return;
            library|=1<<book;
            if(reading<0) Open(book); else message="Bought: "+Books[book]+".";
        }
        public void Open(int book)
        {
            if((uint)book>=Books.Length || !Owns(book) || Knows(book) || reading==book) return;
            reading=book;leafed=0;
            message=$"You started to read. It will take {BookDays} days.";
        }
        void Study()
        {
            if(reading<0 || away || ++leafed<BookDays) return;
            studied|=1<<reading;Raise(reading);
            Tell($"You finished a book.   +1 {Skills[reading]}");
            message=news[0].Substring(news[0].IndexOf("You finished",StringComparison.Ordinal));
            reading=-1;leafed=0;
        }

        // The practice yard: one bout a day in each town, for a little money.
        public int sparDay, sparSite=-1, sparring;
        static readonly int[] sparPay={12,25,45};
        public static int SparPay(int rank)=>sparPay[rank];
        public bool Yard=>!afield && Site.type==SiteType.Town && Welcome && !(sparDay==day && sparSite==here);
        void Sparred(bool won)
        {
            sparDay=day;sparSite=here;
            Gain(won?10+10*sparring:5);
            if(!won){message="You were helped up, and somebody bought you a drink.";return;}
            tally.bouts++;crowns+=sparPay[sparring];
            message=$"The yard cheered.   +{sparPay[sparring]} crowns";
            CheckGoal();
        }

        // Work that takes patience rather than soldiers.
        const int Lessons=3;
        void Teaching()
        {
            if(away || afield) return;
            foreach(var c in contracts)
            {
                if(c.kind!=Errand.Train || c.done || c.target!=here || ++c.item<Lessons) continue;
                c.item=Lessons;c.done=true;
                Site.troops=Mathf.Min(Quarters(here)+8,Site.troops+3);loyal[here]=Mathf.Min(100,loyal[here]+5);
                message="The villagers can hold a line now. Collect your reward.";
            }
        }
        // Coming close enough to count the men on the wall.
        void Spy()
        {
            foreach(var c in contracts)
                if(c.kind==Errand.Scout && !c.done && (Spot-Map[c.target]).sqrMagnitude<60*60)
                {
                    c.done=true;
                    message=$"You counted {Defenders(c.target)} men in {places[c.target].name}. Somebody will pay to know that.";
                }
        }
        // A debtor pays a friend, a famous name, or a larger company.
        void Dun(int lord,Contract c,Speech s)
        {
            var l=lords[lord];
            string creditor=NameOrPlace(c.giver);
            void Paid(string text){c.done=true;message=text;}
            s.Add($"{creditor} would like to be paid back.",()=>
            {
                if(l.favor+renown/4<(NatureOf(lord) switch {Nature.Kind=>4,Nature.Bold=>8,_=>14})){message="So would many people. Come back when I know you better.";return;}
                l.favor-=2;Paid("Fine. Count it, and tell them that I never forgot.");
            });
            s.Add("Pay, or we will talk outside.",()=>
            {
                l.favor-=12;Opinion(Nature.Kind,-1);
                if(Size<=l.men && NatureOf(lord)!=Nature.Kind){message="With that company? Good day to you.";return;}
                Paid("There. Take it, and do not come back.");
            });
        }

        bool Recorded()
        {
            if(!RollValid())return false;
            NewSeason();
            tally??=new();
            tally.won=Mathf.Max(tally.won,wins);
            RestoreGoals();
            library&=255;studied&=library;
            if(reading>=Books.Length || reading>=0 && (!Owns(reading) || Knows(reading))) reading=-1;
            leafed=Mathf.Clamp(leafed,0,BookDays);sparring=Mathf.Clamp(sparring,0,2);
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        void RecordPage()
        {
            var w=World;var t=w.tally;
            Overlay=true;
            var r=Page("Record",Middle,0,0,1000,600);
            Button(r,"Back",Top,-410,-49,130,WorldPage);
            Write(r,-48,"THE RECORD OF THE COMPANY",28,Accent);
            int n=0;
            void Line(string label,int value)
            {
                float x=n%2==0?-240:240,y=-120-n++/2*56;
                var row=Box(r,Top,x,y,460,48,"1C3944");
                Label(row,Middle,-60,0,310,40,17,Quiet,TextAnchor.MiddleLeft).text=label;
                Label(row,Middle,150,0,130,40,20,Cream,TextAnchor.MiddleRight).text=value.ToString();
            }
            Line("Days on the road",w.day);
            Line("Renown",w.renown);
            Line("Battles won",t.won);
            Line("Battles lost",t.lost);
            Line("Fights broken off",t.fled);
            Line("Enemies you struck down yourself",t.downed);
            Line("Soldiers buried",t.buried);
            Line("Settlements taken",t.conquered);
            Line("Lords captured",t.captured);
            Line("Tournaments won",t.champion);
            Line("Practice bouts won",t.bouts);
            Line("Contracts fulfilled",t.work);
            if(!battle.InTown)Button(r,"Ambitions",Top,0,-551,315,AmbitionPage,w.ambition!=Ambition.None);
            Write(r,-500,"Somebody has to write it down. Most of it is true.",16,Quiet);
        }

        void BooksPage()
        {
            var w=World;
            Overlay=true;
            var r=Page("Books",Middle,0,0,1000,640);
            Button(r,"Back",Top,-410,-49,130,WorldPage);
            Write(r,-48,"BOOKS",28,Accent);
            for(int i=0;i<Marches.Books.Length;i++)
            {
                int book=i;
                var row=Box(r,Top,0,-112-i*54,900,48,"1C3944");
                Label(row,Middle,-250,0,370,40,18,Cream,TextAnchor.MiddleLeft).text=Marches.Books[i];
                Label(row,Middle,60,0,220,40,16,Quiet).text="+1 "+Marches.Skills[i];
                string state=w.Knows(i)?"Read":w.reading==i?$"Reading   /   {w.leafed} of {Marches.BookDays} days":w.Owns(i)?"Read this":w.OnShelf(i)?$"Buy   {Marches.BookPrice}":"Not sold here";
                bool can=!w.Knows(i) && w.reading!=i && (w.Owns(i) || w.OnShelf(i));
                if(can) Slim(Button(row,state,Middle,300,0,270,()=>{if(w.Owns(book)) w.Open(book); else w.BuyBook(book);battle.SaveWorld();BooksPage();},true),40);
                else Label(row,Middle,300,0,270,40,16,w.reading==i?Accent:Quiet).text=state;
            }
            Write(r,-560,"Towns sell two books at a time, and others after twelve days. You read a little every evening.",16,Quiet);
            Write(r,-600,w.message,17,Cream);
        }
    }
}
