using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public const int FinalPurse=240;
        static readonly string[] entrants={"The Red Hart","Grey Heron","Oak Shield","The Kestrel","Winter Rose"};
        public int circuit,finalsWon,finalsLost;
        public bool finalPlayed,finalWon;
        // Best finish per entrant and town. The captain is entry zero.
        public int[] results=new int[6*Sites];
        [NonSerialized] bool inFinal;

        public void NewSeason()
        {
            int now=(day-1)/SeasonDays;
            if(now==circuit && results?.Length==6*Sites)return;
            circuit=now;results=new int[6*Sites];
            finalPlayed=finalWon=inFinal=false;
        }

        public int Points(int who)
        {
            int sum=0;
            for(int i=0;i<Sites;i++)sum+=results[who*Sites+i];
            return sum;
        }
        public int TownsScored
        {
            get{int n=0;for(int i=0;i<Sites;i++)if(results[i]>0)n++;return n;}
        }
        public string Entrant(int who)=>who==0?captain:entrants[who-1];
        public int[] Standings()
        {
            NewSeason();
            int[] ids={0,1,2,3,4,5};
            Array.Sort(ids,(a,b)=>Points(a)!=Points(b)?Points(b).CompareTo(Points(a)):a.CompareTo(b));
            return ids;
        }

        // Winners of the strongest records face the captain last in the final.
        int Opponent(int round)
        {
            if(!inFinal)return 1+(here+circuit+round)%entrants.Length;
            var ranked=Array.FindAll(Standings(),i=>i!=0);
            return ranked[2-round];
        }
        public string ChallengerName(int round)=>Entrant(Opponent(round));
        public bool CanEnterFinal
        {
            get
            {
                NewSeason();
                return !Barred && !afield && !concealed && Welcome && Site.type==SiteType.Town &&
                    !finalPlayed && TownsScored>=2 && Points(0)>=4 && Array.IndexOf(Standings(),0)<4;
            }
        }

        void ScoreTown(int rounds)
        {
            NewSeason();
            results[here]=Mathf.Max(results[here],Mathf.Clamp(rounds,0,3));
            for(int i=0;i<3;i++)
            {
                int place=Opponent(i)*Sites+here;
                // A rival knocked out in round i finishes with i wins.
                int wins=i<rounds?i:i==rounds?3:2;
                results[place]=Mathf.Max(results[place],wins);
            }
        }

        void FinalResult(bool won)
        {
            if(!inFinal || finalPlayed)return;
            inFinal=false;finalPlayed=true;finalWon=won;
            if(won)
            {
                finalsWon++;crowns+=FinalPurse;renown+=12;Gain(90);
                Favor(here,8);
            }
            else finalsLost++;
            Advance();
            if(!Barred)message=won?"Season champion   /   +240 crowns   /   +12 renown":"The championship slipped away.";
        }
    }

    public sealed partial class Skirmish
    {
        void NameContender(Fighter u)
        {
            if(!OnExpedition || operation is not (Operation.Bout or Operation.Final))return;
            u.Title=World.ChallengerName(Wave-1);
            if(operation==Operation.Final)u.Train(28);
        }
    }

    public sealed partial class BattleHud
    {
        void ChampionshipPage()
        {
            var w=World;
            var r=Book("Championship");
            var order=w.Standings();
            Write(r,-164,$"{w.Time}   /   Ends on day {(w.circuit+1)*Marches.SeasonDays}   /   Towns {w.TownsScored}   /   Titles {w.finalsWon}",18,Accent);
            for(int i=0;i<order.Length;i++)
            {
                int who=order[i];
                var card=Box(r,Top,-262,-231-i*59,510,51,who==0?"365451":"1C3944");
                Label(card,Middle,-54,0,354,46,18,Cream,TextAnchor.MiddleLeft).text=$"{i+1}   /   {w.Entrant(who)}";
                Label(card,Middle,172,0,144,46,18,Accent).text=$"Points {w.Points(who)}";
            }
            Label(r,Top,268,-323,450,224,19,Cream).text="Win rounds in two towns. Your best finish in each town counts. Reach four points and place in the top four to face three rivals in a friendly town.\n\nOne final each season. The champion wins 240 crowns and 12 renown.";
            if(w.CanEnterFinal)Button(r,"Enter the final",Top,268,-502,383,()=>battle.Depart(Operation.Final),true);
            else Label(r,Top,268,-502,405,70,18,Accent).text=w.finalPlayed?w.finalWon?"Season champion":"Eliminated":"Final unavailable";
        }
    }
}
