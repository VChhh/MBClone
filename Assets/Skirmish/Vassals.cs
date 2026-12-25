using System;
using UnityEngine;

namespace Briarwatch
{
    // Companions who are given land under the player's own banner become lords with an army of their own.
    public sealed partial class Marches
    {
        public const int MostLords=36, InvestCost=200;

        public int VassalOf(int companion)=>Array.FindIndex(lords,l=>l.hero==companion+1);
        public bool CanInvest(int companion)=>side==House.Free && !unsworn && Fit(companion) && VassalOf(companion)<0 && lords.Length<MostLords;
        public void Invest(int companion,int site)
        {
            if(!CanInvest(companion)){message="Only a companion at your side can be raised, and only under your own banner.";return;}
            if((uint)site>=Sites || places[site].owner!=side || grant[site]>=0 || Capital(site)){message="That land cannot be granted.";return;}
            if(!Pay(InvestCost)) return;
            string name=Notables.Pal(companion);
            int id=lords.Length;
            Array.Resize(ref lords,id+1);
            lords[id]=new Lord(name,House.Free,site,8+heroes[companion].level*2){hero=companion+1,favor=35,At=Map[site]};
            Enroll(companion,false);
            foreach(var l in lords) if(l.house==side && l.hero!=companion+1) l.favor-=2;
            grant[site]=id;fief[site]=false;
            message=$"{name} is now a lord and holds {places[site].name}.";
            Tell(name+" was raised to lord of "+places[site].name+".");
        }
    }
}
