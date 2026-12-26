using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public Band Runaways=>raid>=0 && raid<bands.Count && bands[raid].Deserters?bands[raid]:null;

        // Move the person, including any kit issued on their last deployment.
        void LeaveRanks(Roster from,int post,Vector2 origin)
        {
            RollCall();
            int k=0;
            while(k<4 && from[k]==0)k++;
            if(k==4)return;
            int t=from.Recruits(k)>0?0:from.veterans[k]>0?1:2;
            var s=roll.FindLast(v=>v.post==post && v.returns<=day && v.Matches(k,t));
            if(s==null)return;
            roll.Remove(s);
            Shift(from,new Roster(0,0),k,t,1);
            if(s.arms==null)
            {
                s.arms=formation[k].Outfit(t);
                if(!drilled && !s.arms.field.chosen)HouseArms.Issue(s.arms,s.Job,s.house,t,s.number);
                s.arms.focus+=Loadout.RankFocus(s.house,t);
                s.arms.skill+=3*t;s.arms.power+=2*t;
            }
            s.post=0;s.fell=false;
            var band=bands.Find(b=>b.Deserters && b.men<BattlePlan.Most && (b.At-origin).sqrMagnitude<65*65 && b!=Runaways);
            if(band==null)
            {
                var at=Vector2.Lerp(origin,Map[Nearest(here,i=>i!=here)],.08f);
                band=new Band{At=LandAt(at)==Land.Deep?origin:at};
                Wander(band,bands.Count);
                bands.Add(band);
            }
            band.deserters.Add(s);band.men=band.deserters.Count;band.calm=day+1;
        }

        void FaceDeserters(BattlePlan plan,Band b)
        {
            plan.runaways=b;
            if(b==null)return;
            b.deserters.Sort((a,c)=>a.kind==c.kind?c.tier.CompareTo(a.tier):a.kind.CompareTo(c.kind));
            plan.opposing=b.deserters[0].house;
            plan.enemies=new Roster(0,0);
            foreach(var s in b.deserters)
            {
                s.fell=false;
                plan.enemies.Add(s.kind,1,s.tier==1?1:0,s.tier==2?1:0);
            }
            plan.relief=null;
            faced=against=plan.enemies.Total;
        }
    }

    public sealed partial class Skirmish
    {
        void DeserterLosses(bool retain)
        {
            var b=Plan.runaways;
            if(b==null)return;
            foreach(var u in units)
                if(u.Runaway!=null)u.Runaway.fell=!u.Alive;
            if(retain)b.Reduce(b.men-b.deserters.FindAll(s=>s.fell).Count);
        }
    }
}
