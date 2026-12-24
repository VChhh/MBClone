using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    [Serializable]
    public sealed class Patient
    {
        public int kind, tier, returns;
    }

    public sealed partial class Marches
    {
        // Only fit soldiers live in troops. A patient still takes a place, pay and rations.
        public List<Patient> wounded=new();
        public int ReadyCount=>troops.Total+1;
        public int Size=>ReadyCount+wounded.Count;
        public int Wages
        {
            get
            {
                int extra=troops.riders+troops.mystics;
                foreach(var patient in wounded) if(patient.kind>=2) extra++;
                return Mathf.Max(1,(Size-1)/2+extra);
            }
        }

        public int NextReturn
        {
            get
            {
                int earliest=int.MaxValue;
                foreach(var patient in wounded) earliest=Mathf.Min(earliest,patient.returns);
                return wounded.Count==0?0:earliest;
            }
        }

        bool InfirmaryValid()
        {
            wounded??=new();
            return Size<=50 && wounded.TrueForAll(p=>p!=null && (uint)p.kind<4 && (uint)p.tier<3 &&
                p.returns>day && p.returns-day<=3);
        }

        void Recover()
        {
            for(int i=wounded.Count-1;i>=0;i--)
            {
                var p=wounded[i];
                if(p.returns>day) continue;
                troops.Add(p.kind,1,p.tier==1?1:0,p.tier==2?1:0);
                wounded.RemoveAt(i);
            }
        }

        // Count the garrison and helping lords separately. The third casualty in each
        // group of three survives naturally. Surgeons save additional lives.
        int Casualties(Roster losses,Operation op)
        {
            var field=op==Operation.Lair?Detachment(8,false):op==Operation.Rescue?Detachment(4,false):troops;
            int rescue=(healer?1:0)+craft[2],others=0,fallen=0,survived=0;
            for(int k=0;k<4;k++)
            {
                int here=field[k],help=aid?[k]??0;
                if(here+help==0) continue;
                int hit=Mathf.Min(losses[k],here+help);
                int mine=Mathf.RoundToInt(hit*(float)here/(here+help));
                others+=hit-mine;
                int recruits=field.Recruits(k),veterans=field.veterans[k];
                for(int i=0;i<mine;i++)
                {
                    int tier=i<recruits?0:i<recruits+veterans?1:2;
                    if(tier==2) troops.elites[k]--;
                    if(tier==1) troops.veterans[k]--;
                    troops[k]--;
                    if(++fallen%3!=0)
                    {
                        if(rescue==0) continue;
                        rescue--;
                    }
                    wounded.Add(new Patient{kind=k,tier=tier,returns=day+3});
                    survived++;
                }
            }
            Mourn(others);
            return survived;
        }
    }
}
