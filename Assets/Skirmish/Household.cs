using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    [Serializable]
    public sealed class Remembrance
    {
        public int id,site,day,joined,kills,battles;
        public string name;
    }

    public sealed partial class Marches
    {
        public List<Remembrance> memorial=new();
        public int[] ties=new int[Friends*Friends],shared=new int[Friends*Friends];
        static int Pair(int a,int b)=>Math.Min(a,b)*Friends+Math.Max(a,b);
        public int Bond(int a,int b)=>ties[Pair(a,b)];
        public int Together(int a,int b)=>shared[Pair(a,b)];

        void RestoreHousehold()
        {
            if(!OnCampaign || served<0 || served>=CampaignTerm || serviceWins<0 || serviceWins>served)
                serviceLord=served=serviceWins=0;
            for(int i=0;i<Friends;i++)CheckCaptivity(i);
            memorial??=new();
            memorial.RemoveAll(m=>m==null || m.id<1 || (uint)m.site>=Sites || m.day>day || string.IsNullOrEmpty(m.name));
            if(ties?.Length!=Friends*Friends)ties=new int[Friends*Friends];
            if(shared?.Length!=Friends*Friends)shared=new int[Friends*Friends];
            foreach(var m in memorial)serial=Mathf.Max(serial,m.id);
            int guards=0;
            foreach(var s in roll)if(s.guard && (s.tier!=2 || ++guards>4))s.guard=false;
        }

        public bool GuardDuty(int id)
        {
            RollCall();
            var s=roll.Find(v=>v.number==id);
            if(s==null || s.tier!=2)return false;
            if(!s.guard && (!s.Fit(day) || roll.FindAll(v=>v.guard).Count>=4))return false;
            s.guard=!s.guard;
            return true;
        }

        void Commemorate(Soldier s)
        {
            if(!(s.Known || s.tier==2 || s.battles>=5) || memorial.Exists(m=>m.id==s.number))return;
            memorial.Add(new Remembrance{id=s.number,name=s.Name,site=here,day=day,joined=s.joined,kills=s.kills,battles=s.battles});
        }

        // Count actual service once at the result. Casualties among officers'
        // comrades weigh more heavily than a defeat in which both came home.
        public void ShareBattle(int a,int b,bool won,bool fellA,bool fellB)
        {
            if((uint)a>=Friends || (uint)b>=Friends || a==b || !Has(a) || !Has(b))return;
            int pair=Pair(a,b);
            bool leadA=Array.Exists(formation,d=>d.leader==a+1);
            bool leadB=Array.Exists(formation,d=>d.leader==b+1);
            int delta=won?1:-1;
            if((leadA && fellB) || (leadB && fellA))delta-=2;
            else if(leadA && leadB && won)delta++;
            shared[pair]++;
            ties[pair]=Mathf.Clamp(ties[pair]+delta,-8,8);
            int sway=ties[pair]>=3?2:ties[pair]<=-3?-3:0;
            if(sway!=0){Sway(a,sway);Sway(b,sway);}
        }
    }

    public sealed partial class Skirmish
    {
        void CompanyTies(bool won)
        {
            foreach(var a in units)
                if(a.Champion>=0 && a.Team==Company.Guard)
                    foreach(var b in units)
                        if(b.Team==Company.Guard && b.Champion>a.Champion)
                            World.ShareBattle(a.Champion,b.Champion,won,!a.Alive,!b.Alive);
        }

        // Guards move with their captain, step out to intercept and return.
        // A fallen captain, a retreat or the end of the detail frees the escort.
        bool GuardCaptain(Fighter u,float dt)
        {
            if(u.Escort<0 || !Player.Present || u.Brain.Fleeing || Withdrawing || Raiding ||
                Orders(u.Under).Order==Order.Retreat || Player.Perched || Player.Climbing || Player.Floating)return false;
            if(u.Perched)LeaveParapet(u);
            var right=Player.transform.right;
            var at=Player.Position+right*(u.Escort%2==0?-2.2f:2.2f)+Player.transform.forward*(u.Escort<2?1.6f:-1.6f);
            Fighter opponent=null;
            float best=7;
            foreach(var v in units)
            {
                if(!v.Present || v.Team!=Company.Raider || v.Perched || v.Climbing)continue;
                float gap=Vector3.Distance(v.Position,Player.Position);
                if(gap>=best || Field.Blocked(Player.Chest,v.Chest))continue;
                opponent=v;best=gap;
            }
            if(opponent)at=opponent.Position;
            var to=Vector3.ProjectOnPlane(at-u.Position,Vector3.up);
            float distance=to.magnitude;
            if(opponent && u.CanAttack)ChooseBlade(u,opponent);
            var move=distance>(opponent?u.Reach*.78f:.85f)?
                u.Brain.Travel(u,this,Field.Clamp(at),u.Mounted?9:5,"Escort"):Vector3.zero;
            AvoidCrowd(u,ref move,1.15f);
            u.Bow=false;
            u.Blocking=opponent && opponent.WindingUp && u.ShieldUp && distance<3;
            var facing=opponent?to.normalized:move.sqrMagnitude>.01f?move.normalized:Player.transform.forward;
            u.Move(move,facing,dt,Field);
            if(opponent && u.CanAttack && distance<=u.Reach && u.InArc(opponent) && !Field.Blocked(u.Chest,opponent.Chest))u.StartSwing();
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        void Matters()
        {
            var r=Book("Company affairs");
            void Choice(int n,string title,Action open)=>Button(r,title,Top,n%2==0?-250:250,-232-n/2*90,465,open);
            Choice(0,"Bodyguards",()=>EscortPage(0));
            Choice(1,"Roll of honor",()=>MemorialPage(0));
            Choice(2,"Companion ties",()=>TiePage(0));
            Choice(3,"Prisoner exchange",()=>PrisonerOffers(0));
        }

        void TurnLedger(RectTransform r,int page,int count,Action<int> open)
        {
            if(page>0)Slim(Button(r,"Previous",Top,-348,-588,198,()=>open(page-1)),46);
            Write(r,-588,$"{page+1}   /   {Mathf.Max(1,(count+4)/5)}",18);
            if((page+1)*5<count)Slim(Button(r,"Next",Top,348,-588,198,()=>open(page+1)),46);
        }

        void EscortPage(int page)
        {
            var w=World;w.RollCall();
            var list=w.roll.FindAll(s=>s.tier==2);
            var r=Book("Bodyguards");
            Write(r,-171,"Choose up to four elites to stay by your side.",18,Quiet);
            if(list.Count==0)Write(r,-300,"Train an elite soldier first.",18);
            for(int i=0;i<5 && page*5+i<list.Count;i++)
            {
                var s=list[page*5+i];
                string job=s.guard?"Dismiss guard":s.Fit(w.day)?"Stand guard":"Unavailable";
                Slim(Button(r,s.Name+"   /   "+Marches.RankName(s.house,s.kind,s.tier)+"   /   "+job,Top,0,-234-i*68,790,()=>
                {if(w.GuardDuty(s.number))battle.SaveWorld();EscortPage(page);},s.guard),54);
            }
            TurnLedger(r,page,list.Count,EscortPage);
        }

        void MemorialPage(int page)
        {
            var r=Book("Roll of honor");var list=World.memorial;
            Write(r,-171,"In memory of the fallen",19,Quiet);
            if(list.Count==0)Write(r,-300,"No names yet.",18);
            for(int i=0;i<5 && page*5+i<list.Count;i++)
            {
                var m=list[list.Count-1-page*5-i];
                var row=Box(r,Top,0,-234-i*68,990,59,"1C3944");
                Write(row,-29,$"{m.name}   /   {World.places[m.site].name}   /   Day {m.day}   /   Battles {m.battles}   /   Kills {m.kills}",18);
            }
            TurnLedger(r,page,list.Count,MemorialPage);
        }

        void TiePage(int page)
        {
            var w=World;var r=Book("Companion ties");
            var lines=new List<string>();
            for(int a=0;a<Marches.Friends;a++)for(int b=a+1;b<Marches.Friends;b++)
            {
                if(!w.Has(a) || !w.Has(b))continue;
                int t=w.Bond(a,b);
                string bond=t>=3?"Friends":t<=-3?"Rivals":"Comrades";
                lines.Add(Notables.Pal(a)+"   /   "+Notables.Pal(b)+$"   /   Battles {w.Together(a,b)}   /   "+bond+"   /   "+t);
            }
            Write(r,-171,"Joint victories build trust. Commanders answer for fallen companions.",18,Quiet);
            if(lines.Count==0)Write(r,-300,"Recruit two companions first.",18);
            for(int i=0;i<5 && page*5+i<lines.Count;i++)
                Write(Box(r,Top,0,-234-i*68,990,59,"1C3944"),-29,lines[page*5+i],18);
            TurnLedger(r,page,lines.Count,TiePage);
        }
    }
}
