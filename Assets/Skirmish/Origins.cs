using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Past { Soldier, Merchant, Hunter, Scholar, Noble }

    // Who the captain is, and how hard the campaign should be.
    public sealed partial class Marches
    {
        public Temper trial=Temper.Veteran;
        public string captain="Captain";
        public Past past;
        public bool begun;
        public int banner;
        public static readonly string[] Banners={"4E8A4A","C78A2C","3F6FB5","B5508C","56636E","8A5A3C"};
        public string Shade(House h)=>h==House.Free?Banners[banner]:BattlePlan.Color(h);
        public bool Fresh=>!begun && day==1 && wins==0;
        public float Harm=>trial switch {Temper.Recruit=>.6f,Temper.Elite=>1.25f,_=>1};
        public static string TrialName(Temper t)=>t switch {Temper.Recruit=>"Gentle",Temper.Elite=>"Harsh",_=>"Fair"};
        public static string TrialUse(Temper t)=>t switch {
            Temper.Recruit=>"You take 40% less damage. Enemies are fewer and fight simply.",
            Temper.Elite=>"You take 25% more damage. Enemies are more numerous and always skilled.",
            _=>"The intended balance."};
        int Odds(int n)=>trial switch {Temper.Recruit=>Mathf.CeilToInt(n*.8f),Temper.Elite=>Mathf.CeilToInt(n*1.2f),_=>n};
        public static string PastUse(Past p)=>p switch {
            Past.Soldier=>"+1 power, two veterans",Past.Merchant=>"+120 crowns, +1 trade",Past.Hunter=>"+2 weapon skill, a crossbow",
            Past.Scholar=>"+2 focus",_=>"+10 renown, +1 riding"};

        public void Begin(int luck=0)
        {
            if(begun) return;
            begun=true;
            fate=luck;Settle();Acquaint();
            if(unsworn){side=House.Free;message="No banner, no orders. The valley pays well for a good company.";}
            captain=Clean(captain);
            switch(past)
            {
                case Past.Soldier: gear.power++;troops.veterans[0]=Mathf.Min(2,troops.foot); break;
                case Past.Merchant: crowns+=120;craft[1]++; break;
                case Past.Hunter: gear.skill+=2;purchased[1]|=1<<(int)Launcher.Crossbow;gear.ranged=Launcher.Crossbow; break;
                case Past.Scholar: gear.focus+=2; break;
                default: renown+=10;gear.riding++; break;
            }
            RollCall();
        }
        static string Clean(string name)
        {
            name=(name??"").Trim();
            return name.Length==0?"Captain":name.Length>16?name.Substring(0,16):name;
        }
        bool Known()
        {
            captain=Clean(captain);banner=Mathf.Clamp(banner,0,Banners.Length-1);
            trial=BattlePlan.Known(trial);past=BattlePlan.Known(past);
            // Campaigns that began before the guide existed do not need it.
            if(learned==Lesson.None && day>12) learned=Lesson.All;
            return true;
        }
    }

    public sealed partial class Skirmish
    {
        // One line about a save slot, without loading it as the current campaign.
        public string Preview(int slot)
        {
            return Describe(Chronicle.PathFor(slot));
        }
        static string Describe(string path)
        {
            if(!File.Exists(path)) return "Empty";
            try{var w=Chronicle.Read(path);return $"{w.captain}   /   day {w.day}   /   {(w.unsworn?"independent":w.side==House.Free?"own banner":"House "+w.side)}";}
            catch(Exception){return "Cannot be read";}
        }
        // The previous campaign stays in the slot's backup file until the next save.
        public void Anew(int slot)
        {
            ChooseSlot(slot);
            SaveProblem=null;
            World=new Marches();
        }
    }

    public sealed partial class BattleHud
    {
        void SlotsPage(int confirm=0)
        {
            Overlay=true;
            var r=Page("Campaigns",Middle,0,0,900,520);
            Write(r,-48,"CAMPAIGNS",32);
            for(int i=1;i<=3;i++)
            {
                int slot=i;
                string about=battle.Preview(slot);
                float y=-140-(i-1)*84;
                Button(r,$"{slot}    /    {about}",Top,-110,y,620,()=>{battle.ChooseSlot(slot);tab=0;WorldPage();},battle.Slot==slot);
                if(about!="Empty") Button(r,confirm==slot?"Really?":"Start over",Top,315,y,190,()=>
                {
                    if(confirm!=slot){SlotsPage(slot);return;}
                    battle.Anew(slot);tab=0;WorldPage();
                });
            }
            Write(r,-390,confirm>0?"Starting over replaces this campaign at the next save.":"Choose a campaign to continue, or an empty slot for a new one.",16,confirm>0?Accent:Quiet);
            Button(r,"Saved copies",Top,-160,-460,300,()=>CopiesPage());
            Button(r,"Back",Top,160,-460,300,WorldPage);
        }

        // Shown once, before the first day of a campaign.
        void OriginPage()
        {
            Overlay=true;
            var w=World;var g=w.gear;
            var r=Page("New campaign",Middle,0,0,1000,640);
            Write(r,-44,"WHO ARE YOU?",32);
            var box=Box(r,Top,0,-108,460,48,"19353F");
            box.name="Name";
            box.GetComponent<Image>().raycastTarget=true;
            var text=Label(box,Middle,0,0,430,44,20,Cream);
            text.supportRichText=false;
            var field=box.gameObject.AddComponent<InputField>();
            field.textComponent=text;field.characterLimit=16;field.text=w.captain;
            field.onValueChanged.AddListener(v=>w.captain=v);
            void Row(int row,string title,string value,Action next,string about)
            {
                float y=-170-row*56;
                Label(r,Top,-370,y,200,50,17,Accent).text=title;
                Slim(Button(r,value,Top,-140,y,250,()=>{next();OriginPage();}),50);
                Label(r,Top,240,y,460,50,15,Quiet).text=about;
            }
            Row(0,"Background",w.past.ToString(),()=>w.past=Next(w.past),Marches.PastUse(w.past));
            Row(1,"Difficulty",Marches.TrialName(w.trial),()=>w.trial=(Temper)(((int)w.trial+1)%3),Marches.TrialUse(w.trial));
            string[] skins={"Fair","Tan","Brown","Dark","Olive"},hairs={"Brown","Black","Red","Grey"};
            Row(2,"Allegiance",w.unsworn?"Independent":"House Tide",()=>w.unsworn=!w.unsworn,w.unsworn?"At peace with everyone. Sell your sword to any house, or swear to one later.":"Serve the Tide and follow its story from the first day.");
            Row(3,"Skin",g.skin<0?"Any":skins[g.skin],()=>g.skin=g.skin>=4?-1:g.skin+1,"");
            Row(4,"Hair",g.hair<0?"Any":hairs[g.hair],()=>g.hair=g.hair>=3?-1:g.hair+1,"Take the helm off under Armor pieces to show it.");
            Row(5,"Beard",g.beard==1?"Yes":"No",()=>g.beard=g.beard==1?0:1,"");
            Row(6,"Banner","Change color",()=>w.banner=(w.banner+1)%Marches.Banners.Length,"On your cloak, and later your army.");
            Box(r,Top,14,-506,34,34,Marches.Banners[w.banner]);
            Button(r,"Other campaigns",Top,-240,-580,320,()=>SlotsPage());
            Button(r,"Begin",Top,200,-580,440,()=>{w.Begin(UnityEngine.Random.Range(1,100000));battle.SaveWorld();WorldPage();},true);
        }
    }
}
