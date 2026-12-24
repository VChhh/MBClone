using System;
using System.IO;
using UnityEngine;

namespace Briarwatch
{
    public enum SiteType { Town, Village, Keep }
    public enum TradeGood { Grain, Iron, Silk }
    public enum Operation { Patrol, Claim, Guard }
    [Serializable]
    public sealed class Settlement
    {
        public string name;
        public SiteType type;
        public House owner;
        public int troops, prosperity=1, stock=5;
        public Settlement(string name,SiteType type,House owner,int troops)
        {this.name=name;this.type=type;this.owner=owner;this.troops=troops;}
    }

    // One travel step or rest advances the same economic clock as a battle.
    [Serializable]
    public sealed partial class Marches
    {
        public int version=1, day=1, here, crowns=240, renown, xp, level=1, talents, drill, captives;
        public int courier=-1, due, tax=1, merchant, opposition=5, morale=85, wins;
        public bool scout, healer, marshal;
        public string message="Serve the Tide. Recover the three keeps and unite the valley.";
        public int[] peaceUntil={0,0,0};
        public int[] cargo={6,0,0};
        public int[] purchased={1,1,1};
        public Art art;
        public Loadout gear=new();
        public Roster troops=new(5,2,0,1);
        public Settlement[] places={
            new("Saltmere",SiteType.Town,House.Tide,10),new("Clover",SiteType.Village,House.Tide,5),
            new("Northwatch",SiteType.Keep,House.Tide,12),new("Reed Ford",SiteType.Village,House.Thorn,6),
            new("Ochre Bay",SiteType.Town,House.Thorn,8),new("Red Arch",SiteType.Keep,House.Thorn,13),
            new("Pinecroft",SiteType.Village,House.Ash,7),new("Brasswell",SiteType.Town,House.Ash,10),
            new("Starfall",SiteType.Keep,House.Ash,16)
        };
        public Settlement Site=>places[here];
        public Region Country=>(Region)(here%3);
        public Hour Clock=>(Hour)(day%3);
        public int Size=>troops.Total+1;
        public int Wages=>Mathf.Max(1,troops.Total/2+troops.riders+troops.mystics);
        public bool Home=>Site.owner==House.Tide;
        public bool Safe=>Home || peaceUntil[(int)Site.owner]>day;
        public int Holds
        {
            get
            {
                int n=0;
                foreach(var s in places) if(s.owner==House.Tide && s.type==SiteType.Keep)n++;
                return n;
            }
        }
        public static readonly Vector2[] Map={
            new(-236,126),new(-218,-44),new(-214,-202),new(-24,-150),new(46,18),new(178,-205),
            new(-40,176),new(232,141),new(257,-29)
        };
        public static readonly int[,] Roads={{0,1},{1,2},{2,3},{1,3},{0,6},{6,4},{3,4},{4,5},{3,5},{4,8},{8,5},{6,7},{7,8},{7,4}};
        public static bool Linked(int a,int b)
        {
            for(int i=0;i<Roads.GetLength(0);i++)
                if(Roads[i,0]==a && Roads[i,1]==b || Roads[i,1]==a && Roads[i,0]==b)return true;
            return false;
        }

        void Advance()
        {
            day++;
            int required=(Size+11)/12;
            bool fed=cargo[0]>=required;
            cargo[0]=Mathf.Max(0,cargo[0]-required);
            morale=Mathf.Clamp(morale+(fed?4:-12),0,100);
            if(!fed) message="Short rations. Buy grain at the market to restore morale.";
            if(morale<24)
            {
                for(int i=0;i<4;i++) if(troops[i]>0){troops[i]--;break;}
                message="Low morale. A soldier left to find food.";
            }
            int income=0;
            foreach(var p in places)
            {
                p.stock=Mathf.Min(12,p.stock+1);
                if(p.owner==House.Tide) income+=p.prosperity*tax;
                else if(day%4==0) p.troops=Mathf.Min(30,p.troops+1);
            }
            crowns+=income-Wages;
            if(crowns<0)
            {
                crowns=0;
                for(int i=0;i<4;i++) if(troops[i]>0){troops[i]--;break;}
                message="Insufficient wages. A soldier deserted.";
            }
            merchant=(merchant+1)%places.Length;
            opposition=(opposition+places.Length-1)%places.Length;
            if(day%5==0 && places[opposition].owner==House.Tide && opposition!=0 && peaceUntil[1]<=day)
            {
                var fort=places[opposition];
                fort.troops-=Mathf.Max(1,4+tax);
                if(fort.troops<=0)
                {
                    fort.owner=House.Thorn;
                    fort.troops=6;
                    message=fort.name+" has fallen. Retake it.";
                }
                else message=fort.name+" repelled a raid.";
            }
            Expire();
            if(courier>=0 && day>due){courier=-1; message="The dispatch expired.";}
        }

