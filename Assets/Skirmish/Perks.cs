using System;
using UnityEngine;

namespace Briarwatch
{
    // Four for each of the eight skills, in the order Marches.Train counts them. The first pair opens
    // at three points and the second at six. The captain takes one of each pair, for good.
    public enum Perk
    {
        HeavyHands, Stout, ShieldBreaker, Bulwark,
        QuickHands, SteadyAim, Duelist, DeepQuiver,
        Wellspring, Thrift, Unbroken, WideGrace,
        Saddleborn, Fleet, Lancer, HorseArcher,
        Recruiter, Inspiring, Banneret, Paymaster,
        Haggler, Caravaneer, PackTrain, Assessor,
        FieldMedic, Splints, Bonesetter, IronWill,
        Pathfinder, FarSight, NightOwl, Forager
    }

    public sealed partial class Marches
    {
        public const int PerkCount=32;
        public static readonly string[] Skills={"Power","Weapon skill","Focus","Riding","Leadership","Trade","Surgery","Scouting"};
        static readonly (string name,string effect)[] gifts={
            ("Heavy hands","Heavy blows +15%"),("Stout","+15 health"),("Shield breaker","Double damage to shields"),("Bulwark","Shield lasts twice as long"),
            ("Quick hands","Swings 8% faster"),("Steady aim","Shots +10%"),("Duelist","Parried enemies reel longer"),("Deep quiver","40% more shots"),
            ("Wellspring","Mana returns 50% faster"),("Thrift","Spells cost 20% less"),("Unbroken","Hits do not break your focus"),("Wide grace","Mend and Rally reach 14 m"),
            ("Saddleborn","Horse takes 25% less"),("Fleet","Your horse is 8% faster"),("Lancer","Couched lance +25%"),("Horse archer","No sway in the saddle"),
            ("Recruiter","Hiring costs 25% less"),("Inspiring","+5 morale for each victory"),("Banneret","4 more soldiers follow you"),("Paymaster","Wages 10% lower"),
            ("Haggler","Goods sell for 1 more"),("Caravaneer","Caravans earn 10 more"),("Pack train","Wagons hold 12 more"),("Assessor","Loot sells for 25% more"),
            ("Field medic","Saves 2 more after a battle"),("Splints","Wounded return a day sooner"),("Bonesetter","Companions rest 2 days"),("Iron will","Break off with 60% health"),
            ("Pathfinder","Marches 6% faster"),("Far sight","Sight on the map +30"),("Night owl","+20% to slip away"),("Forager","No food eaten every third day")
        };
        public static string PerkName(Perk p)=>gifts[(int)p].name;
        public static string PerkEffect(Perk p)=>gifts[(int)p].effect;
        public static int PerkSkill(Perk p)=>(int)p/4;
        public static int PerkNeeds(Perk p)=>(int)p%4<2?3:6;
        static Perk Twin(Perk p)=>(Perk)((int)p^1);

        public int Skill(int stat)=>stat switch {0=>gear.power,1=>gear.skill,2=>gear.focus,3=>gear.riding,_=>craft[stat-4]};
        public bool Perked(Perk p)=>gear.Has(p);
        public bool CanTake(Perk p)=>(uint)p<PerkCount && !Perked(p) && !Perked(Twin(p)) && Skill(PerkSkill(p))>=PerkNeeds(p);
        // Pairs the captain could choose from now.
        public int PerksWaiting
        {
            get{int n=0;for(int i=0;i<PerkCount;i+=2) if(CanTake((Perk)i)) n++;return n;}
        }
        public void Take(Perk p)
        {
            if(!CanTake(p)){message="That perk is out of reach.";return;}
            gear.perks|=1<<(int)p;
            message="Perk learned.";
        }

        // A damaged or edited save keeps only what the captain's skills allow.
        void PerksValid()
        {
            int kept=gear.perks;
            gear.perks=0;
            for(int i=0;i<PerkCount;i++) if((kept&(1<<i))!=0 && CanTake((Perk)i)) gear.perks|=1<<i;
            foreach(var h in heroes) h.gear.perks=0;
            if(fitted?.Length!=3) fitted=new[]{2,1,2};
            for(int i=0;i<3;i++) fitted[i]&=7;
        }

