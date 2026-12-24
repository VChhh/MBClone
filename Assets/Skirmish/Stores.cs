using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Grade { Worn, Plain, Fine, Master }
    public enum Breed { Cob, Courser, Destrier }

    // One piece of loot. Slots: 0 weapon, 1 ranged weapon, 2 armor, 3 horse.
    [Serializable]
    public sealed class Item
    {
        public int slot, index;
        public Grade grade;
        public Item(int slot,int index,Grade grade){this.slot=slot;this.index=index;this.grade=grade;}
        public string Name=>grade+" "+(slot switch {0=>((Weapon)index).ToString(),1=>((Launcher)index).ToString(),
            2=>(Mail)index+" armor",_=>((Breed)index).ToString()});
        public int Value=>(int)((18+index*9)*(grade switch {Grade.Worn=>.5f,Grade.Plain=>1,Grade.Fine=>2.2f,_=>4.5f}))*(slot==3?2:1);
        public bool Valid=>slot is >=0 and <=3 && index>=0 && index<(slot is 1 or 3?3:4) && grade is >=Grade.Worn and <=Grade.Master;
        public static float Scale(Grade g)=>g switch {Grade.Worn=>.9f,Grade.Fine=>1.1f,Grade.Master=>1.22f,_=>1};
    }

    // A companion who fights beside the captain. Falling in battle only costs days of rest.
    [Serializable]
    public sealed class Hero
    {
        public int level=1, xp, rest;
        public bool rides;
        public Loadout gear=new();
        public static Role Job(int id)=>id switch {0=>Role.Mage,1=>Role.Archer,2=>Role.Infantry,_=>Role.Mage};
        public static Hero New(int id)
        {
            var h=new Hero();
            h.gear.Choose(id switch {0=>Calling.Seer,1=>Calling.Hunter,2=>Calling.Warden,_=>Calling.Seer});
            return h;
        }
    }

    // Loot, gear, troop ranks, companions' growth and crime.
    public sealed partial class Marches
    {
        public const int PackSize=12;
        public List<Item> pack=new();
        public Hero[] heroes={Hero.New(0),Hero.New(1),Hero.New(2),Hero.New(3)};
        public int[] craft={0,0,0,0};
        public int[] bounty={0,0,0,0};
        public int thefts, drinkDay, boutDay;
        public static readonly string[] Crafts={"Leadership","Trade","Surgery","Scouting"};

        public bool Fit(int companion)=>Has(companion) && heroes[companion].rest<=0 && Array.IndexOf(governor,companion)<0;

        static readonly string[,,] ranks={
            {{"Levy","Shieldhand","Tideguard"},{"Fowler","Longbow","Stormbow"},{"Outrider","Lancer","Wave knight"},{"Acolyte","Seer","Tidecaller"}},
            {{"Bramble","Reaver","Thornguard"},{"Poacher","Marksman","Hawkeye"},{"Rover","Raider","Iron rider"},{"Hedge mage","Hexer","Bloodbriar"}},
            {{"Ashfoot","Emberguard","Pyre knight"},{"Slinger","Cinderbow","Sunpiercer"},{"Scout","Torchrider","Flame knight"},{"Novice","Pyromancer","Starwarden"}},
            {{"Recruit","Veteran","Champion"},{"Archer","Sharpshooter","Eagle eye"},{"Rider","Horseman","Knight"},{"Student","Mage","Archmage"}}
        };
        public static string RankName(House house,int kind,int tier)=>ranks[(int)house,kind,tier];

        // Prefer the existing line for quick training. The tree permits an explicit
        // choice of source rank even while there are still untrained recruits.
        public void Upgrade(int kind)
        {
            if((uint)kind<4) AdvanceRank(kind,troops.Recruits(kind)>0?0:1,kind);
        }

        public string Stow(Item item)
        {
            if(pack.Count<PackSize){pack.Add(item);return item.Name;}
            crowns+=item.Value/2;
            return item.Name+" (sold)";
        }

        string Spoils(int enemies,bool rich)
        {
            var rng=new System.Random(day*977+wins*131+here);
            var names=new List<string>();
            int n=Mathf.Clamp(1+enemies/9,1,4);
            for(int i=0;i<n;i++)
            {
                int slot=rng.Next(10) switch {<4=>0,<6=>1,<9=>2,_=>3};
                int luck=rng.Next(100)+(rich?18:0)+level*2;
                var grade=luck>=104?Grade.Master:luck>=70?Grade.Fine:luck>=32?Grade.Plain:Grade.Worn;
                names.Add(Stow(new Item(slot,rng.Next(slot is 1 or 3?3:4),grade)));
            }
            return string.Join(", ",names);
        }

        static Item Worn(Loadout g,int slot)=>slot switch {
            0=>new Item(0,(int)g.weapon,g.weaponGrade),1=>new Item(1,(int)g.ranged,g.rangedGrade),
            2=>new Item(2,(int)g.mail,g.mailGrade),_=>new Item(3,(int)g.breed,g.breedGrade)};
        static void Wear(Loadout g,Item item)
        {
            switch(item.slot)
            {
                case 0:
                    g.weapon=(Weapon)item.index;g.weaponGrade=item.grade;
                    if(g.field.chosen)g.field.ClearDuplicate(g.weapon);
                    break;
                case 1:g.ranged=(Launcher)item.index;g.rangedGrade=item.grade;break;
                case 2:g.mail=(Mail)item.index;g.mailGrade=item.grade;break;
                default:g.breed=(Breed)item.index;g.breedGrade=item.grade;break;
            }
        }
        public string Wearing(int slot)=>Worn(gear,slot).Name;
        // Plain gear the captain bought stays owned, so only other pieces return to the pack.
        public bool ReturnsToPack(Loadout g,int slot,bool captain)
        {
            var old=Worn(g,slot);
            bool owned=captain && old.grade==Grade.Plain && (slot==3?old.index==0 || (stable&(1<<old.index))!=0:(purchased[slot]&(1<<old.index))!=0);
            bool issued=!captain && slot!=3 && old.grade==Grade.Plain;
            return !owned && !issued;
        }
        // Changing a field issue can only draw from types bought by the captain.
        public bool IssueWeapon(int hero,int slot,int type)
        {
            if((uint)slot>1 || (uint)type>=(slot==0?4:3) || (purchased[slot]&(1<<type))==0)return false;
            if(hero!= -1 && ((uint)hero>=4 || !Has(hero)))return false;
            var target=hero<0?gear:heroes[hero].gear;
            if(Worn(target,slot).index==type)return false;
            if(pack.Count>=PackSize && ReturnsToPack(target,slot,hero<0))return false;
            ReturnGear(target,slot,hero<0);
            Wear(target,new Item(slot,type,Grade.Plain));
            return true;
        }
        void ReturnGear(Loadout g,int slot,bool captain)
        {
            if(ReturnsToPack(g,slot,captain)) pack.Add(Worn(g,slot));
        }
        public int stable=1;

        // who: -1 for the captain, otherwise a companion.
        public void Use(int index,int who=-1)
        {
            if((uint)index>=pack.Count || who>=0 && !Has(who)) return;
            var item=pack[index];
            var target=who<0?gear:heroes[who].gear;
            pack.RemoveAt(index);
            // A companion without a horse has nothing to hand back.
            if(who<0 || item.slot!=3 || heroes[who].rides) ReturnGear(target,item.slot,who<0);
            if(who>=0 && item.slot==3) heroes[who].rides=true;
            Wear(target,item);
            message=(who<0?"You":Notables.Name(Notables.Companion+who))+" equipped: "+item.Name+".";
        }
        public void Sell(int index)
        {
            if((uint)index>=pack.Count) return;
            if(Away()) return;
            if(!Welcome){message="Nobody here will trade with you.";return;}
            var item=pack[index];
            pack.RemoveAt(index);
            crowns+=item.Value+craft[1]*2;message=$"Sold {item.Name} for {item.Value+craft[1]*2}.";
        }
        public void BuyHorse(int breed)
        {
            if((stable&(1<<breed))==0 && (Away() || !Pay(60+breed*45))) return;
            stable|=1<<breed;
            if(gear.breed!=(Breed)breed || gear.breedGrade!=Grade.Plain) ReturnGear(gear,3,true);
            gear.breed=(Breed)breed;gear.breedGrade=Grade.Plain;
            message="You now ride a "+(Breed)breed+".";
        }
        // A town smith can bring plain or worn gear up to fine. Master work must be won.
        public void Reforge(int slot)
        {
            var item=Worn(gear,slot);
            if(Away()) return;
            if(Site.type!=SiteType.Town || !Welcome){message="Find a smith in a friendly town.";return;}
            if(item.grade>=Grade.Fine){message="The smith cannot improve on this.";return;}
            if(!Pay(80)) return;
            item.grade++;Wear(gear,item);message="The smith returned a "+item.Name+".";
        }

        void Schooling(int kills)
        {
            for(int i=0;i<4;i++)
            {
                if(!Fit(i)) continue;
                var h=heroes[i];
                h.xp+=20+2*kills;
                while(h.xp>=h.level*60 && h.level<12)
                {
                    h.xp-=h.level*60;h.level++;
                    if(i is 0 or 3) h.gear.focus++;
                    else
                    {
                        h.gear.power++;h.gear.skill++;
                        if(h.level%2==0)h.gear.focus++;
                    }
                    Tell(Notables.Name(Notables.Companion+i)+" reached level "+h.level+".");
                }
            }
        }
        public void Injured(int companion)=>heroes[companion].rest=4;

        // Crime. A bounty of 100 closes that house's settlements to the company, the player's own house included.
        public bool Wanted(House h)=>bounty[(int)h]>=100;
        public bool Welcome=>Safe && !Wanted(Site.owner);
        public void Steal()
        {
            if(Away()) return;
            if(Site.owner==House.Free || fief[here] || Home && Ruler){message="These people answer to you. Raise the tax if you need crowns.";return;}
            if(Wanted(Site.owner)){message="Every stall has a guard now. Pay your fine first.";return;}
            thefts++;
            if(Site.stock<1){message="The stalls are empty.";return;}
            if(Chance(50+thefts)<45+craft[3]*8+(scout?10:0))
            {
                Site.stock--;int item=(day+here)%Goods;cargo[item]++;Favor(here,-3);
                message="Nobody saw you take a load of "+((TradeGood)item).ToString().ToLowerInvariant()+".";
                return;
            }
            Favor(here,-10);bounty[(int)Site.owner]+=40;
            // One's own house takes it personally.
            if(Home){renown=Mathf.Max(0,renown-3);foreach(var l in lords) if(l.house==side) l.favor-=3;}
            message=$"Caught. House {Site.owner} wants {bounty[(int)Site.owner]} crowns from you.";
        }
        public void PayFine()
        {
            if(Away()) return;
            int i=(int)Site.owner;
            if(bounty[i]<=0 || !Pay(bounty[i])) return;
            bounty[i]=0;message="Your name is clear with House "+Site.owner+".";
        }
        void Pillage()
        {
            int take=45+Site.prosperity*20;
            crowns+=take;cargo[0]+=3;
            Site.prosperity=Mathf.Max(1,Site.prosperity-1);
            bounty[(int)Site.owner]+=120;
            Favor(here,-30);
            foreach(var l in lords) if(l.house==Site.owner) l.favor-=10;
            message=$"You stripped {Site.name}.   +{take} crowns, +3 grain.   House {Site.owner} wants you caught.";
            Tell("You raided "+Site.name+".");
        }

        // Tavern and tournament.
        public void Drink()
        {
            if(Away()) return;
            if(drinkDay==day){message="They have had enough for one night.";return;}
            if(!Pay(15)) return;
            drinkDay=day;morale=Mathf.Min(100,morale+10+craft[0]*2);message="The company sang badly and slept well.   +10 morale";
        }
        public void Mercenary()
        {
            if(Away()) return;
            if(Size>=Limit){message=Full;return;}
            if(swords[here]<1){message="Nobody in here is for hire. Ask again in a few days.";return;}
            if(!Pay(48)) return;
            swords[here]--;
            int kind=(day+here)%3;
            troops.Add(kind,1,1,0);message="Hired: "+RankName(House.Free,kind,1)+".";
        }
        // Veterans for hire: a few in towns, one elsewhere, and a new face every fourth day.
        public int[] swords=Sellswords();
        static int Blades(SiteType type)=>type==SiteType.Town?3:1;
        static int[] Sellswords(){var a=new int[Sites];for(int i=0;i<Sites;i++) a[i]=i is 0 or 4 or 7?3:1;return a;}
        public string Rumor()
        {
            for(int k=0;k<lords.Length;k++)
            {
                int i=(day+k)%lords.Length;
                if(lords[i].held==0 && lords[i].house!=side){Note(lords[i]);return $"{lords[i].name} of House {lords[i].house} was seen near {places[lords[i].at].name} with about {(lords[i].men+2)/5*5} men.";}
            }
            return news.Count>0?news[0]:"Quiet roads. Nobody trusts them.";
        }
        public bool Tournament=>!afield && Site.type==SiteType.Town && Welcome && day>=boutDay && (day+here)%3!=0;
        void Medal(bool won,int rounds)
        {
            boutDay=day+4;
            crowns+=rounds*25;renown+=rounds*2;Gain(rounds*20);
            if(won)
            {
                var prize=new Item((day+here)%3,(day*3+here)%3,Grade.Master);
                message=$"Champion of {Site.name}!   +75 crowns, +6 renown, {Stow(prize)}";
                Favor(here,8);Tell("You won the tournament in "+Site.name+".");
            }
            else message=$"Out after {rounds} win{(rounds==1?"":"s")}.   +{rounds*25} crowns";
            Advance();
        }

        bool Stocked()
        {
            pack??=new();news??=new();
            pack.RemoveAll(i=>i==null || !i.Valid);
            if(lords?.Length!=9 || Array.Exists(lords,l=>l==null || (uint)l.at>=Sites || (uint)l.house>3) || pacts?.Length!=3 || fief?.Length!=Sites || swords?.Length!=Sites ||
               craft?.Length!=4 || bounty?.Length!=4 || heroes?.Length!=4 || Array.Exists(heroes,h=>h?.gear==null)) return false;
            foe=foe is >=0 and <9?foe:-1;prisoner=prisoner is >=0 and <9?prisoner:-1;spouse=spouse is >=0 and <9?spouse:-1;
            if(!gear.field.Valid || Array.Exists(heroes,h=>!h.gear.field.Valid))return false;
            troops.Resize(49);gear.Check();
            foreach(var h in heroes) h.gear.Check();
            return (uint)side<=3;
        }
    }
}