        public void Travel(int to)
        {
            if(to==here){message="Rested for a day.";Advance();return;}
            if(!Linked(here,to)){message="Choose a location connected by a road.";return;}
            here=to;
            message="Arrived at "+Site.name+".";
            Advance();
            if(here==courier)
            {
                courier=-1;crowns+=90;Gain(55);message="Dispatch delivered. Earned 90 crowns and 55 XP.";
            }
        }

        public void Dispatch()
        {
            if(courier>=0){message="Reach "+places[courier].name+" by day "+due+".";return;}
            courier=(here+4)%places.Length;due=day+5;
            message="Carry the sealed dispatch to "+places[courier].name+" by day "+due+".";
        }

        public int Price(int item)
        {
            int basePrice=12+item*11;
            if((int)Site.type==(item+1)%3)basePrice-=7;
            return Mathf.Max(3,basePrice+(day+here*5+item*3)%7-(merchant==here?3:0)-Mathf.Clamp(standing[here]/10,0,3));
        }

        bool Pay(int cost)
        {
            if(crowns<cost){message="You need "+cost+" crowns.";return false;}
            crowns-=cost;return true;
        }

        public void Trade(int item,bool buy)
        {
            int price=Price(item);
            if(buy)
            {
                if(Site.stock<1){message="The market needs a day to restock.";return;}
                if(!Pay(price))return;
                cargo[item]++;Site.stock--;message="Purchased "+(TradeGood)item+".";
            }
            else
            {
                if(cargo[item]<1){message="None in inventory.";return;}
                cargo[item]--;crowns+=Mathf.Max(1,price-2);message="Sold "+(TradeGood)item+".";
            }
        }

        public void Hire(int kind)
        {
            if(!Safe){message="Negotiate a truce or recruit in friendly territory.";return;}
            if(Size>=50 || Site.stock==0){message="Company full or no volunteers today.";return;}
            if(!Pay(HireCost(kind)))return;
            troops[kind]++;Site.stock--;message="A volunteer joined your company.";
        }
        public static int HireCost(int kind)=>kind switch {0=>12,1=>22,2=>45,_=>38};

        public void Promote(int kind)
        {
            int from=kind==3?1:0;
            if(drill<1 || troops[from]==0){message="Requires one training point and a lower-tier soldier.";return;}
            if(!Pay(10))return;
            drill--;troops[from]--;troops[kind]++;message="Promotion complete.";
        }

        public void Companion(int id)
        {
            if(Has(id)){message="Already travelling with you.";return;}
            if(standing[Notables.Home(id+Notables.Companion)]<20 && !Pay(85))return;
            switch(id){case 0:healer=true;break;case 1:scout=true;break;case 2:warden=true;break;default:sage=true;break;}
            message=id switch {
                0=>"Sela will rescue one casualty per battle.",1=>"Orin improves mounted control and marksmanship.",
                2=>"Bram adds a training point after each victory.",_=>"Vey strengthens your spells."
            };
        }

        public void Diplomacy(House house)
        {
            int i=(int)house;
            if(peaceUntil[i]>day){peaceUntil[i]=0;message="Hostilities resumed.";return;}
            if(!Pay(70))return;
            peaceUntil[i]=day+8;message="Truce with "+house+" for eight days.";
        }

        public void Govern()
        {
            if(!marshal)
            {
                if(renown<30){message="Earn 30 renown in battle to become marshal.";return;}
                marshal=true;message="You now govern the Tide holdings.";return;
            }
            tax=tax%3+1;
            message="Tax rate "+tax+". Higher taxes draw larger raids.";
        }

        public void Fortify()
        {
            if(!Home){message="Only Tide settlements can be improved.";return;}
            if(!Pay(65))return;
            Site.troops+=4;Site.prosperity++;message="Added four defenders and one prosperity.";
        }

        public void Ransom()
        {
            if(captives==0){message="Blunt knockouts can yield prisoners.";return;}
            crowns+=captives*15;captives=0;message="Prisoners exchanged for crowns.";
        }

        public void Equip(int slot,int index)
        {
            int flag=1<<index;
            if((purchased[slot]&flag)==0 && !Pay(25+index*15))return;
            purchased[slot]|=flag;
            if(slot==0)gear.weapon=(Weapon)index;
            else if(slot==1)gear.ranged=(Launcher)index;
            else gear.mail=(Mail)index;
            message="Equipment changed.";
        }

