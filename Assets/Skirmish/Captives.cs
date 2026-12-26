using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Common prisoners. Blunt weapons take them alive. They walk in chains behind the company, eat its bread,
    // slip away at night, and are worth what their training was worth.
    public sealed partial class Marches
    {
        // How many of each kind and rank there are among the `captives`, and the house they fought for, or -1.
        public Roster chains=new(0,0);
        public int chainsOf=-1;
        // Soldiers who sat in the enemy's chains until the last victory, their people, and how long they wait for an answer.
        public Roster freed=new(0,0);
        public int freedOf, freedUntil;
        // Set by a battle: who was taken alive.
        [NonSerialized] public Roster subdued;

        public int Guarded=>8+Size/4+craft[0]+2*Helps(Office.Quartermaster);
        public Roster Chained
        {
            get
            {
                chains??=new Roster(0,0);
                if(chains.Total>captives) Fall(chains,chains.Total-captives);
                else if(chains.Total<captives) chains.foot+=captives-chains.Total;
                return chains;
            }
        }
        public static int ChainPrice(int kind,int tier)=>12+8*tier+(kind>=2?8:0);
        public int ChainsWorth
        {
            get
            {
                int n=0;var r=Chained;
                for(int k=0;k<4;k++) for(int t=0;t<3;t++) n+=Count(r,k,t)*ChainPrice(k,t);
                return n;
            }
        }

        // The best prisoners first, as many as the company can guard.
        int Bind(int prisoners,House from)
        {
            var caught=subdued!=null && subdued.Total==prisoners?subdued:new Roster(prisoners,0);
            subdued=null;
            var held=Chained;
            int room=Mathf.Max(0,Guarded-captives),got=0;
            for(int tier=2;tier>=0;tier--) for(int k=3;k>=0;k--)
            {
                int n=Mathf.Min(room-got,Count(caught,k,tier));
                if(n>0){Shift(caught,held,k,tier,n);got+=n;}
            }
            captives=held.Total;
            if(got>0) chainsOf=(int)from;
            return got;
        }

        public void Ransom()
        {
            if(captives==0){message="You hold no prisoners. Blunt weapons take enemies alive.";return;}
            if(afield || Site.type!=SiteType.Town || !Welcome){message="Ransom brokers sit in the taverns of friendly towns.";return;}
            int paid=ChainsWorth;
            crowns+=paid;captives=0;message=$"The broker paid {paid} crowns and took them home.";
        }
        public void FreeCaptives()
        {
            if(captives==0){message="You hold no prisoners.";return;}
            int n=captives;
            captives=0;Feel(Act.Mercy,3);Opinion(Nature.Kind,1);Honor(Mathf.Clamp(n/4,1,4));
            if(chainsOf is >=0 and <3) Regard((House)chainsOf,2);
            message=$"You sent {n} prisoners home with bread for the road.";
        }

        // Captured soldiers can join the company, one a day at first and more with leadership.
        public int enlistDay, enlisted;
        public static int TurnPrice(int tier)=>6+10*tier;
        public void Enlist(int kind=-1)
        {
            if(captives==0){message="You hold no prisoners.";return;}
            if(Size>=Limit){message=Full;return;}
            if(enlistDay!=day){enlistDay=day;enlisted=0;}
            if(enlisted>craft[0]){message="No more of them are willing today.";return;}
            var r=Chained;
            if(kind<0) for(kind=0;kind<3 && r[kind]==0;kind++){}
            if(kind>3 || r[kind]==0){message="None of them can do that.";return;}
            int tier=r.elites[kind]>0?2:r.veterans[kind]>0?1:0;
            if(!Pay(TurnPrice(tier))) return;
            Blend(side);
            Shift(r,troops,kind,tier,1);captives--;enlisted++;
            var home=chainsOf is >=0 and <4?(House)chainsOf:Rival(here);
            Blend(home);morale=Mathf.Max(0,morale-3);
            message=RankName(home,kind,tier)+": a prisoner took your colors. The others are not pleased.   -3 morale";
        }

        // Every night somebody finds a loose link, and more so when there are few guards.
        void Watchmen()
        {
            if(freed!=null && freed.Total>0 && day>freedUntil) freed=new Roster(0,0);
            if(captives==0 || away) return;
            int share=captives*(captives*2>Size?10:4),n=share/100+(Fortune(1700,100)<share%100?1:0);
            if(n<=0) return;
            captives-=n;var _=Chained;
            Tell(n==1?"A prisoner escaped in the night.":$"{n} prisoners escaped in the night.");
        }

        // Whoever the enemy had taken before is free now, and some of them have nowhere better to go.
        void Unshackle(Operation op,int lord)
        {
            int n=0;
            if(lord>=0) foreach(int i in HostOf(lord))
            {
                n+=lords[i].bound;lords[i].bound=0;
                for(int h=0;h<Friends;h++)if(heroes[h].heldBy==i+1)ReturnCompanion(h);
            }
            else if(op is Operation.Patrol or Operation.Ambush or Operation.Lair) n=Chance(1710)%4;
            n=Mathf.Min(12,n);
            if(n==0) return;
            int bows=n/3,able=lord>=0?n/4:0;
            freed=new Roster(n-bows,bows);freed.veterans[0]=Mathf.Min(able,n-bows);
            freedOf=(int)(lord>=0 && side!=House.Free && !unsworn?side:Origin(here));freedUntil=day+3;
            message+=$"   /   {n} freed prisoners would join you";
        }
        public void TakeIn()
        {
            if(freed==null || freed.Total==0){message="Nobody is waiting to join you.";return;}
            if(Size>=Limit){message=Full;return;}
            int all=freed.Total;
            Blend(side);
            int back=Rejoin(freed);
            Blend((House)freedOf);
            message=$"{back} of them took your colors."+(all>back?$" {all-back} went home.":"");
        }

        bool Bounded()
        {
            chains??=new Roster(0,0);freed??=new Roster(0,0);
            captives=Mathf.Clamp(captives,0,200);
            chains.Resize(200);freed.Resize(20);
            if(chainsOf>3) chainsOf=-1;
            freedOf=Mathf.Clamp(freedOf,0,3);
            foreach(var l in lords) l.bound=Mathf.Clamp(l.bound,0,40);
            var _=Chained;
            return true;
        }
    }

    public sealed partial class Skirmish
    {
        // Enemies who were beaten down with blunt weapons. The captain takes all of them alive, soldiers every second one.
        public readonly Roster Subdued=new(0,0);
        int stunned;
        void Subdue(Fighter attacker,Fighter target,Wound kind)
        {
            if(kind!=Wound.Blunt || attacker.Team!=Company.Guard || target.Team!=Company.Raider || target.Lord>=0) return;
            if(attacker!=Player && ++stunned%2==1) return;
            Wounded++;
            int branch=Mathf.Clamp((int)target.Division-1,0,3);
            Subdued.Add(branch,1,target.Tier==1?1:0,target.Tier==2?1:0);
        }
    }

    public sealed partial class BattleHud
    {
        // Prisoners: common soldiers by trade and rank, whoever was freed, and captured lords one by one.
        void PrisonPage()
        {
            Overlay=true;land=null;
            var w=World;
            var r=Page("Prisoners",Middle,0,0,1000,640);
            Button(r,"Back",Top,-411,-49,130,WorldPage);
            Write(r,-40,"PRISONERS",28,Accent);
            Write(r,-74,$"{w.captives} of {w.Guarded} the company can guard   /   {w.ChainsWorth} crowns from a broker",15,Quiet);
            void Do(Action act){act();battle.SaveWorld();PrisonPage();}
            var held=w.Chained;
            for(int i=0;i<4;i++)
            {
                int kind=i;
                var box=Box(r,Top,-357+238*i,-142,226,92,"1C3944");
                Write(box,-18,DivisionName(i)+$"   {held.Recruits(i)}   {held.veterans[i]}   {held.elites[i]}",15,Cream);
                int tier=held.elites[i]>0?2:held.veterans[i]>0?1:0;
                if(held[i]>0) Slim(Button(box,$"Recruit one   {Marches.TurnPrice(tier)}",Top,0,-62,206,()=>Do(()=>w.Enlist(kind))),42);
                else Write(box,-62,"None",14,Quiet);
            }
            bool guests=w.freed!=null && w.freed.Total>0;
            float wide=guests?306:464;
            Slim(Button(r,"Ransom them all",Top,guests?-317:-238,-220,wide,()=>Do(w.Ransom)),46);
            Slim(Button(r,"Set them all free",Top,guests?0:238,-220,wide,()=>Do(w.FreeCaptives)),46);
            if(guests) Slim(Button(r,$"Take in the freed   /   {w.freed.Total}",Top,317,-220,wide,()=>Do(w.TakeIn),true),46);
            int row=0;
            foreach(int id in w.Kept())
            {
                int i=id;var l=w.lords[i];
                var card=Box(r,Top,0,-288-row++*66,940,60,"1C3944");
                Label(card,Middle,-312,0,290,56,16,Cream).text=$"{l.name}   /   House {l.house}   /   "+(l.cell==1?"with the company":w.places[l.cell-2].name);
                Slim(Button(card,$"Ransom   {w.KeptValue(i)}",Middle,-60,0,190,()=>Do(()=>w.SellLord(i))),46);
                Slim(Button(card,"Set free",Middle,140,0,190,()=>Do(()=>w.FreeLord(i))),46);
                Slim(Button(card,l.cell==1?"Lock up here":"Take along",Middle,342,0,200,()=>Do(()=>w.Jail(i))),46);
                if(row==4) break;
            }
            if(row==0) Wrap(r,-330,"You hold no lords. A lord you defeat can be ransomed, released or kept. The longer you keep one, the higher the ransom, but some escape.",17,Quiet,800,70);
            Report(r,-606);
        }
    }
}
