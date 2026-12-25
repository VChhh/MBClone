using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // A band of professionals under its own captain. It belongs to whoever pays.
    [Serializable]
    public sealed class FreeCompany
    {
        public string name, captain;
        // The house whose people most of them are, the town they wait in, and how many they are at full strength.
        public int people, at, full;
        public Roster men;
        // 0: free. 1: rides with the player. Otherwise the lord who pays, plus two.
        public int hired, until;
        public FreeCompany(){}
        public FreeCompany(string name,string captain,House people,int at,Roster men)
        {
            this.name=name;this.captain=captain;this.people=(int)people;this.at=at;this.men=men;full=men.Total;
            for(int k=0;k<4;k++){men.elites[k]=men[k]/5;men.veterans[k]=men[k]-men.elites[k];}
        }
    }

    public sealed partial class Marches
    {
        public const int CompanyBase=250, Enlistment=10, HeadPrice=8;
        public FreeCompany[] companies=Formed();
        static FreeCompany[] Formed()=>new[]{
            new FreeCompany("The Grey Lances","Captain Hesper",House.Thorn,4,new Roster(6,4,14,0)),
            new FreeCompany("The Nine Bells","Captain Oswin",House.Tide,15,new Roster(20,10,0,0)),
            new FreeCompany("The Lamplighters","Captain Zadie",House.Ash,21,new Roster(12,6,0,8))
        };
        public int Hireling(FreeCompany c)=>HeadPrice*c.men.Total;
        public IEnumerable<int> Followers()
        {
            for(int i=0;i<companies.Length;i++) if(companies[i].hired==1) yield return CompanyBase+i;
            if(cause>0) yield return ClaimBase+cause-1;
        }

        void Freebooters()
        {
            for(int i=0;i<companies.Length;i++)
            {
                var c=companies[i];
                if(c.hired==1)
                {
                    if(c.men.Total<3){Discharge(c);Tell(c.name+" are too few to go on and have left you.");}
                    else if(day>=c.until){Discharge(c);Tell(c.name+" have served their time and left you.");}
                    continue;
                }
                if(c.hired>1)
                {
                    var l=lords[c.hired-2];
                    if(day<c.until && l.held==0 && l.men>0) continue;
                    // Whoever is left goes looking for the next purse.
                    int left=l.held>0?c.full/3:Mathf.Clamp(l.men-6,0,c.men.Total);
                    if(l.held==0) l.men-=left;
                    Shrink(c,Mathf.Max(4,left));Discharge(c);
                    continue;
                }
                if(c.men.Total<c.full+Mathf.Min(12,day/20) && day%2==0){int kind=(day+i)%4;c.men.Add(c.men[kind]>0?kind:0,1,1,0);}
                if(day%10==i*3) c.at=towns[(Array.IndexOf(towns,c.at)+1+Fortune(1600+i,towns.Length-1))%towns.Length];
            }
        }
        static void Shrink(FreeCompany c,int to){for(int k=0;k<4 && c.men.Total>to;k++) c.men[k]-=Mathf.Min(c.men[k],c.men.Total-to);}
        void Discharge(FreeCompany c){c.hired=0;int town=Nearest(here,Town);c.at=town<0?0:town;}

        // A house that gathers its lords buys help if it can find any.
        void HireSwords(int lead)
        {
            var l=lords[lead];
            if(Fortune(1650+(int)l.house,100)>=55) return;
            for(int k=0;k<companies.Length;k++)
            {
                var c=companies[(k+day/12)%companies.Length];
                if(c.hired!=0 || c.men.Total<10 || AtWar(places[c.at].owner,l.house)) continue;
                c.hired=lead+2;c.until=day+Enlistment;l.men+=c.men.Total;
                Tell($"{l.name} has hired {c.name}, {c.men.Total} men.");
                return;
            }
        }
        // The men on the field, and the fallen, are counted like any party of the company.
        FreeCompany Paid(Roster men)=>Array.Find(companies,c=>c.hired==1 && c.men==men);

        string CompanyTitle(FreeCompany c)=>$"{c.name}   /   {c.men.Total} men   /   "+(c.hired==1?"With you until day "+c.until:"For hire");
        Speech Bargain(FreeCompany c)
        {
            var s=new Speech();
            int price=Hireling(c);
            if(c.hired==1)
            {
                s.Line=c.until-day>3?"You pay, we ride. So far I have no complaints.":"Our days are nearly up. A purse would fix that.";
                s.Add($"Stay ten days longer.   {price} crowns",()=>
                {
                    if(c.until-day>Enlistment){message="One promise at a time.";return;}
                    if(Pay(price)){c.until+=Enlistment;message="Then we go where you go.";}
                });
                s.Add("I have no more work for you.",()=>{Discharge(c);message="A pity. You know where to find us.";});
                return s;
            }
            s.Line=$"{c.men.Total} men, none of them green. We do not swear oaths. We sign for ten days and we keep our word.";
            s.Add($"Ride with me for ten days.   {price} crowns",()=>
            {
                if(Array.Exists(companies,o=>o.hired==1)){message="We do not share a purse with another company.";return;}
                if(c.men.Total<8){message="There are not enough of us left. Come back when I have found some more.";return;}
                if(!Pay(price)) return;
                c.hired=1;c.until=day+Enlistment;
                message="Signed. They feed themselves and march behind you.";
                Tell("You hired "+c.name+".");
            });
            s.Add("Who paid you last?",()=>message=Rumor());
            return s;
        }

        bool Enlisted()
        {
            if(companies==null || companies.Length!=3 || Array.Exists(companies,c=>c?.men==null || string.IsNullOrEmpty(c.name))) companies=Formed();
            int mine=0;
            foreach(var c in companies)
            {
                c.men.Resize(60);c.people=Mathf.Clamp(c.people,0,3);
                if(!Town(c.at)) c.at=0;
                if(c.hired<0 || c.hired>1 && c.hired-2>=lords.Length || c.hired==1 && mine++>0) c.hired=0;
            }
            return true;
        }
    }
}