        public void Gain(int value)
        {
            xp+=value;
            while(xp>=level*70){xp-=level*70;level++;talents++;}
        }

        public void Train(int stat)
        {
            if(talents<=0){message="Gain a level to earn a talent.";return;}
            talents--;
            switch(stat){case 0: gear.power++;break;case 1:gear.skill++;break;case 2:gear.focus++;break;default:gear.riding++;break;}
            message="Talent learned.";
        }

        public bool Plan(Operation op,BattlePlan plan)
        {
            if(op==Operation.Claim && Safe){message="Choose hostile territory without a truce.";return false;}
            if(op==Operation.Guard && !Home){message="Defend a Tide settlement.";return false;}
            plan.goal=op==Operation.Guard?Goal.Defend:op==Operation.Claim?
                Site.type==SiteType.Keep?Goal.Siege:Goal.Control:Goal.Rout;
            plan.deploy=drilled;plan.formation=formation;plan.friendlyFire=false;plan.manualBlock=false;
            plan.captain=gear.Copy();
            if(scout){plan.captain.skill+=2;plan.captain.riding+=2;}
            if(sage)plan.captain.focus+=3;
            plan.friends=troops.Copy();
            plan.region=Country;
            plan.hour=Clock;
            plan.allied=House.Tide;
            plan.opposing=Home?House.Thorn:Site.owner;
            int n=op==Operation.Claim?Site.troops:Mathf.Clamp(4+level+day/5,5,32);
            int riders=n/6, archers=n/4, mages=n/8;
            plan.enemies=new Roster(n-riders-archers-mages,archers,riders,mages);
            plan.waves=op==Operation.Guard?1:0;
            plan.difficulty=level>=5?Temper.Elite:Temper.Veteran;
            return true;
        }

        public void Finish(Operation op,bool won,int kills,int prisoners,Roster losses)
        {
            morale=Mathf.Clamp(morale+(won?12:-15),0,100);
            int rescued=healer?1:0;
            for(int i=0;i<4;i++)
            {
                int dead=losses[i];
                if(rescued>0 && dead>0){rescued--;dead--;}
                troops[i]=Mathf.Max(0,troops[i]-dead);
            }
            if(won)
            {
                int bounty=55+10*kills;
                crowns+=bounty;captives+=prisoners;wins++;renown+=10;
                Gain(45+12*kills);drill+=warden?3:2;Fought();Favor(here,3);
                if(op==Operation.Claim){Site.owner=House.Tide;Site.troops=5;}
                if(op==Operation.Guard) Site.troops+=2;
                message=$"Victory   /   +{bounty} crowns   +10 renown   +{(warden?3:2)} training";
            }
            else
            {
                crowns=Mathf.Max(0,crowns-40);
                if(op==Operation.Guard && here!=0)Site.owner=House.Thorn;
                here=0;message="Defeated. The survivors regrouped in Saltmere.";
            }
            Advance();
            if(Holds==3 && marshal)message="The three keeps are united. Your reign continues.";
        }
    }

    public static class Chronicle
    {
        [Serializable] sealed class Record
        {
            public string format;
            public Marches world;
        }

        static string folder;
        // Tests point this at a temporary folder so they never touch a player's saves.
        public static string Folder { get=>folder??Application.persistentDataPath; set=>folder=value; }
        public static string PathFor(int slot)=>Path.Combine(Folder,"Briarwatch-"+slot+".json");
        public static void Save(string path,Marches world)
        {
            string temp=path+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(new Record{format="Briarwatch.1",world=world},true));
            if(File.Exists(path)) File.Replace(temp,path,path+".bak");
            else File.Move(temp,path);
        }
        public static Marches Read(string path)
        {
            var record=JsonUtility.FromJson<Record>(File.ReadAllText(path));
            if (record==null || record.format!="Briarwatch.1" || record.world==null)
                throw new InvalidDataException("Unrecognized campaign format.");
            var state=record.world;
            if(state==null || state.version!=1 || state.places?.Length!=9 || state.troops==null ||
               state.gear==null || state.here<0 || state.here>=9 || state.cargo?.Length!=3 ||
               state.purchased?.Length!=3 || state.peaceUntil?.Length!=3 || state.troops.Total>49 || state.level<1 || state.day<1 || (uint)state.gear.weapon>3 ||
               (uint)state.gear.mail>3 || (uint)state.gear.ranged>2 || (uint)state.art>4 ||
               Array.Exists(state.places,p=>p==null || (uint)p.owner>2) || state.courier>=9 || !state.Sound())
                throw new InvalidDataException("Invalid campaign file.");
            return state;
        }
    }
}
