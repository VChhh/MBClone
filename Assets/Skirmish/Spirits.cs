using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // What the soldiers think of the company. Morale moves a little every day towards a level that has reasons.
    public sealed partial class Marches
    {
        // How the last battles went, and pay that came late. Both are forgotten in time.
        public int glow, arrears;
        const int Ordinary=70, Cooling=3;

        public List<(string text,int value)> Reasons()
        {
            var list=new List<(string text,int value)>{("An ordinary company",Ordinary)};
            void Add(string text,int value){if(value!=0) list.Add((text,value));}
            Add("Your leadership",Mathf.Min(24,craft[0]*3));
            Add("Your good name",Mathf.Min(10,renown/20));
            if(Food<Rations) Add("Not enough to eat",-30); else Add("Different kinds of food",Variety*3);
            Add("A large company",-Mathf.Max(0,(Size-16)/3));
            Add(glow>0?"Recent victories":"Recent defeats",glow);
            Add("Late pay",-arrears);
            if(camp>=0) Add("A long siege",-Mathf.Min(10,campDays));
            if(afield || camp>=0) Add("Winter in the open",Time==Season.Winter?-6:0);
            else Add("Beds and hot food",Site.type==SiteType.Town && Welcome?4:0);
            return list;
        }
        // Where morale is heading.
        public int Spirit
        {
            get
            {
                int n=0;
                foreach(var (_,value) in Reasons()) n+=value;
                return Mathf.Clamp(n,0,100);
            }
        }
        void Hearten(bool fed)
        {
            int aim=Spirit;
            if(!fed) morale-=12;
            else if(morale<aim) morale=Mathf.Min(aim,morale+4+craft[0]+Variety);
            else morale=Mathf.Max(aim,morale-Cooling);
            morale=Mathf.Clamp(morale,0,100);
            glow-=System.Math.Sign(glow);
            arrears=Mathf.Max(0,arrears-2);
        }
        void Remember(bool won)=>glow=Mathf.Clamp(glow+(won?6:-10),-24,18);

        // What the company earns and spends on an ordinary day.
        public List<(string text,int value)> Accounts()
        {
            var list=new List<(string text,int value)>();
            void Add(string text,int value){if(value!=0) list.Add((text,value));}
            int land=0,shop=0;
            for(int i=0;i<Sites;i++){land+=Wanted(side)?0:Yield(i);shop+=Takings(i);}
            Add("Your land",land);
            Add("The tithe",Tithed(land));
            Add("Workshops",shop);
            Add("Your contract",Hired?hirePay:0);
            Add("Trade pacts",Tolls);
            Add("Tribute",Tribute);
            Add("Road wardens",-WardenCost);
            int elsewhere=Mathf.Min(Wages,PayAbroad);
            Add("Pay for the company",elsewhere-Wages);
            Add("Pay for soldiers elsewhere",-elsewhere);
            return list;
        }

        bool Minded()
        {
            glow=Mathf.Clamp(glow,-24,18);arrears=Mathf.Clamp(arrears,0,30);
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        // Two lists that explain two numbers: morale, and the crowns of an ordinary day.
        void StatePage()
        {
            var w=World;
            Overlay=true;land=null;
            var r=Page("State of the company",Middle,0,0,1100,640);
            Button(r,"Back",Top,-461,-49,130,WorldPage);
            Write(r,-48,"THE STATE OF THE COMPANY",28,Accent);
            void List(float x,string title,List<(string text,int value)> lines,string sum,int total,string note)
            {
                var box=Box(r,Top,x,-320,510,440,"1A3540");
                Write(box,-28,title,20,Accent);
                float step=Mathf.Min(38,300f/Mathf.Max(1,lines.Count)),y=-70;
                foreach(var (text,value) in lines)
                {
                    Label(box,Top,-70,y,320,step-2,17,Quiet,TextAnchor.MiddleLeft).text=text;
                    Label(box,Top,185,y,90,step-2,18,value<0?"E0A08A":Cream,TextAnchor.MiddleRight).text=(value>0?"+":"")+value;
                    y-=step;
                }
                Box(box,Top,0,-376,450,2,"365661");
                Label(box,Top,-70,-396,320,32,18,Cream,TextAnchor.MiddleLeft).text=sum;
                Label(box,Top,185,-396,90,32,20,Accent,TextAnchor.MiddleRight).text=total.ToString();
                Wrap(box,-424,note,14,Quiet,480,24);
            }
            int day=0;
            var accounts=w.Accounts();
            foreach(var (_,value) in accounts) day+=value;
            List(-268,$"Morale   /   {w.morale}",w.Reasons(),"Morale is heading for",w.Spirit,"Drinks, feasts and victories lift it at once.");
            int food=w.Rations<1?99:w.Food/w.Rations;
            List(268,$"Money   /   {w.crowns} crowns",accounts,"Crowns a day",day,
                day<0?$"The crowns last for {w.crowns/-day} days, and the food for {food}.":$"The food lasts for {food} days.");
            Write(r,-566,$"{w.Time}   /   {Marches.SeasonUse(w.Time)}   /   The next season begins in {Marches.SeasonDays-(w.day-1)%Marches.SeasonDays} days.",16,Cream);
            Write(r,-600,$"Honor {w.honor}   /   {Marches.HonorOf(w.honor)}"+(w.Crowned?$"   /   Right to rule {w.right}   /   {Marches.RightOf(w.right)}":""),16,Quiet);
        }
    }
}
