using UnityEngine;

namespace Briarwatch
{
    // Parts of a melee weapon. 0 is the ordinary blade or grip.
    public static class Parts
    {
        public static readonly string[] Blades={"Standard","Long","Broad"}, Grips={"Standard","Quick","Weighted"};
        public static readonly string[] BladeUse={"The usual shape","Reach +0.25 m, damage -4%, slower","Damage +10%, much slower"},
            GripUse={"The usual balance","Swings 8% faster, damage -4%","Heavy blows +12%, slower"};
        public static string Prefix(int blade,int grip)=>(blade>0?Blades[blade]+" ":"")+(grip>0?Grips[grip]+" ":"");
        public static void Fit(ref WeaponData tool,int blade,int grip)
        {
            float light=1,heavy=1,time=1;
            if(blade==1){tool.length+=.25f;light=heavy=.96f;time=1.06f;}
            if(blade==2){light=heavy=1.1f;time=1.1f;}
            if(grip==1){light*=.96f;heavy*=.96f;time*=.92f;}
            if(grip==2){heavy*=1.12f;time*=1.04f;}
            tool.light=Mathf.RoundToInt(tool.light*light);
            tool.heavy=Mathf.RoundToInt(tool.heavy*heavy);
            tool.recovery*=time;
        }
    }

    // Orders for arms. A garrison takes any plain or better weapons of the right kind out of the pack.
    public sealed partial class Marches
    {
        bool Suits(Item item,Contract c)=>item.slot==0 && item.index==c.item && item.grade>=Grade.Plain;
        public int Fitting(Contract c)=>pack.FindAll(i=>Suits(i,c)).Count;
        static string Arm(int weapon)=>((Weapon)weapon).ToString().ToLowerInvariant()+"s";
        void HandOver(Contract c)
        {
            for(int n=0;n<c.amount;n++)
            {
                int cheapest=-1;
                for(int i=0;i<pack.Count;i++) if(Suits(pack[i],c) && (cheapest<0 || pack[i].Value<pack[cheapest].Value)) cheapest=i;
                pack.RemoveAt(cheapest);
            }
            Settle(c);
        }
    }
}
