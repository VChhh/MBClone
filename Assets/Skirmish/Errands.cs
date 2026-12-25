using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    [Flags] public enum Engines { None=0, Ram=1, Mangonel=2, Tower=4, All=7 }

    // Contracts beyond supply and bounty, tasks from lords, ambushes on the road, and siege camps.
    public sealed partial class Marches
    {
        // Raiders on the road, or a garrison that has left its gates to attack the player's camp.
        public int ambush;
        public bool sortie;
        public int camp=-1, campDays, making, makingLeft;
        public Engines engines;

        public bool Barred=>foe>=0 || ambush>0 || sortie || prisoner>=0;
        public Contract Job(Errand kind)=>contracts.Find(c=>c.kind==kind && !c.done && c.target==here);

        string Good(int item)=>((TradeGood)item).ToString().ToLowerInvariant();
        int Seat(int giver)=>giver>=LordBase?lords[giver-LordBase].at:giver;
        // Where the player has to go next for this contract.
        public int Lead(Contract c)=>c.done || c.kind is Errand.Supply or Errand.Arms?Seat(c.giver):c.kind is Errand.Letter or Errand.Rival or Errand.Debt?lords[c.target].at:c.target;

        public string Describe(Contract c)
        {
            string from=NameOrPlace(c.giver);
            if(c.done) return $"{from}: collect your reward by day {c.due}";
            return c.kind switch {
                Errand.Supply=>$"{from}: bring {c.amount} {Good(c.item)} by day {c.due}   ({cargo[c.item]} held)",
                Errand.Arms=>$"{from}: bring {c.amount} {Arm(c.item)} by day {c.due}   ({Fitting(c)} held)",
                Errand.Escort=>$"{from}: escort a wagon to {places[c.target].name} by day {c.due}",
                Errand.Lair=>$"{from}: clear the raiders' camp near {places[c.target].name} by day {c.due}",
                Errand.Rescue=>$"{from}: free a prisoner from {places[c.target].name} by day {c.due}",
                Errand.Letter=>$"{from}: take a letter to {lords[c.target].name}, last seen near {places[lords[c.target].at].name}, by day {c.due}",
                Errand.Rival=>$"{from}: defeat {lords[c.target].name}, last seen near {places[lords[c.target].at].name}, by day {c.due}",
                Errand.Train=>$"{from}: train the villagers. {Lessons-c.item} more days there by day {c.due}",
                Errand.Scout=>$"{from}: count the men in {places[c.target].name} by day {c.due}. Ride within sight of it",
                Errand.Fugitive=>$"{from}: arrest a fugitive in {places[c.target].name} by day {c.due}",
                Errand.Debt=>$"{from}: collect a debt from {lords[c.target].name}, last seen near {places[lords[c.target].at].name}, by day {c.due}",
                _=>$"{from}: win a battle at {places[c.target].name} by day {c.due}"
            };
        }
        string NameOrPlace(int giver)=>giver>=LordBase?lords[giver-LordBase].name:places[giver].name;

        string Pitch(Contract c)=>"Any work?   "+c.kind switch {
            Errand.Supply=>$"{c.amount} {Good(c.item)} for {c.reward}",
            Errand.Arms=>$"{c.amount} {Arm(c.item)}, plain work or better, for {c.reward}",
            Errand.Escort=>$"Escort to {places[c.target].name} for {c.reward}",
            Errand.Lair=>$"Raiders' camp near {places[c.target].name} for {c.reward}",
            Errand.Rescue=>$"Prisoner in {places[c.target].name} for {c.reward}",
            Errand.Letter=>$"Letter to {lords[c.target].name} for {c.reward}",
            Errand.Rival=>$"Defeat {lords[c.target].name} for {c.reward}",
            Errand.Train=>$"Three days of training villagers for {c.reward}",
            Errand.Scout=>$"A look at {places[c.target].name} for {c.reward}",
            Errand.Fugitive=>$"A fugitive in {places[c.target].name} for {c.reward}",
            Errand.Debt=>$"A debt of {lords[c.target].name} for {c.reward}",
            _=>$"Battle at {places[c.target].name} for {c.reward}"
        };

        // What a lord wants done. It changes every four days.
        public Contract Task(int id)
        {
            var l=lords[id];
            int turn=day/4+id;
            var c=new Contract{giver=LordBase+id,due=day+12,item=0,amount=1};
            int other=-1;
            if(turn%4 is 1 or 3) for(int k=1;k<lords.Length && other<0;k++){int i=(id+k)%lords.Length;if(lords[i].house==l.house && lords[i].held==0) other=i;}
            if(turn%4==2) for(int k=1;k<lords.Length && other<0;k++){int i=(id+turn+k)%lords.Length;if(i!=id && AtWar(l.house,lords[i].house) && lords[i].house!=side && lords[i].held==0) other=i;}
            if(other<0){c.kind=Errand.Supply;c.item=turn%2==0?0:(int)TradeGood.Wine;c.amount=3;c.reward=c.amount*(worth[c.item]+8);return c;}
            c.kind=turn%4==1?Errand.Letter:turn%4==3?Errand.Debt:Errand.Rival;c.target=other;
            c.reward=c.kind==Errand.Letter?55:c.kind==Errand.Debt?90+level*5:160+level*10;
            return c;
        }

        void Arrive()
        {
            NotePrices();
            if(here==courier)
            {
                courier=-1;crowns+=90;Gain(55);message="Dispatch delivered. Earned 90 crowns and 55 XP.";
            }
            for(int i=contracts.Count-1;i>=0;i--)
                if(contracts[i].kind==Errand.Escort && contracts[i].target==here) Settle(contracts[i]);
        }

        // Wagons attract raiders. Checked once for every day on the road.
        void Road()
        {
            if(foe>=0) return;
            bool escort=contracts.Exists(c=>c.kind==Errand.Escort);
            if(Chance(71)>=(escort?38:Load>12?14:0)/(Warded(Spot)?2:1)) return;
            ambush=Mathf.Clamp(4+level+Chance(72)%4+Size/6,4,24);
            message=$"{ambush} raiders rush out at your wagons.";
        }
        public int Bribe=>25+ambush*5;
        public void Pacify()
        {
            if(ambush<=0 || !Pay(Bribe)) return;
            ambush=0;Lull();message="The raiders counted the coins twice and left.";
            if(!afield) Arrive();
        }
        public void Abandon()
        {
            if(ambush<=0) return;
            ambush=0;
            for(int i=0;i<cargo.Length;i++) cargo[i]-=cargo[i]/2;
            LoseWagon();Lull();
            if(!afield) Arrive();
            message="You left the wagons to them. Half your goods are gone.";
        }
        void LoseWagon()
        {
            for(int i=contracts.Count-1;i>=0;i--)
            {
                if(contracts[i].kind!=Errand.Escort) continue;
                Slight(contracts[i].giver,6);contracts.RemoveAt(i);
            }
        }
        void Slight(int giver,int amount)
        {
            if(giver>=LordBase) lords[giver-LordBase].favor-=amount;
            else Favor(giver,-amount);
        }

        // The best n soldiers, for work that a whole company would give away.
        Roster Detachment(int n,bool riders)
        {
            var r=new Roster(0,0);
            for(int tier=2;tier>=0;tier--) for(int k=0;k<4;k++)
            {
                if(k==2 && !riders) continue;
                int have=tier==2?troops.elites[k]:tier==1?troops.veterans[k]:troops.Recruits(k);
                int take=Mathf.Min(have,n-r.Total);
                if(take>0) r.Add(k,take,tier==1?take:0,tier==2?take:0);
            }
            return r;
        }

        // Siege camps. Time weakens the garrison, and gives it chances to strike first.
        public bool Besieging=>camp==here;
        public void Encamp()
        {
            if(unsworn && !Hired){message="Land is taken for a banner. Find a house to pay you, swear to one or raise your own.";return;}
            if(afield || Safe || !Fortified){message="Lay siege to an enemy keep or town.";return;}
            Learn(Lesson.Siege);
            camp=here;campDays=0;engines=0;making=0;battered=0;wary=0;Unplot();
            message="The camp is up. Wait them out, build engines, or attack.";
        }
        public void Decamp(){camp=-1;engines=0;making=0;sortie=false;message="You struck the camp.";}
        public static string EngineName(Engines e)=>e==Engines.Tower?"siege tower":e.ToString().ToLowerInvariant();
        public void Make(Engines e)
        {
            if(!Besieging || making!=0 || (engines&e)!=0){message=making!=0?"The carpenters are busy.":"That is not needed.";return;}
            int timber=e==Engines.Ram?2:e==Engines.Tower?4:3,wood=(int)TradeGood.Timber;
            if(cargo[wood]<timber){message=$"That needs {timber} loads of timber. You hold {cargo[wood]}.";return;}
            cargo[wood]-=timber;making=(int)e;makingLeft=Mathf.Max(1,timber-(Helps(Office.Engineer)+1)/2);
            message=$"The carpenters started on the {EngineName(e)}. It takes {makingLeft} days.";
        }
        // Allies who have been here for days have built something already.
        public Engines Siegeworks=>engines|(side==House.Tide && chapter>=4?Engines.Ram:0)|
            (SiegeOf(here) is {} s && Ally(s.attacker)?(s.works>=1?Engines.Ram:0)|(s.works>=2?Engines.Mangonel:0)|(s.works>=3?Engines.Tower:0):0);
        // A mangonel in the camp wears down the oldest stretch of the wall, day after day.
        public int battered;
        public int WallWear=>Besieging?battered:0;
        // An unhappy town does not starve for its ruler.
        int Nerve=>(WallWear>=100?3:5)-(loyal[here]<35?1:0);
        public bool WouldYield=>Besieging && campDays>=2 && (Site.troops<=3 || Site.troops*Nerve<=ReadyCount);
        public void Demand()
        {
            if(!Besieging) return;
            if(!WouldYield){message=Site.troops>3 && Site.troops*Nerve>ReadyCount?"They laughed from the wall. There are still too many of them.":"They want two days to think about it.";return;}
            string name=Site.name;
            Conquer();
            renown+=5;
            Advance();
            message=name+" opened its gates without a fight.   +5 renown";
            Triumph();
        }
        void Conquer()
        {
            camp=-1;engines=0;making=0;sortie=false;
            Slight(Site.owner,8);
            if(Hired)
            {
                Change(here,Employer,8);crowns+=150;tally.conquered++;
                foreach(var l in lords) if(l.house==Employer) l.favor+=3;
                Tell("You took "+Site.name+" for House "+Employer+".");
                return;
            }
            Change(here,side,5);
            if(side==House.Free || renown>=15*(Fiefs+1)) fief[here]=true;
            Seized();tally.conquered++;if(Great(here)) Recognize(4);
            Tell((side==House.Free?"You":"House "+side)+" took "+Site.name+".");
        }
        void Blockade()
        {
            if(camp<0) return;
            if(camp!=here || Safe){camp=-1;engines=0;making=0;return;}
            campDays++;
            if((engines&Engines.Mangonel)!=0 && battered<100)
            {
                battered=Mathf.Min(100,battered+(Built(here,Works.Walls)?18:28)+3*Helps(Office.Engineer));
                if(battered==100) message="The old wall has come down. The way in is open.";
            }
            Dig();
            if(campDays>=2) Site.troops=Mathf.Max(2,Site.troops-Mathf.Max(1,Site.troops/9));
            if(making!=0 && --makingLeft<=0){engines|=(Engines)making;message=$"The {EngineName((Engines)making)} is ready.";making=0;}
            if(foe<0 && Site.troops>=6 && Chance(300)<16){sortie=true;message="The gates opened at night. The garrison is in your camp.";}
        }

        bool Bound()
        {
            contracts??=new();
            contracts.RemoveAll(c=>c==null || !Enum.IsDefined(typeof(Errand),c.kind) || c.giver<0 || c.giver>=Sites && (c.giver<LordBase || c.giver>=LordBase+lords.Length) ||
                c.target<0 || c.target>=(c.kind is Errand.Letter or Errand.Rival or Errand.Debt?lords.Length:Sites) || (uint)c.item>=Goods || c.amount<1);
            if(camp>=Sites) camp=-1;
            engines&=Engines.All;making&=7;ambush=Mathf.Clamp(ambush,0,60);
            return true;
        }
    }
}
