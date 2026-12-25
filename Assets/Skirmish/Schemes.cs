using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Scheme { Bribe, Poison, Undermine }

    // Other ways into a town: a guard who likes silver, a well, and a tunnel under the old wall.
    // They are decided in the siege camp. A scheme that fails puts the garrison on its guard.
    public sealed partial class Marches
    {
        // The last day a bribed guard leaves the small gate open, the days of digging left, and the day the garrison calms down.
        public int door, tunnel, wary;
        public const int WaryDays=3;

        public bool DoorOpen=>Besieging && door>=day;
        public int SchemeCost(Scheme s)=>s switch {Scheme.Bribe=>60+Site.troops*6,Scheme.Poison=>40,_=>2};
        public int SchemeChance(Scheme s)=>s switch {
            Scheme.Bribe=>Mathf.Clamp(30+craft[1]*6+(loyal[here]<45?15:0)-(Site.type==SiteType.Keep?10:0),5,90),
            Scheme.Poison=>Mathf.Clamp(35+craft[2]*6+Helps(Office.Surgeon)*6,5,90),
            _=>Mathf.RoundToInt(100*Mathf.Pow(Firm/100f,tunnel>0?tunnel:DigDays))};
        // How many days a tunnel takes, and the chance that it holds for one more day.
        int DigDays=>Mathf.Max(2,4-(Helps(Office.Engineer)+1)/2);
        int Firm=>Mathf.Min(98,90+2*Helps(Office.Engineer));
        public string Unready(Scheme s)
        {
            if(!Besieging || afield) return "Lay siege first.";
            if(Barred) return "Deal with the attackers first.";
            if(day<wary) return $"The guards are watching. Wait until day {wary}.";
            if(s==Scheme.Bribe && DoorOpen) return "The small gate is open already.";
            if(s==Scheme.Poison && Site.troops<=4) return "There are too few of them left for that.";
            if(s!=Scheme.Undermine) return null;
            return WallWear>=100?"The old wall is down already.":tunnel>0?$"The miners need {tunnel} more days.":null;
        }
        public void Plot(Scheme s)
        {
            var why=Unready(s);
            if(why!=null){message=why;return;}
            if(s==Scheme.Undermine)
            {
                int wood=(int)TradeGood.Timber;
                if(cargo[wood]<SchemeCost(s)){message=$"That needs {SchemeCost(s)} loads of timber. You hold {cargo[wood]}.";return;}
                cargo[wood]-=SchemeCost(s);tunnel=DigDays;
                message=$"The miners began to dig behind a screen of brushwood. It takes {tunnel} days.";
                return;
            }
            if(!Pay(SchemeCost(s))) return;
            bool works=Chance(1300+(int)s)<SchemeChance(s);
            if(!works) wary=day+WaryDays;
            if(s==Scheme.Bribe)
            {
                Honor(-1);Exercise(5,works?20:8);
                if(works){door=day+1;message="A guard took the purse. The small gate stays open tonight and tomorrow night.";}
                else message="The guard took the purse and called the captain. They are watching every gate now.";
                return;
            }
            Honor(works?-8:-4);Opinion(Nature.Kind,-4);Regard(Site.owner,-6);Favor(here,-15);
            if(works)
            {
                int dead=Mathf.Max(2,Site.troops/3);
                Site.troops=Mathf.Max(2,Site.troops-dead);loyal[here]=Mathf.Max(0,loyal[here]-20);
                message=$"{dead} of the garrison cannot stand. Neither can some who never carried a spear.   -8 honor";
                Tell("Somebody poisoned the well of "+Site.name+". Everybody knows who.");
            }
            else message="They caught your man at the well, and showed him from the wall.   -4 honor";
        }
        void Dig()
        {
            if(tunnel<=0) return;
            if(Chance(1320)>=Firm)
            {
                tunnel=0;wary=day+WaryDays;Desert();
                message="The tunnel fell in. A soldier is dead, and they know where you dug.";
                return;
            }
            if(--tunnel>0) return;
            battered=100;message="The miners burned the props, and the old wall sank into the hole. The way in is open.";
        }
        void Unplot(){door=0;tunnel=0;}
        bool Plotted(){tunnel=Mathf.Clamp(tunnel,0,6);door=Mathf.Clamp(door,0,day+2);wary=Mathf.Clamp(wary,0,day+WaryDays);if(camp<0) Unplot();return true;}
    }

    public sealed partial class BattleHud
    {
        void SchemePage()
        {
            var w=World;
            Overlay=true;land=null;
            var r=Page("Other ways in",Middle,0,0,1000,560);
            Button(r,"Back",Top,-411,-49,130,WorldPage);
            Write(r,-48,"OTHER WAYS INTO "+w.Site.name.ToUpperInvariant(),28,Accent);
            Write(r,-88,$"{w.Defenders(w.here)} defenders   /   {w.crowns} crowns   /   {w.cargo[3]} timber   /   Honor {w.honor}",16,Quiet);
            void Do(Action act){act();battle.SaveWorld();SchemePage();}
            void Way(int row,Scheme s,string title,string about,string cost)
            {
                var box=Box(r,Top,0,-158-row*106,920,98,"1A3540");
                Label(box,Middle,-170,28,540,32,20,Accent,TextAnchor.MiddleLeft).text=title;
                var t=Wrap(box,-66,about,15,Quiet,540,48);
                t.rectTransform.anchoredPosition=new(-170,-66);t.alignment=TextAnchor.MiddleLeft;
                var why=w.Unready(s);
                Label(box,Middle,290,28,310,30,15,why==null?Cream:Danger).text=why??$"{w.SchemeChance(s)}% to succeed";
                Slim(Button(box,cost,Middle,290,-16,300,()=>Do(()=>w.Plot(s)),why==null),46);
            }
            Way(0,Scheme.Bribe,"Bribe a guard","The small gate stays open for two nights. You storm in the dark, and a fifth of them sleep. Trade helps, and so do unhappy people.",$"Send a purse   /   {w.SchemeCost(Scheme.Bribe)}");
            Way(1,Scheme.Poison,"Poison the well","A third of the garrison falls ill. It costs honor, and nobody here will forget it. Surgery helps.",$"Send somebody   /   {w.SchemeCost(Scheme.Poison)}");
            Way(2,Scheme.Undermine,"Undermine the wall","Miners dig for a few days, and the old wall falls. The tunnel may fall in first. An engineer helps.",$"Start to dig   /   {w.SchemeCost(Scheme.Undermine)} timber");
            Wrap(r,-476,"When a scheme fails, the garrison watches for three days.",15,Quiet,800,30);
            Report(r,-524);
        }
    }
}
