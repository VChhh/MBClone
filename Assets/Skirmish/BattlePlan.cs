using System;
using System.IO;
using UnityEngine;

namespace Briarwatch
{
    [Serializable]
    public sealed class Roster
    {
        public int foot, bows, riders, mystics;
        public int Total => foot + bows + riders + mystics;
        public Roster(int foot = 3,int bows = 2,int riders = 0,int mystics = 0)
        {
            this.foot=foot; this.bows=bows; this.riders=riders; this.mystics=mystics;
        }
        // Soldiers above the lowest rank. Recruits are the first to be lost.
        public int[] veterans=new int[4], elites=new int[4];
        public int Recruits(int kind)=>this[kind]-veterans[kind]-elites[kind];
        public Roster Copy()
        {
            var r=(Roster)MemberwiseClone();
            r.veterans=(int[])veterans.Clone();r.elites=(int[])elites.Clone();
            return r;
        }
        public void Add(int kind,int count,int veteran,int elite)
        {
            this[kind]+=count;veterans[kind]+=veteran;elites[kind]+=elite;
        }
        // Rank of soldier i, in the order used by At.
        public int TierAt(int i)
        {
            for(int kind=0;kind<4;kind++)
            {
                if(i<this[kind]) return i<elites[kind]?2:i<elites[kind]+veterans[kind]?1:0;
                i-=this[kind];
            }
            return 0;
        }
        public Role At(int i) => i < foot ? Role.Infantry : i < foot+bows ? Role.Archer :
            i < foot+bows+riders ? Role.Cavalry : Role.Mage;
        public int this[int index]
        {
            get => index switch { 0=>foot, 1=>bows, 2=>riders, _=>mystics };
            set
            {
                int n = Mathf.Max(0,value);
                switch(index){ case 0: foot=n; break; case 1: bows=n; break; case 2: riders=n; break; default: mystics=n; break; }
                elites[index]=Mathf.Clamp(elites[index],0,n);
                veterans[index]=Mathf.Clamp(veterans[index],0,n-elites[index]);
            }
        }
        public void Resize(int limit)
        {
            if(veterans?.Length!=4) veterans=new int[4];
            if(elites?.Length!=4) elites=new int[4];
            for (int i=0;i<4;i++) this[i]=this[i];
            for (int i=3;i>=0 && Total>limit;i--) this[i]-=Total-limit;
        }
    }

    [Serializable]
    public sealed class BattlePlan
    {
        // The most people on one side of the field at once, the captain included.
        public const int Most=100;
        public Roster friends = new(), enemies = new(4,2);
        public Loadout captain = new();
        public House allied = House.Tide, opposing = House.Thorn;
        public Goal goal;
        public Region region;
        public Temper difficulty = Temper.Veteran;
        public int waves;
        public bool manualBlock, friendlyFire;
        public CompanySetup[] formation=CompanySetup.Standard();
        public bool deploy,inspect;
        public Art art;
        public Hour hour;
        public Weather weather;
        [NonSerialized] public Band runaways;
        // Set by the campaign for one battle.
        [NonSerialized] public System.Collections.Generic.List<(int id,Hero hero)> heroes=new();
        // Lords who take the field in person.
        [NonSerialized] public System.Collections.Generic.List<(int id,string name,bool foe)> lords=new();
        [NonSerialized] public int prowess;
        [NonSerialized] public System.Collections.Generic.List<House> volunteers=new();
        // Enemies and allies who do not fit on the field at first.
        [NonSerialized] public Roster relief, support;
        [NonSerialized] public bool arena;
        // How good the rival in the practice yard is.
        [NonSerialized] public int yard;
        // The allied side starts behind its own wagons and stakes.
        [NonSerialized] public bool camp,waylay,singleCombat,refused;
        [NonSerialized] public Lane[] rows;
        [NonSerialized] public bool flankShock=true;
        [NonSerialized] public Lists lists;
        [NonSerialized] public Season season=Season.Summer;
        // Somebody inside has left the small gate open.
        [NonSerialized] public bool door;
        public bool raidWorks;
        [NonSerialized] public float harm=1, gate=1;
        [NonSerialized] public Engines engines=Engines.All;
        // The defenders' engine on the gatehouse, and whether houses stand behind the wall.
        [NonSerialized] public bool ballista=true, town;
        // How much of the old stretch of wall still stands, and whether there is a hall to fight for behind it.
        [NonSerialized] public float wall=1;
        [NonSerialized] public bool hall=true,street=true;
        // Which piece of country the battle is fought over. The same place always looks the same.
        [NonSerialized] public int ground;
        [NonSerialized] public int vantage;
        [NonSerialized] public int relievingLord=-1;
        [NonSerialized] public Traveler caravan;
        [NonSerialized] public Band robbers;
        // How many of each people march on the player's side, for each kind of soldier: house * 4 + kind.
        [NonSerialized] public int[] mix;
        // Color of soldiers who fight under the player's own banner.
        [NonSerialized] public string livery;
        public bool Walled=>goal is Goal.Siege or Goal.Hold;
        public int MaxSide => Mathf.Max(friends.Total + 1,enemies.Total);
        public static string Color(House house) => house switch {
            House.Tide => Models.Guard, House.Thorn => Models.Raider, House.Ash => "83519E", _ => "4E8A4A"
        };
        public void Validate()
        {
            goal=Known(goal);region=Known(region);difficulty=Known(difficulty);art=Known(art);hour=Known(hour);weather=Known(weather);
            allied=Known(allied);opposing=Known(opposing);
            captain.Check();
            captain.field=captain.field.Resolve(Role.Captain,captain.weapon,captain.MagicPower(Role.Captain),art);
            art=captain.field.opening;
            if(formation?.Length!=4 || Array.Exists(formation,f=>f==null)) formation=CompanySetup.Standard();
            for(int i=0;i<4;i++) formation[i].Check((Group)(i+1));
            friends.Resize(Most-1); enemies.Resize(Most);
            if (enemies.Total == 0) enemies.foot=1;
            if (opposing==allied) opposing = (House)(((int)allied+1)%3);
            waves=Mathf.Clamp(waves,0,3);
        }
        public static T Known<T>(T value) where T:struct,Enum=>Enum.IsDefined(typeof(T),value)?value:default;

        // Custom battle choices persist between battles. Losing them is harmless, so failures are silent.
        static string Saved=>Path.Combine(Chronicle.Folder,"Briarwatch-setup.json");
        public void Store()
        {
            try{File.WriteAllText(Saved,JsonUtility.ToJson(this,true));}
            catch(Exception e){Debug.LogWarning("Custom battle settings were not saved. "+e.Message);}
        }
        public static BattlePlan Recall()
        {
            try
            {
                if(!File.Exists(Saved)) return null;
                var plan=JsonUtility.FromJson<BattlePlan>(File.ReadAllText(Saved));
                plan?.Validate();
                return plan;
            }
            catch(Exception){return null;}
        }
    }
}