        // Types of head, hand and leg armor the captain has bought, one bit each.
        public int[] fitted={2,1,2};
        public static int PiecePrice(int index)=>15+index*25;
        public void Fasten(int slot,int index)
        {
            if(slot is <4 or >6 || (uint)index>2) return;
            if(pack.Count>=PackSize && ReturnsToPack(gear,slot,true)){message="Make room in your pack first.";return;}
            int flag=1<<index;
            if((fitted[slot-4]&flag)==0 && !Pay(PiecePrice(index))) return;
            fitted[slot-4]|=flag;
            ReturnGear(gear,slot,true);
            Wear(gear,new Item(slot,index,Grade.Plain));
            message="Equipment changed.";
        }
    }

    public sealed partial class BattleHud
    {
        void PerkPage()
        {
            var w=World;
            var r=MarketPanel("Perks","PERKS",WorldPage);
            Write(r,-128,"Three points in a skill open the first pair and six the second. You can take one of each pair, and you keep it.",16,Quiet);
            for(int s=0;s<8;s++)
            {
                float y=-176-s*52;
                Label(r,Top,-478,y,190,48,17,Accent).text=Marches.Skills[s]+"   "+w.Skill(s);
                for(int k=0;k<4;k++)
                {
                    var p=(Perk)(s*4+k);
                    bool has=w.Perked(p),open=w.CanTake(p);
                    float x=-262+k*224+(k>1?10:0);
                    string text=Marches.PerkName(p)+"\n"+Marches.PerkEffect(p);
                    if(has || open) Slim(Button(r,text,Top,x,y,218,()=>{if(open) AtCounter(()=>w.Take(p),PerkPage);},has),48);
                    else
                    {
                        var box=Box(r,Top,x,y,218,48,"15323D");
                        Label(box,Middle,0,0,212,46,14,Quiet).text=text;
                    }
                }
            }
            Write(r,-604,battle.SaveProblem??w.message,17,Accent,60);
        }

        void PiecePage()
        {
            var w=World;
            var r=MarketPanel("Armor pieces","HEAD, HANDS AND LEGS",WorldPage);
            Write(r,-134,"Each piece takes its number off a hit to that part. Gloves guard the arms, so they help against blows to the body.",16,Quiet);
            string[] titles={"HEAD","HANDS","LEGS"};
            for(int part=0;part<3;part++)
            {
                int slot=part+4;
                var row=Box(r,Top,0,-214-part*114,1080,106,"19353F");
                Label(row,Middle,-430,18,190,40,18,Accent).text=titles[part];
                Label(row,Middle,-430,-20,190,44,15,Quiet).text=w.Wearing(slot);
                for(int i=0;i<3;i++)
                {
                    int n=i;
                    var piece=new Item(slot,i,Grade.Plain);
                    bool owned=(w.fitted[part]&(1<<i))!=0,on=w.Wearing(slot)==piece.Name;
                    Button(row,Item.Pieces[part,i]+"\n"+(owned?"Protects "+Armory.Guard(slot,i,Grade.Plain):$"Protects {Armory.Guard(slot,i,Grade.Plain)}   /   {Marches.PiecePrice(i)} crowns"),
                        Middle,-190+i*244,0,232,()=>AtCounter(()=>w.Fasten(slot,n),PiecePage),on);
                }
            }
            Button(r,"Helm    "+(w.gear.helm?"On":"Off"),Top,-140,-548,262,()=>AtCounter(()=>w.gear.helm=!w.gear.helm,PiecePage));
            Button(r,"Boots    "+(w.gear.boots?"On":"Off"),Top,140,-548,262,()=>AtCounter(()=>w.gear.boots=!w.gear.boots,PiecePage));
            Write(r,-612,battle.SaveProblem??w.message,17,Accent,60);
        }
    }
}
