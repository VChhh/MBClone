using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // What two lords think of each other: above zero for friends, below for rivals.
    [Serializable]
    public sealed class Bond
    {
        public int a, b, worth;
        public Bond(){}
        public Bond(int a,int b,int worth){this.a=a;this.b=b;this.worth=worth;}
    }

    // Lords have friends and rivals of their own. They quarrel over land, and ask the captain whose side to take.
    public sealed partial class Marches
    {
        public const int Dear=20, QuarrelDays=8, Breaking=-60;
        public List<Bond> bonds=new();
        // A quarrel in the player's own house: two lords, plus one each, the land it is about, and when it comes to a head.
        public int quarrelA, quarrelB, quarrelOver, quarrelEnds;
        public bool Quarreling=>quarrelA>0;

        public int Between(int a,int b)
        {
            foreach(var t in bonds) if(t.a==a && t.b==b || t.a==b && t.b==a) return t.worth;
            return 0;
        }
        public bool Chums(int a,int b)=>Between(a,b)>=Dear;
        public bool Foes(int a,int b)=>Between(a,b)<=-Dear;
        void Strain(int a,int b,int by)
        {
            if(a==b) return;
            var t=bonds.Find(t=>t.a==a && t.b==b || t.a==b && t.b==a);
            if(t==null) bonds.Add(t=new Bond(a,b,0));
            t.worth=Mathf.Clamp(t.worth+by,-100,100);
        }
        // Each house has two friendships and two old grudges, and some friendships reach across the borders.
        void Acquaint()
        {
            bonds.Clear();
            var luck=new System.Random(fate*7331+17);
            for(int h=0;h<3;h++)
            {
                var of=new List<int>();
                for(int i=0;i<lords.Length;i++) if(i/3%3==h && i<18) of.Add(i);
                for(int i=of.Count-1;i>0;i--){int k=luck.Next(i+1);(of[i],of[k])=(of[k],of[i]);}
                for(int k=0;k+1<of.Count;k+=2) bonds.Add(new Bond(of[k],of[k+1],k<4?25+luck.Next(20):-25-luck.Next(15)));
                if(of.Count>3) bonds.Add(new Bond(of[0],of[3],-25-luck.Next(15)));
                int away=(h+1)%3*3+luck.Next(3);
                if(of.Count>2 && Between(of[2],away)==0) bonds.Add(new Bond(of[2],away,22+luck.Next(12)));
            }
        }
        public IEnumerable<int> Near(int lord,bool friends)
        {
            foreach(var t in bonds)
                if((t.a==lord || t.b==lord) && (friends?t.worth>=Dear:t.worth<=-Dear)) yield return t.a==lord?t.b:t.a;
        }

        // What is done to one lord pleases the friends and annoys the rivals.
        void Echo(int lord,int favor)
        {
            int part=favor/4;
            if(part==0) part=Math.Sign(favor);
            foreach(int i in Near(lord,true)) lords[i].favor+=part;
            foreach(int i in Near(lord,false)) lords[i].favor-=part;
        }
        // A lord comes over more easily to a friend, and not at all gladly to a rival.
        int Kinship(int lord)
        {
            int n=0;
            foreach(int i in Near(lord,true)) if(lords[i].house==side && lords[i].held==0) n+=6;
            foreach(int i in Near(lord,false)) if(lords[i].house==side && lords[i].held==0) n-=6;
            return Mathf.Clamp(n,-12,12);
        }

        void Society()
        {
            if(Quarreling)
            {
                int a=quarrelA-1,b=quarrelB-1;
                if(lords[a].house!=side || lords[b].house!=side || lords[a].held>0 || lords[b].held>0 || unsworn) quarrelA=quarrelB=0;
                else if(day>=quarrelEnds) Brawled(a,b);
            }
            if(day%5!=0) return;
            // Shared campaigns make friends, and time wears down what is left.
            foreach(var t in bonds)
            {
                var a=lords[t.a];var b=lords[t.b];
                if(a.house!=b.house) t.worth-=Math.Sign(t.worth);
                else if(a.under>0 && a.under==b.under) t.worth=Mathf.Min(100,t.worth+2);
            }
            if(day<10) return;
            for(int k=0;k<4;k++)
            {
                var h=(House)((day/5+k)%4);
                bool own=h==side && !unsworn;
                if(own && Quarreling || h==House.Free && !own || Fortune(1900+k,100)>=(own?22:12)) continue;
                var pairs=bonds.FindAll(t=>t.worth<=-Dear && lords[t.a].house==h && lords[t.b].house==h && lords[t.a].held==0 && lords[t.b].held==0 && t.a!=spouse && t.b!=spouse);
                if(pairs.Count==0) continue;
                var row=pairs[Fortune(1910+k,pairs.Count)];
                int over=Disputed(h,row.a);
                if(over<0) continue;
                if(own)
                {
                    quarrelA=row.a+1;quarrelB=row.b+1;quarrelOver=over;quarrelEnds=day+QuarrelDays;
                    message=$"{lords[row.a].name} and {lords[row.b].name} are quarrelling over {places[over].name}. Speak with one of them before day {quarrelEnds}.";
                    Tell(message);
                }
                else {Strain(row.a,row.b,-8);Sever(row.a,row.b);}
                break;
            }
        }
        int Disputed(House h,int near)
        {
            for(int k=0;k<Sites;k++)
            {
                int s=(near*5+day+k)%Sites;
                if(places[s].owner==h && !Capital(s)) return s;
            }
            return -1;
        }
        // Nobody spoke up in time.
        void Brawled(int a,int b,bool abroad=false)
        {
            if(!abroad)quarrelA=quarrelB=0;
            Strain(a,b,-15);
            if(Sever(a,b)) return;
            // They fought it out between their own men.
            int loser=Fortune(1930,2)==0?a:b;
            lords[loser].men=Mathf.Max(3,lords[loser].men/2);
            if(!abroad)Tell($"{lords[a].name} and {lords[b].name} came to blows over {places[quarrelOver].name}. {lords[loser].name} lost half the men.");
        }
        // When two of them cannot share a house any longer, the one with less to lose leaves it.
        bool Sever(int a,int b)
        {
            if(Between(a,b)>Breaking) return false;
            int leaver=lords[a].men<lords[b].men?a:b,rest=0;
            var l=lords[leaver];
            foreach(var o in lords) if(o.house==l.house && !o.gone) rest++;
            if(rest<4 || FightOf(leaver)!=null || Array.IndexOf(grant,leaver)>=0) return false;
            // Whoever needs lords most makes the best offer.
            var old=l.house;
            int Need(House h)=>LandsOf(h)+3*Array.FindAll(lords,o=>o.house==h && !o.gone).Length;
            foreach(var h in Great3) if(h!=old && !Gone(h) && (l.house==old || Need(h)<Need(l.house))) l.house=h;
            if(l.house==old) return false;
            l.under=l.follow=l.called=0;
            int home=Nearest(l.at,s=>places[s].owner==l.house);
            if(home>=0) l.at=home;
            Tell($"{l.name} left House {old} after a quarrel with {lords[leaver==a?b:a].name}, and serves House {l.house} now.");
            return true;
        }

        // The conversation about a quarrel, with one of the two.
        void Mediate(int lord,Speech s)
        {
            if(!Quarreling || lord!=quarrelA-1 && lord!=quarrelB-1) return;
            int other=lord==quarrelA-1?quarrelB-1:quarrelA-1;
            var l=lords[lord];var o=lords[other];
            string land=places[quarrelOver].name;
            s.Line=$"{land} should have been mine. {o.name} knows it, and says otherwise in every hall. What do you say?";
            s.Add($"You are right about {land}.",()=>
            {
                quarrelA=quarrelB=0;Strain(lord,other,-10);
                int was=o.favor;l.favor+=10;Echo(lord,4);o.favor=was-10;
                message=$"I will not forget that. {o.name} will not either.   +10 favor, -10 with {o.name}";
                Tell($"You took {l.name}'s side against {o.name}.");
            });
            int skill=craft[0]*8+honor/3+(Ruler?20:0)+Mathf.Clamp(l.favor+o.favor,-20,30)/2;
            s.Add($"Share the harvest, and shake hands.   /   {Mathf.Clamp(30+skill,5,95)}%",()=>
            {
                quarrelA=quarrelB=0;
                if(Chance(1950)<Mathf.Clamp(30+skill,5,95))
                {
                    Strain(lord,other,30);l.favor+=4;o.favor+=4;Honor(1);Recognize(2);renown++;
                    message="Half the harvest, and no more songs about my mother. Agreed.   +4 favor with both";
                    Tell($"You made peace between {l.name} and {o.name}.");
                    return;
                }
                Strain(lord,other,-5);l.favor-=3;o.favor-=3;
                message="You have not understood a word of this.   -3 favor with both";
            });
            s.Add("That is between the two of you.",()=>{quarrelEnds=Mathf.Min(quarrelEnds,day+1);l.favor--;message="Then we will settle it ourselves.";});
        }

        bool Acquainted()
        {
            bonds??=new();
            bonds.RemoveAll(t=>t==null || (uint)t.a>=lords.Length || (uint)t.b>=lords.Length || t.a==t.b);
            foreach(var t in bonds) t.worth=Mathf.Clamp(t.worth,-100,100);
            // Campaigns from before lords had opinions of each other.
            if(bonds.Count==0) Acquaint();
            if(quarrelA<=0 || quarrelB<=0 || quarrelA>lords.Length || quarrelB>lords.Length || quarrelA==quarrelB || (uint)quarrelOver>=Sites) quarrelA=quarrelB=0;
            return true;
        }
    }
}
