using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Ambition { None, Outnumbered, Champion, Captor, Elites, Estate, Contracts, Yard, Vanquish }

    public sealed partial class Marches
    {
        public Ambition ambition;
        public int goalStart,goalsDone,goalAfter;
        const int GoalCount=8;
        public bool Achieved(Ambition a)=>(goalsDone & (1<<(int)a))!=0;
        public static string GoalName(Ambition a)=>a switch {
            Ambition.Outnumbered=>"Defeat a larger army",
            Ambition.Champion=>"Win a tournament",
            Ambition.Captor=>"Capture a lord",
            Ambition.Elites=>"Train ten elite soldiers",
            Ambition.Estate=>"Hold a fief for seven days",
            Ambition.Contracts=>"Fulfil three contracts",
            Ambition.Yard=>"Win four practice bouts",
            _=>"Strike down twenty enemies yourself"
        };
        public static int GoalTarget(Ambition a)=>a switch {
            Ambition.Elites=>10,Ambition.Estate=>7,Ambition.Contracts=>3,
            Ambition.Yard=>4,Ambition.Vanquish=>20,_=>1
        };
        int TotalFor(Ambition a)=>a switch {
            Ambition.Outnumbered=>tally.outnumbered,Ambition.Champion=>tally.champion,
            Ambition.Captor=>tally.captured,Ambition.Elites=>tally.trained,Ambition.Estate=>tally.tenure,
            Ambition.Contracts=>tally.work,Ambition.Yard=>tally.bouts,Ambition.Vanquish=>tally.downed,_=>0
        };
        public int GoalProgress=>Mathf.Clamp(TotalFor(ambition)-goalStart,0,GoalTarget(ambition));
        public List<Ambition> Offers()
        {
            var choices=new List<Ambition>();
            if(ambition!=Ambition.None || goalAfter>day)return choices;
            bool rival=false;
            for(int i=0;i<lords.Length;i++)if(!lords[i].gone && !Gone(lords[i].house) && Enemy(i)){rival=true;break;}
            void Add(Ambition a)
            {
                if(choices.Count==3 || Achieved(a) || choices.Contains(a))return;
                if(a==Ambition.Estate && Fiefs==0 || a==Ambition.Captor && !rival)return;
                choices.Add(a);
            }
            if(Fiefs>0)Add(Ambition.Estate);
            if(troops.Total>=15 || drill>=6)Add(Ambition.Elites);
            if(foe>=0 || renown>=30)Add(Ambition.Captor);
            if(Tournament)Add(Ambition.Champion);
            if(contracts.Count!=0)Add(Ambition.Contracts);
            Add(Ambition.Outnumbered);
            if(Yard)Add(Ambition.Yard);
            for(int i=0;i<GoalCount;i++)Add((Ambition)(1+(i+day/4)%GoalCount));
            return choices;
        }
        public void Pursue(Ambition a)
        {
            if(!Offers().Contains(a))return;
            ambition=a;goalStart=TotalFor(a);
            message="Company ambition   /   "+GoalName(a);
        }
        public void Relinquish()
        {
            if(ambition==Ambition.None)return;
            ambition=Ambition.None;goalStart=0;goalAfter=day+4;
            morale=Mathf.Max(0,morale-5);
            message="Ambition abandoned   /   -5 morale";
        }
        void CheckGoal()
        {
            if(ambition==Ambition.None || GoalProgress<GoalTarget(ambition))return;
            var a=ambition;
            goalsDone|=1<<(int)a;
            ambition=Ambition.None;goalStart=0;
            renown+=8;morale=Mathf.Min(100,morale+10);
            message="Ambition fulfilled   /   "+GoalName(a)+"   /   +8 renown   +10 morale";
            Tell(message);
        }
        void GoalDay()
        {
            if(Fiefs>0)tally.tenure++;
            else if(ambition==Ambition.Estate)goalStart=tally.tenure;
            CheckGoal();
        }
        void RestoreGoals()
        {
            goalsDone&=(1<<(GoalCount+1))-2;
            goalAfter=Mathf.Clamp(goalAfter,0,day+4);
            if((uint)ambition>GoalCount || Achieved(ambition))ambition=Ambition.None;
            goalStart=Mathf.Clamp(goalStart,0,Mathf.Max(0,TotalFor(ambition)));
        }
    }

    public sealed partial class BattleHud
    {
        void AmbitionPage()
        {
            var w=World;
            Overlay=true;land=null;
            var p=Page("Ambitions",Middle,0,0,954,538);
            Write(p,-48,"COMPANY AMBITIONS",28,Accent);
            Write(p,-100,"Only new deeds count.   /   +8 renown   +10 morale",18);
            void Do(System.Action action){action();battle.SaveWorld();AmbitionPage();}
            if(w.ambition!=Ambition.None)
            {
                Write(p,-183,Marches.GoalName(w.ambition),26);
                Write(p,-245,w.GoalProgress+" of "+Marches.GoalTarget(w.ambition),23,Accent);
                Write(p,-310,"Giving up costs five morale and four days before another choice.",17,Quiet);
                Button(p,"Abandon ambition",Top,0,-382,330,()=>Do(w.Relinquish));
            }
            else if(w.day<w.goalAfter)Write(p,-244,"Available on day "+w.goalAfter,23,Quiet);
            else
            {
                var list=w.Offers();
                if(list.Count==0)Write(p,-246,"No new ambition is available.",20,Quiet);
                int i=0;
                foreach(var a in list)
                {
                    var r=Box(p,Top,0,-185-89*i++,836,78,"1A3540");
                    Label(r,Middle,-105,0,565,54,20,Cream,TextAnchor.MiddleLeft).text=Marches.GoalName(a);
                    Button(r,"Choose",Middle,290,0,205,()=>Do(()=>w.Pursue(a)),true);
                }
            }
            Button(p,"Back",Top,0,-476,306,WorldPage);
        }
    }
}
