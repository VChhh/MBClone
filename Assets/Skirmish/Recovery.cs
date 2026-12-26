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
        public int ReadyCount=>troops.Total+1+SwornCount(true);
        public int Size=>troops.Total+1+wounded.Count+SwornCount();
        public int Wages
        {
            get
            {
                int extra=troops.riders+troops.mystics;
                foreach(var patient in wounded) if(patient.kind>=2) extra++;
                int due=(Size-1)/2+extra+PayAbroad;
                float saved=.02f*Helps(Office.Quartermaster);
                return Mathf.Max(1,Perked(Perk.Paymaster)?Mathf.CeilToInt(due*(.9f-saved)):Mathf.CeilToInt(due*(1-saved)));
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
            return Size<=MostMen && wounded.TrueForAll(p=>p!=null && (uint)p.kind<4 && (uint)p.tier<3 &&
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
            var field=op==Operation.Lair?Detachment(8,false):op==Operation.Rescue?Detachment(4,false):op==Operation.Manhunt?Detachment(3,false):troops;
            int rescue=(FreeCompanion(0)?1:0)+Helps(Office.Surgeon)+craft[2]+(Perked(Perk.FieldMedic)?2:0),others=0,fallen=0,survived=0;
            Array.Clear(buried,0,12);Array.Clear(patched,0,12);
            for(int k=0;k<4;k++)
            {
                int here=field[k],help=aid?[k]??0;
                if(here+help==0) continue;
                int hit=Mathf.Min(losses[k],here+help);
                int mine=Mathf.RoundToInt(hit*(float)here/(here+help));
                int others0=hit-mine;
                foreach(var (home,sent) in kin)
                {
                    int part=Mathf.Min(others0,Mathf.RoundToInt((hit-mine)*(float)sent[k]/Mathf.Max(1,help)));
                    others0-=part;Fall(home,k,part);
                }
                others+=others0;
                int[] left={field.Recruits(k),field.veterans[k],field.elites[k]};
                for(int i=0;i<mine;i++)
                {
                    int tier=CasualtyTier(k,left);
                    left[tier]--;
                    if(tier==2) troops.elites[k]--;
                    if(tier==1) troops.veterans[k]--;
                    troops[k]--;
                    if(++fallen%3!=0)
                    {
                        if(rescue==0){FallenRecord(k,tier,0);buried[k*3+tier]++;continue;}
                        rescue--;
                    }
                    int until=day+(Perked(Perk.Splints)?2:3);
                    FallenRecord(k,tier,until);
                    wounded.Add(new Patient{kind=k,tier=tier,returns=until});
                    patched[k*3+tier]++;survived++;
                }
            }
            int graves=0;foreach(int n in buried) graves+=n;
            if(graves>=4 && graves*5>=Size) Feel(Act.Mourning,8);
            Mourn(others);CountMilitiaLosses();
            return survived;
        }
    }
}
