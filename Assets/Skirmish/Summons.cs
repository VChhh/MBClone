using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Summons { None, Gather, Attack, Hold }

    // Leading an army of lords. A marshal or a ruler calls them, and other marshals call the player.
    public sealed partial class Marches
    {
        public const int Service=12, Respite=8;
        public Summons summons;
        public int summonsAt=-1, summonsUntil, summonsRest;

        // Lords come for a name or for a friend. Proud ones expect more.
        public bool Heeds(int lord)=>lord==spouse || lords[lord].favor*2+renown/3+Esteem(lord)>=(NatureOf(lord)==Nature.Proud?24:16);
        public int Answered { get { int n=0; foreach(var l in lords) if(l.called>0) n++; return n; } }

        public void CallLords()
        {
            if(!Ruler){message="Only a marshal or a ruler can call the lords.";return;}
            if(summons!=Summons.None){message=$"The lords follow your orders until day {summonsUntil}.";return;}
            if(day<summonsRest){message=$"The lords have just gone home. Wait until day {summonsRest}.";return;}
            int come=0,stay=0;
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.house!=side || l.held>0) continue;
                if(!Heeds(i)){stay++;continue;}
                l.called=1;l.under=l.until=0;come++;
            }
            if(come==0){message="No lord answers your call.";return;}
            summons=Summons.Gather;summonsUntil=day+Service;summonsAt=-1;
            message=$"{come} lords answer your call and march to you."+(stay>0?$" {stay} will not come.":"");
            Tell("You called the lords to arms.");
        }
        public bool CanTarget(int site)=>(uint)site<Sites && !Capital(site) && AtWar(side,places[site].owner);
        public void SendLords(int site)
        {
            if(summons==Summons.None || !CanTarget(site)) return;
            Order(Summons.Attack,site);
            message="The lords march on "+places[site].name+".";
        }
        public void PostLords(int site)
        {
            if(summons==Summons.None || (uint)site>=Sites || places[site].owner!=side) return;
            Order(Summons.Hold,site);
            message="The lords will hold "+places[site].name+".";
        }
        public void GatherLords()
        {
            if(summons==Summons.None) return;
            Order(Summons.Gather,-1);
            message="The lords march to you.";
        }
        void Order(Summons what,int site)
        {
            summons=what;summonsAt=site;
            foreach(var l in lords) if(l.called>0) l.follow=0;
        }
        public void DismissLords()
        {
            if(summons==Summons.None) return;
            EndSeason(0);
            message="The lords ride home.";
        }
        void EndSeason(int harm)
        {
            foreach(var l in lords) if(l.called>0){l.called=0;l.follow=0;l.favor-=harm;}
            summons=Summons.None;summonsAt=-1;summonsRest=day+Respite;
        }

        // Where a called lord goes next, or -1 for the lord's own judgment.
        int Obeyed(int lord)
        {
            var l=lords[lord];
            if(l.bid>day) return here;
            if(l.called==0) return -1;
            return summons==Summons.Gather?here:summonsAt;
        }
        // Lords who have reached the player ride along.
        void FallIn()
        {
            if(summons!=Summons.Gather) return;
            foreach(var l in lords)
                if(l.called>0 && l.held==0 && l.follow==0 && summonsUntil>day && FightOf(Array.IndexOf(lords,l))==null && (l.at==here && !afield || (l.At-Spot).sqrMagnitude<70*70))
                {
                    l.follow=summonsUntil-day;l.at=here;
                    Tell(l.name+" has joined you with "+l.men+" men.");
                }
        }
        void Campaign()
        {
            Attend(rally);
            if(summons==Summons.None) return;
            foreach(var l in lords) if(l.called>0 && (l.house!=side || l.held>0)) l.called=0;
            if(!Ruler || Answered==0){EndSeason(0);return;}
            if(day>=summonsUntil){EndSeason(1);Tell("The season is over. Your lords ride home.");return;}
            if(summons==Summons.Attack && !CanTarget(summonsAt))
            {
                if(places[summonsAt].owner==side) foreach(var l in lords) if(l.called>0) l.favor+=2;
                Tell("Your lords are done at "+places[summonsAt].name+" and march to you.");
                Order(Summons.Gather,-1);
            }
            else if(summons==Summons.Hold && places[summonsAt].owner!=side) Order(Summons.Gather,-1);
            FallIn();
        }

        // A marshal of the player's own side, plus one, who expects the company to come.
        public int rally, rallyUntil, rallyDays;
        public string Rallying=>rally==0?null:$"{lords[rally-1].name} expects you with the army near {places[lords[rally-1].at].name} until day {rallyUntil}.";
        void Expect(int lead)
        {
            if(rally>0 || Ruler || (unsworn?!Hired || lords[lead].house!=Employer:lords[lead].house!=side)) return;
            rally=lead+1;rallyUntil=day+9;rallyDays=0;
            if(foe<0) message=$"{lords[lead].name} calls you to the army near {places[lords[lead].at].name}.";
        }
        void Attend(int marshal)
        {
            if(marshal==0) return;
            var l=lords[marshal-1];
            bool over=day>=rallyUntil || l.held>0 || !Ally(l.house) || Ruler;
            if((l.At-Spot).sqrMagnitude<100*100) rallyDays++;
            if(!over) return;
            rally=0;
            if(rallyDays>=2)
            {
                int pay=15*rallyDays;
                crowns+=pay;renown+=2+rallyDays/3;l.favor+=4;
                Tell($"{l.name} thanks you for coming. {pay} crowns.");
            }
            else if(rallyDays==0 && l.held==0 && Ally(l.house)){l.favor-=2;Tell(l.name+" noticed that you did not come.");}
        }

        bool Marshaled()
        {
            if(!Enum.IsDefined(typeof(Summons),summons) || summons>Summons.Gather && (uint)summonsAt>=Sites) summons=Summons.None;
            if(summons==Summons.None) foreach(var l in lords) l.called=0;
            if(rally<0 || rally>lords.Length) rally=0;
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        // Calling the lords, and what they are told to do.
        void ArmyPage()
        {
            var w=World;
            var r=Page("The army",Middle,0,0,1204,678);
            Overlay=true;land=null;
            Button(r,"Back",Top,-520,-49,130,WorldPage);
            Write(r,-48,"THE LORDS UNDER YOUR BANNER",28,Accent);
            void Do(Action act){act();battle.SaveWorld();ArmyPage();}
            var left=Box(r,Top,-300,-330,560,460,"1A3540");
            var right=Box(r,Top,300,-330,560,460,"1A3540");
            bool out_=w.summons!=Summons.None;
            Write(left,-26,out_?$"With you until day {w.summonsUntil}":w.day<w.summonsRest?$"They rest until day {w.summonsRest}":"Everyone is at home",18,Cream);
            int n=0;
            for(int i=0;i<w.lords.Length && n<9;i++)
            {
                var l=w.lords[i];
                if(l.house!=w.side) continue;
                string does=l.held>0?"In captivity":l.follow>0?"Rides with you":w.FightOf(i)!=null?"In battle":l.called>0?"On the way":out_?"Stayed at home":w.Heeds(i)?"Will come":"Will not come";
                var row=Box(left,Top,0,-66-n++*36,520,32,"24434F");
                Label(row,Middle,-190,0,130,28,16,Cream,TextAnchor.MiddleLeft).text=l.name;
                Label(row,Middle,-90,0,80,28,15,Quiet).text=l.held>0?"":l.men+" men";
                Label(row,Middle,30,0,150,28,15,Quiet).text=w.places[l.at].name;
                Label(row,Middle,180,0,160,28,15,l.called>0 || l.follow>0?Accent:Quiet,TextAnchor.MiddleRight).text=does;
            }
            if(n==0) Write(left,-80,"No lord serves your side.",16,Quiet);
            if(!out_) Slim(Button(left,"Call the lords",Bottom,0,40,300,()=>Do(w.CallLords),w.day>=w.summonsRest),48);
            else
            {
                Slim(Button(left,"Gather around me",Bottom,-132,40,250,()=>Do(w.GatherLords),w.summons==Summons.Gather),48);
                Slim(Button(left,"Send them home",Bottom,132,40,250,()=>Do(w.DismissLords)),48);
            }
            Write(right,-26,"March on",18,Accent);
            var targets=new List<int>();var own=new List<int>();
            for(int i=0;i<Marches.Sites;i++) if(w.CanTarget(i)) targets.Add(i); else if(w.places[i].owner==w.side) own.Add(i);
            targets.Sort((a,b)=>(Marches.Map[a]-w.Spot).sqrMagnitude.CompareTo((Marches.Map[b]-w.Spot).sqrMagnitude));
            own.Sort((a,b)=>(Marches.Map[a]-w.Spot).sqrMagnitude.CompareTo((Marches.Map[b]-w.Spot).sqrMagnitude));
            void Places(List<int> from,int most,float top,Summons order,Action<int> act)
            {
                for(int k=0;k<from.Count && k<most;k++)
                {
                    int site=from[k];
                    Slim(Button(right,$"{w.places[site].name}   /   {w.Defenders(site)} men",Top,k%2==0?-134:134,top-k/2*46,258,()=>Do(()=>act(site)),w.summons==order && w.summonsAt==site),42);
                }
            }
            Places(targets,8,-66,Summons.Attack,w.SendLords);
            if(targets.Count==0) Write(right,-80,"You are at war with nobody.",16,Quiet);
            Write(right,-262,"Hold",18,Accent);
            Places(own,6,-302,Summons.Hold,w.PostLords);
            Wrap(r,-596,out_?"Lords who ride with you fight every battle at your side. They besiege keeps on their own, but wait for you to storm them.":"Lords come for a friend or for a famous name. After twelve days they ride home, and rest for eight.",16,Quiet,1080,40);
            Write(r,-640,w.message,17,Cream);
        }
    }
}
