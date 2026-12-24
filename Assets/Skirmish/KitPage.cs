using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class BattleHud
    {
        // Subjects are the captain, four divisions, then the four companions.
        // Editing the unit issue does not turn on deployment or change orders.
        void KitPage(bool campaign,int subject=0,int selected=1,int tier=0)
        {
            var plan=battle.Plan;
            int division=subject-1,hero=subject-5;
            var section=subject is >=1 and <=4?(campaign?World.formation:plan.formation)[division]:null;
            var gear=section!=null?section.Outfit(tier):hero>=0?World.heroes[hero].gear:campaign?World.gear:plan.captain;
            Role role=subject==0?Role.Captain:hero>=0?Hero.Job(hero):division switch
            {
                0=>Role.Infantry,1=>Role.Archer,2=>Role.Cavalry,_=>Role.Mage
            };
            int bonus=section!=null?Loadout.RankFocus(campaign?World.side:plan.allied,tier):
                campaign && subject==0 && World.sage?3:0;
            int power=gear.MagicPower(role,bonus);
            var kit=gear.field.Resolve(role,gear.weapon,power,subject==0?(campaign?World.art:plan.art):Art.Ember);
            void Again(int slot)=>KitPage(campaign,subject,slot,tier);
            void Save()
            {
                gear.field=kit.Resolve(role,gear.weapon,power);
                if(section!=null)section.Issue(tier,gear);
                if(subject==0)
                {
                    if(campaign)World.art=kit.opening;
                    else battle.SelectArt(kit.opening);
                }
                if(campaign)battle.SaveWorld();
                else plan.Store();
                Again(selected);
            }

            bool CanIssue(int slot,int type)
            {
                if(!campaign)return true;
                if(section!=null)return World.Issued(slot,type,division);
                return (World.purchased[slot]&(1<<type))!=0;
            }
            void Replace(int slot,int type)
            {
                if(campaign && section==null)
                {
                    if(!World.IssueWeapon(subject==0?-1:hero,slot,type))return;
                }
                else if(slot==0)gear.weapon=(Weapon)type;
                else gear.ranged=(Launcher)type;
                Save();
            }
            string Name(int who)=>who==0?"Captain":who<5?DivisionName(who-1):Notables.Name(Notables.Companion+who-5);
            var r=Page(campaign?"Campaign kit":"Custom kit",Middle,0,0,1150,664);
            Button(r,"Back",Top,-468,-46,152,()=>{if(campaign)WorldPage();else Setup();});
            Label(r,Top,-58,-46,608,56,25,Accent).text="FIELD EQUIPMENT   /   "+Name(subject);
            if(campaign && section!=null)
                Slim(Button(r,"Rank   /   "+Marches.RankName(World.side,division,tier),Top,405,-46,273,
                    ()=>KitPage(true,subject,selected,(tier+1)%3)),46);
            else Label(r,Top,405,-46,273,44,17,Cream).text="Magic power "+power;
            for(int i=0;i<(campaign?9:5);i++)
            {
                int n=i;
                if(n>=5 && !World.Has(n-5))continue;
                Slim(Button(r,Name(n),Top,n<5?(n-2)*216:(n-6.5f)*216,n<5?-108:-162,204,
                    ()=>KitPage(campaign,n),subject==n),45);
            }
            if(!campaign || World.Officers==0)
                Write(r,-162,"Armor and mounts are worn separately. The first slot holds a melee weapon.",16,Quiet);
            Box(r,Top,0,-198,1080,2,"31535C");
            string ItemName(Carry item)=>item==Carry.Launcher?gear.ranged.ToString():item.ToString();
            for(int i=0;i<FieldKit.Slots;i++)
            {
                int n=i;
                string label=i==0?gear.weapon.ToString():ItemName(kit[i]);
                Button(r,"Item "+(i+1)+"   /   "+label,Top,-405+270*i,-244,255,()=>Again(n),selected==i);
            }

            void Choice(int col,int row,string text,Action action,bool current)
            {
                float x=-405+270*col,y=-325-57*row;
                if(action!=null)Slim(Button(r,text,Top,x,y,255,action,current),48);
                else Label(r,Top,x,y,250,44,16,current?Accent:Quiet).text=text;
            }
            if(selected<4)
            {
                bool full=campaign && section==null && World.pack.Count>=Marches.PackSize &&
                    World.ReturnsToPack(gear,selected==0?0:1,subject==0);
                if(selected==0)
                {
                    for(int i=0;i<4;i++)
                    {
                        int n=i;
                        bool worn=(int)gear.weapon==i;
                        bool ready=!full && !worn && CanIssue(0,n);
                        Choice(n,0,((Weapon)n).ToString(),ready?()=>Replace(0,n):null,worn);
                    }
                    if(campaign)Write(r,-382,full?"Make room in your pack first.":"Use the Captain page to purchase more equipment types.",16,Quiet);
                }
                else
                {
                    for(int i=0;i<8;i++)
                    {
                        var item=(Carry)i;
                        bool on=kit[selected]==item;
                        bool allowed=item is Carry.Empty or Carry.Ammunition || kit.Count(item)==0 || on;
                        if(item>=Carry.Sword)
                            allowed&=FieldKit.Melee(item)!=gear.weapon && CanIssue(0,(int)FieldKit.Melee(item));
                        Choice(i%4,i/4,ItemName(item),allowed?()=>{kit[selected]=item;Save();}:null,on);
                    }
                }
                if(selected>0 && kit[selected]==Carry.Launcher)
                {
                    for(int i=0;i<3;i++)
                    {
                        int n=i;
                        if((int)gear.ranged==i || !CanIssue(1,n) || full)continue;
                        Slim(Button(r,"Ranged   /   "+(Launcher)n,Top,-345+i*240,-440,225,()=>Replace(1,n)),42);
                    }
                }
                int shots=kit.Capacity(gear.ranged,gear.calling);
                if(campaign && section!=null)Label(r,Top,390,-607,295,42,16,Accent).text="Magic power "+power;
                Label(r,Top,383,-440,302,46,16,shots==0 && kit.Count(Carry.Launcher)>0?Accent:Quiet).text=
                    shots==0 && kit.Count(Carry.Launcher)>0?"Add ammunition to shoot.":"Ammunition   /   "+shots;
            }
            else
            {
                for(int i=0;i<5;i++)
                {
                    var spell=(Art)i;
                    bool first=selected==4;
                    bool on=(first?kit.opening:kit.reserve)==spell;
                    bool available=Arts.Allowed(spell,power);
                    float x=(i-2)*215;
                    if(available)
                        Button(r,spell.ToString(),Top,x,-330,202,()=>
                        {
                            if(kit.Prepare(selected-4,spell,power))Save();
                        },on);
                    else
                    {
                        var locked=Box(r,Top,x,-330,202,56,"152F39");
                        Write(locked,-28,spell+"   /   Locked",16,Quiet);
                    }
                    Label(r,Top,x,-386,194,38,15,available?Quiet:Accent).text="Requires power "+Arts.Required(spell)+"   /   "+Arts.Cost(spell)*(gear.Has(Perk.Thrift)?4:5)/5+" MP";
                }
                Write(r,-437,(section!=null && campaign?"Magic power "+power+"   /   ":"")+"Selecting the other equipped spell swaps the two slots.",17,Accent);
            }
            Box(r,Top,0,-479,1080,2,"31535C");
            Button(r,"Spell 1   /   "+kit.opening,Top,-357,-532,334,()=>Again(4),selected==4);
            Button(r,"Spell 2   /   "+kit.reserve,Top,0,-532,334,()=>Again(5),selected==5);
            if(subject!=0)Button(r,"Casting   /   "+(kit.casting?"On":"Off"),Top,357,-532,334,
                ()=>{kit.casting=!kit.casting;Save();},kit.casting);
            else Label(r,Top,357,-532,336,56,17,Quiet).text=battle.Controls.Name("Art")+"   /   Next spell";
            Write(r,-609,campaign && battle.SaveProblem!=null?battle.SaveProblem:
                selected>=4 && subject==0?"Focus increases magic power. Only equipped spells can be cast.":
                selected>=4 && section!=null && campaign?"Switch rank above to equip veterans and elites. Higher ranks gain magic power.":
                subject==0?"Repeat the melee control to draw another blade. Shields require a sword or axe.":
                campaign && section!=null && selected<4?"Hold fire also stops spellcasting.":
                "Soldiers use their own ammunition. Hold fire also stops spellcasting.",16,Quiet,62);
        }
    }
}
