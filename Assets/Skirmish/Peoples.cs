using System;
using UnityEngine;

namespace Briarwatch
{
    // Volunteers belong to the people of the place they come from, and stay what they are in the company.
    // Soldiers are not followed one by one: the company knows how many of each kind come from where.
    public sealed partial class Marches
    {
        // Every soldier of the company, the wounded and everyone posted elsewhere included. House * 4 + kind.
        public int[] roots=new int[16];

        int Own(int kind)
        {
            int n=troops[kind];
            foreach(var p in wounded) if(p.kind==kind) n++;
            foreach(var r in posted) n+=r[kind];
            foreach(var p in parties) n+=p.men[kind];
            return n;
        }
        int Rooted(int kind){int n=0;for(int h=0;h<4;h++) n+=roots[h*4+kind];return n;}
        // Puts the count right after soldiers came, went or changed their trade.
        // Losses fall on the largest group. Newcomers belong to the given people.
        public void Blend(House people)
        {
            var moved=new int[4];
            for(int k=0;k<4;k++)
                for(int over=Rooted(k)-Own(k);over>0;over--)
                {
                    int most=0;
                    for(int h=1;h<4;h++) if(roots[h*4+k]>roots[most*4+k]) most=h;
                    roots[most*4+k]--;moved[most]++;
                }
            for(int k=0;k<4;k++)
                for(int few=Own(k)-Rooted(k);few>0;few--)
                {
                    int from=(int)people;
                    for(int h=0;h<4;h++) if(moved[h]>0){from=h;moved[h]--;break;}
                    roots[from*4+k]++;
                }
        }
        // Whose soldiers most of a division are. They give its ranks their names.
        public House Kin(int kind)
        {
            Blend(side);
            int most=(int)side;
            for(int h=0;h<4;h++) if(roots[h*4+kind]>roots[most*4+kind]) most=h;
            return (House)most;
        }
        // Where the soldiers of a division come from, or nothing as long as they all share one home.
        public string Mix(int kind)
        {
            Blend(side);
            string text="";int peoples=0;
            for(int h=0;h<4;h++) if(roots[h*4+kind]>0){peoples++;text+=(text==""?"":"   ")+PeopleName((House)h)+" "+roots[h*4+kind];}
            return peoples<2?"":text;
        }
        public static string PeopleName(House house)=>house==House.Free?"Free folk":house.ToString();

        // The peoples on the field: one's own soldiers as they are, and helpers from the house one serves.
        void Marshal(BattlePlan plan)
        {
            Blend(side);
            var mix=new int[16];
            for(int k=0;k<4;k++)
            {
                int all=Rooted(k),mine=plan.friends[k]-(aid?[k]??0);
                for(int h=0;h<4;h++) mix[h*4+k]=all==0?0:roots[h*4+k]*mine*8/all;
                mix[(int)side*4+k]+=(aid?[k]??0)*8;
            }
            foreach(var (home,sent) in kin)
                if(Paid(home) is {} hired) for(int k=0;k<4;k++){mix[hired.people*4+k]+=sent[k]*8;mix[(int)side*4+k]-=sent[k]*8;}
            mix[(int)side*4]-=plan.volunteers.Count*8;
            plan.mix=mix;
        }

        bool Rooted()
        {
            if(roots?.Length!=16 || Array.Exists(roots,n=>n<0)) roots=new int[16];
            Blend(side);
            return true;
        }
    }

    public sealed partial class Skirmish
    {
        // The people a soldier of the player's army belongs to. The golden step spreads them evenly through the ranks.
        House People(int kind,int index)
        {
            if(Plan.mix?.Length!=16) return Plan.allied;
            int all=0;
            for(int h=0;h<4;h++) all+=Plan.mix[h*4+kind];
            if(all==0) return Plan.allied;
            float at=(index*.618034f+.31f)%1*all;
            for(int h=0;h<4;h++) if((at-=Plan.mix[h*4+kind])<0) return (House)h;
            return Plan.allied;
        }
        // Nobody likes to march against home.
        const int Reluctance=10;
        // A company in ordinary spirits fights with a full heart.
        const int Heart=15;
        int Mood(Fighter u)=>Mathf.Clamp(World.morale+Heart-(u.Folk==Plan.opposing && u.Folk!=Plan.allied?Reluctance:0),5,100);
    }
}
