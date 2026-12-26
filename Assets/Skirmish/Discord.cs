using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Intrigue { None, Feud, Revolt, War }

    [Serializable]
    public sealed class HousePlot
    {
        public Intrigue kind;
        public House house;
        public int a,b,odds,ends;
        public int Price=>kind==Intrigue.War?180:kind==Intrigue.Feud?90:70;
        public string Title=>kind switch {
            Intrigue.Feud=>"Divide rival lords",Intrigue.Revolt=>"Stir up a settlement",_=>"Break a truce"
        };
    }

    public sealed partial class Marches
    {
        public HousePlot discord;
        public int intrigueAfter;
        public bool Plotting=>discord!=null && discord.kind!=Intrigue.None;

        bool Eligible(HousePlot d)
        {
            if(d==null || (uint)d.house>=3 || d.house==side || Gone(d.house))return false;
            if(d.kind==Intrigue.War)
            {
                var other=(House)d.b;
                return (uint)d.b<3 && other!=side && d.house!=other && !Gone(other) && !AtWar(d.house,other);
            }
            if(!Hostile(d.house))return false;
            if(d.kind==Intrigue.Revolt)return (uint)d.a<Sites && places[d.a].owner==d.house &&
                Foreign(d.a) && loyal[d.a]<45 && !Burned(d.a);
            bool Ready(int i)=>(uint)i<lords.Length && !lords[i].gone && lords[i].house==d.house &&
                lords[i].held==0 && lords[i].men>=6 && FightOf(i)==null;
            return d.kind==Intrigue.Feud && d.a!=d.b && Ready(d.a) && Ready(d.b) && Foes(d.a,d.b);
        }

        public List<HousePlot> Targets(Intrigue kind)
        {
            var list=new List<HousePlot>();
            void Offer(HousePlot d)
            {
                if(!Eligible(d))return;
                int baseChance=kind switch {
                    Intrigue.Feud=>43-Between(d.a,d.b)/2,
                    Intrigue.Revolt=>78-loyal[d.a],
                    _=>37
                };
                d.odds=Mathf.Clamp(baseChance+Skill(7)*3+Skill(5)*2,10,85);
                list.Add(d);
            }
            if(kind==Intrigue.Feud)
            {
                foreach(var t in bonds)
                    if((uint)t.a<lords.Length && !lords[t.a].gone)
                        Offer(new HousePlot{kind=kind,house=lords[t.a].house,a=t.a,b=t.b});
            }
            else if(kind==Intrigue.Revolt)
                for(int i=0;i<Sites;i++)Offer(new HousePlot{kind=kind,house=places[i].owner,a=i});
            else if(kind==Intrigue.War)
                for(int i=0;i<3;i++)for(int j=i+1;j<3;j++)Offer(new HousePlot{kind=kind,house=(House)i,b=j});
            return list;
        }
        public string Subject(HousePlot d)
        {
            if(!Eligible(d))return "Target lost";
            return d.kind switch {
                Intrigue.Feud=>lords[d.a].name+"   /   "+lords[d.b].name,
                Intrigue.Revolt=>places[d.a].name+"   /   House "+d.house,
                _=>"House "+d.house+"   /   House "+(House)d.b
            };
        }
        public void Sow(HousePlot choice)
        {
            if(Plotting || intrigueAfter>day || !Eligible(choice))return;
            var option=Targets(choice.kind).Find(d=>d.house==choice.house && d.a==choice.a && d.b==choice.b);
            if(option==null || !Pay(option.Price))return;
            discord=option;discord.ends=day+3;
            message="Expect word on day "+discord.ends;
        }
        void ResolveDiscord()
        {
            if(!Plotting || day<discord.ends)return;
            var d=discord;
            discord=null;intrigueAfter=day+6;
            if(!Eligible(d)){Tell("The plot lost its target.");return;}
            string who=Subject(d);
            if(Chance(6820+(int)d.kind*150+d.a*11+d.b)>=d.odds)
            {
                Honor(-4);Regard(d.house,-10);
                if(d.kind==Intrigue.War)Regard((House)d.b,-10);
                Tell(who+"   /   Plot exposed   /   -10 regard   /   -4 honor");
                return;
            }
            if(d.kind==Intrigue.Feud)
            {
                Strain(d.a,d.b,-12);
                Brawled(d.a,d.b,true);
                Tell(who+"   /   The rivals came to blows.");
            }
            else if(d.kind==Intrigue.Revolt)
            {
                loyal[d.a]=Mathf.Max(0,loyal[d.a]-24);
                Tell(who+"   /   Unrest spreads.");
            }
            else
            {
                pacts[(int)d.house+d.b-1]=day;
                Tell(who+"   /   The truce is broken.");
            }
        }
        void RestoreDiscord()
        {
            intrigueAfter=Mathf.Clamp(intrigueAfter,0,day+6);
            if(!Plotting || (uint)discord.kind>3 || discord.ends<day || discord.ends>day+3 ||
                discord.odds is <10 or >85)discord=null;
        }
    }

    public sealed partial class BattleHud
    {
        void DiscordPage()=>Plots(new int[3]);
        void Plots(int[] index)
        {
            var w=World;
            var p=Page("Intrigue",Middle,0,0,1040,594);
            Overlay=true;land=null;
            Button(p,"Back",Top,-426,-48,142,WorldPage);
            Write(p,-48,"SOW DISCORD",28,Accent);
            Write(p,-94,w.Plotting?w.discord.Title+"   /   "+w.Subject(w.discord)+"   /   Expect word on day "+w.discord.ends:
                w.day<w.intrigueAfter?"Available on day "+w.intrigueAfter:w.crowns+" crowns   /   3 days",18);
            for(int i=0;i<3;i++)
            {
                int row=i;
                var kind=(Intrigue)(1+i);
                var choices=w.Targets(kind);
                var choice=choices.Count==0?null:choices[index[i]%choices.Count];
                var r=Box(p,Top,0,-173-112*i,952,100,"1A3540");
                Label(r,Middle,-280,20,368,36,19,Accent).text=new HousePlot{kind=kind}.Title;
                Label(r,Middle,-280,-20,368,38,17,Cream).text=choice!=null?w.Subject(choice):kind switch {
                    Intrigue.Feud=>"No rival pair in a hostile house",
                    Intrigue.Revolt=>"No restless conquered settlement",
                    _=>"No truce between other houses"
                };
                if(choice==null)continue;
                if(choices.Count>1)Button(r,"More   /   "+(index[i]%choices.Count+1)+" of "+choices.Count,Middle,5,0,161,()=>{index[row]++;Plots(index);});
                Label(r,Middle,279,25,332,30,17,Quiet).text=choice.odds+"% to succeed";
                if(!w.Plotting && w.day>=w.intrigueAfter)
                    Slim(Button(r,"Start plot   /   "+choice.Price+" crowns",Middle,279,-16,298,()=>{w.Sow(choice);battle.SaveWorld();Plots(index);},true),46);
            }
            Wrap(p,-489,"Discovery costs ten regard and four honor. Wait six days after each plot.",16,Quiet,918,42);
            Report(p,-549);
        }
    }
}
