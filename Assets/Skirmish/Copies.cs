using System;
using System.IO;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Saved copies of a campaign. The slot's own file always holds the latest state. Copies let the player go back.
    public sealed partial class Skirmish
    {
        // 0 is made before each battle and 1 every fifth day. The player makes the others.
        public const int Copies=8, OwnCopies=2;
        int kept=-1;

        public bool Archive(int copy)
        {
            if(World==null || (uint)copy>=Copies) return false;
            try{Chronicle.Save(Chronicle.CopyFor(Slot,copy),World);return true;}
            catch(Exception e)
            {
                Debug.LogWarning("The copy was not saved. "+e.Message);
                if(copy>=OwnCopies) SaveProblem="The campaign could not be saved. Check the free space on your disk.";
                return false;
            }
        }
        void ArchiveByDay()
        {
            if(World.day%5!=0 || World.day==kept || World.Fresh) return;
            kept=World.day;
            Archive(1);
        }
        public bool Revert(int copy)
        {
            if(OnExpedition || (uint)copy>=Copies) return false;
            try{World=Chronicle.Read(Chronicle.CopyFor(Slot,copy));}
            catch(Exception){return false;}
            World.message="You went back to day "+World.day+".";
            kept=World.day;
            return SaveWorld();
        }
        public string PreviewCopy(int copy)=>Describe(Chronicle.CopyFor(Slot,copy));
    }

    public sealed partial class BattleHud
    {
        // confirm: 1 + copy to load, or minus that to overwrite.
        void CopiesPage(int confirm=0)
        {
            Overlay=true;
            var r=Page("Saved copies",Middle,0,0,1000,660);
            Write(r,-44,"SAVED COPIES",32);
            Write(r,-86,"This campaign saves itself as you play. Make copies here to come back to.",16,Quiet);
            for(int i=0;i<Skirmish.Copies;i++)
            {
                int copy=i;
                string about=battle.PreviewCopy(copy);
                bool empty=about=="Empty",own=copy>=Skirmish.OwnCopies;
                float y=-136-i*54;
                Label(r,Top,-388,y,190,48,16,Accent).text=copy==0?"Before a battle":copy==1?"Every fifth day":"Copy "+(copy-Skirmish.OwnCopies+1);
                Label(r,Top,-40,y,490,48,16,empty?Quiet:Cream).text=about;
                if(own) Slim(Button(r,confirm==-1-copy?"Really?":"Save here",Top,282,y,142,()=>
                {
                    if(!empty && confirm!=-1-copy){CopiesPage(-1-copy);return;}
                    if(battle.Archive(copy)) World.message="Copy saved.";
                    CopiesPage();
                }),46);
                if(!empty) Slim(Button(r,confirm==1+copy?"Really?":"Load",Top,424,y,126,()=>
                {
                    if(confirm!=1+copy){CopiesPage(1+copy);return;}
                    if(battle.Revert(copy)){tab=0;WorldPage();}
                    else CopiesPage();
                }),46);
            }
            Write(r,-566,confirm>0?"Loading a copy replaces your current progress.":confirm<0?"Saving here replaces this copy.":battle.SaveProblem??"",16,Accent);
            Button(r,"Back",Top,0,-614,300,()=>SlotsPage());
        }
    }
}
