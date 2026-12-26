using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    [Serializable]
    public sealed class MusterRoll
    {
        public int site,until,full;
        public Roster men;
        public bool mourned;
    }

    public sealed partial class Marches
    {
        public List<MusterRoll> militia=new();
        public int[] musterAgain=new int[Sites];
        public int MilitiaCount
        {
            get{int n=0;foreach(var roll in militia)n+=roll.men.foot;return n;}
        }
        public int Volunteers(int site)=>3+places[site].prosperity*2;
        public int HarvestCost=>Time==Season.Autumn?9:4;
        public MusterRoll Serving(int site)=>militia.Find(m=>m.site==site);
        public bool MayCall(int site)=>site==here && !afield && !Barred && Rules(site) &&
            !Burned(site) && day>=musterAgain[site] && Serving(site)==null;
        public void CallMilitia(int site)
        {
            if(!MayCall(site)){message="The militia cannot answer.";return;}
            int n=Volunteers(site);
            militia.Add(new MusterRoll{site=site,full=n,until=day+8,men=new Roster(n,0)});
            loyal[site]=Mathf.Max(0,loyal[site]-HarvestCost);
            musterAgain[site]=day+20;
            message=$"Militia called   /   {n} men   /   Until day {day+8}";
        }
        void CountMilitiaLosses()
        {
            foreach(var m in militia)
            {
                if(m.mourned || m.men.foot*2>m.full)continue;
                loyal[m.site]=Mathf.Max(0,loyal[m.site]-8);
                m.mourned=true;
                Tell(places[m.site].name+"   /   Heavy militia losses   /   -8 loyalty");
            }
            militia.RemoveAll(m=>m.men.foot==0);
        }
        void Homecoming()
        {
            for(int i=militia.Count-1;i>=0;i--)
            {
                var m=militia[i];
                if(m.until>day && places[m.site].owner==side)continue;
                Tell(places[m.site].name+"   /   Militia returned home   /   "+m.men.foot+" men");
                militia.RemoveAt(i);
            }
        }
        void RestoreMilitia()
        {
            militia??=new();
            if(musterAgain?.Length!=Sites)musterAgain=new int[Sites];
            for(int i=0;i<Sites;i++)musterAgain[i]=Mathf.Clamp(musterAgain[i],0,day+20);
            var seen=new HashSet<int>();
            militia.RemoveAll(m=>m==null || (uint)m.site>=Sites || m.men==null || m.men.foot<=0 ||
                m.men.foot>m.full || m.full>100 || m.until<=day || m.until>day+8 ||
                places[m.site].owner!=side || !seen.Add(m.site));
            foreach(var m in militia)
            {
                m.men=new Roster(m.men.foot,0);
                musterAgain[m.site]=Mathf.Max(musterAgain[m.site],m.until+12);
            }
        }
    }

    public sealed partial class BattleHud
    {
        void MilitiaPage(int site)
        {
            var w=World;
            var m=w.Serving(site);
            var p=Page("Militia",Middle,0,0,858,492);
            Write(p,-46,w.places[site].name+"   /   Militia",28);
            Write(p,-105,m==null?$"{w.Volunteers(site)} recruits   /   8 days   /   -{w.HarvestCost} loyalty":
                $"{m.men.foot} men   /   Until day {m.until}",21,Accent);
            Wrap(p,-201,"Recruits eat with the company but draw no wages and take no places. Their home earns nothing while they serve. Calling them during harvest costs more loyalty. Losing half costs another eight.",18,Cream,720,134);
            int after=(w.Size+w.MilitiaCount+w.Volunteers(site)+w.captives/2+w.herd/2+11)/12;
            Write(p,-294,$"With you   /   {w.MilitiaCount} militia   /   Daily food {w.Rations}"+(w.MayCall(site)?"   /   After call "+after:""),18);
            Write(p,-345,w.day<w.musterAgain[site]?"Available on day "+w.musterAgain[site]:w.MayCall(site)?"Ready to serve":"Return here when it is safe to call them up.",17,Quiet);
            Button(p,"Back",Top,-184,-418,300,WorldPage);
            if(w.MayCall(site))Button(p,"Call up the militia",Top,155,-418,322,()=>Change(()=>w.CallMilitia(site)),true);
        }
    }
}
