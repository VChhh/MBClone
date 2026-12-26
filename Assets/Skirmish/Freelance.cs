using System;
using UnityEngine;

namespace Briarwatch
{
    // A captain without a house: neutral to everyone, until a contract or a crime makes enemies.
    public sealed partial class Marches
    {
        public const int EnlistAt=15, Tenure=14, PerHead=5;
        public bool unsworn;
        // The house that pays the company, plus one, and the terms.
        public int employer, hiredUntil, hirePay;

        public bool Hired=>unsworn && employer>0;
        public House Employer=>(House)(employer-1);
        // One's own house, the one that pays, or one that signed an alliance.
        public bool Ally(House h)=>h==side || Hired && h==Employer || Allied(h);
        public bool Shielded=>!afield && Ally(Site.owner);
        public int OathPrice=>unsworn?EnlistAt:SwearAt;

        bool Quarrel(House other)=>other==House.Free || Hired && other!=Employer && pacts[(int)other+(int)Employer-1]<=day;

        // About what the soldiers cost, and a little for the name.
        public int Retainer=>8+Size/2+renown/8;
        public void HireOut(House h)
        {
            if(!unsworn || h==House.Free) return;
            if(Hired){message="You already have a contract with House "+Employer+".";return;}
            if(Hostile(h)){message="House "+h+" does not hire its enemies.";return;}
            employer=(int)h+1;hiredUntil=day+Tenure;hirePay=Retainer;crowns+=40;camp=-1;engines=0;making=0;
            Learn(Lesson.Truce);
            message=$"You ride for House {h} until day {hiredUntil}: {hirePay} crowns a day, {PerHead} for every enemy you strike down, 150 for a settlement.";
            Tell("You took a contract with House "+h+".");
        }
        public void Quit()
        {
            if(!Hired) return;
            var h=Employer;
            foreach(var l in lords) if(l.house==h) l.favor-=8;
            Honor(-4);
            Dismissed();message="You broke your contract. The lords of House "+h+" will remember.   -8 favor";
        }
        void Dismissed(){employer=0;hirePay=0;foe=-1;camp=-1;engines=0;making=0;sortie=false;foreach(var l in lords) if(l.follow>0) l.follow=0;}
        void PayDay()
        {
            if(!Hired) return;
            if(day<=hiredUntil) return;
            var h=Employer;
            foreach(var l in lords) if(l.house==h) l.favor+=3;
            Dismissed();
            Tell("Your contract with House "+h+" is fulfilled.   +3 favor with its lords");
        }
        // Extra pay for a victory over the employer's enemies.
        int Headmoney(Operation op,int lord,int kills)
        {
            if(!Hired || op is not (Operation.Meet or Operation.Sally or Operation.Claim or Operation.Guard or Operation.Sortie or Operation.Raid)) return 0;
            var beaten=op is Operation.Meet or Operation.Sally && lord>=0?lords[lord].house:op==Operation.Guard?Rival(here):Site.owner;
            return beaten!=Employer && AtWar(side,beaten)?Mathf.Min(kills,40)*PerHead:0;
        }

        // A sworn captain may lay down the oath without raising a banner. It takes two answers, like any oath.
        [NonSerialized] bool parting;
        public bool Parting=>parting;
        public void Part()
        {
            if(side==House.Free) return;
            if(!parting){parting=true;message="You would give back your fiefs and offices, and belong to nobody. Choose again if you mean it.";return;}
            parting=false;
            var old=side;
            for(int i=0;i<Sites;i++) if(places[i].owner==old){fief[i]=false;Release(i);}
            unsworn=true;
            Turn(old,House.Free);
            foreach(var l in lords) if(l.house==old) l.favor-=6;
            message="You ride for yourself now. House "+old+" let you go without a word.";
        }

        // Taking a neutral lord's purse. Every house talks about it, but only one sends soldiers.
        void Waylay(int lord)
        {
            bounty[(int)lords[lord].house]+=100;lords[lord].favor-=25;Feel(Act.Crime,8);Honor(-5);
            Confront(lord,false);cornered=true;
            message=lords[lord].name+" draws a sword. House "+lords[lord].house+" will want you for this.";
        }

        // An enemy for raiders and brigands to be, near a place that has no quarrel with the player.
        House Stranger(House owner)
        {
            foreach(var h in new[]{House.Thorn,House.Ash,House.Tide}) if(h!=owner && h!=side && !Gone(h) && !Ally(h) && AtWar(owner,h)) return h;
            foreach(var h in new[]{House.Thorn,House.Ash,House.Tide}) if(h!=owner && !Ally(h)) return h;
            return House.Thorn;
        }
        bool Independent()
        {
            if(side!=House.Free) unsworn=false;
            if(!unsworn || employer<0 || employer>3){employer=0;hirePay=0;}
            hirePay=Mathf.Clamp(hirePay,0,200);
            return true;
        }
    }
}
