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
        public Roster Copy() => (Roster)MemberwiseClone();
        public Role At(int i) => i < foot ? Role.Infantry : i < foot+bows ? Role.Archer :
            i < foot+bows+riders ? Role.Cavalry : Role.Mage;
        public int this[int index]
        {
            get => index switch { 0=>foot, 1=>bows, 2=>riders, _=>mystics };
            set
            {
                int n = Mathf.Max(0,value);
                switch(index){ case 0: foot=n; break; case 1: bows=n; break; case 2: riders=n; break; default: mystics=n; break; }
            }
        }
        public void Resize(int limit)
        {
            for (int i=0;i<4;i++) this[i]=this[i];
            for (int i=3;i>=0 && Total>limit;i--) this[i]-=Total-limit;
        }
    }

    [Serializable]
    public sealed class BattlePlan
    {
        public Roster friends = new(), enemies = new(4,2);
        public Loadout captain = new();
        public House allied = House.Tide, opposing = House.Thorn;
        public Goal goal;
        public Region region;
        public Temper difficulty = Temper.Veteran;
        public int waves;
        public bool manualBlock, friendlyFire;
        public CompanySetup[] formation=CompanySetup.Standard();
        public bool deploy;
        public Art art;
        public Hour hour;
        public int MaxSide => Mathf.Max(friends.Total + 1,enemies.Total);
        public static string Color(House house) => house switch {
            House.Tide => Models.Guard, House.Thorn => Models.Raider, _ => "83519E"
        };
        public void Validate()
        {
            goal=Known(goal);region=Known(region);difficulty=Known(difficulty);art=Known(art);hour=Known(hour);
            allied=Known(allied);opposing=Known(opposing);
            captain.weapon=Known(captain.weapon);captain.ranged=Known(captain.ranged);
            captain.mail=Known(captain.mail);captain.calling=Known(captain.calling);captain.crest=Mathf.Clamp(captain.crest,0,2);
            if(formation?.Length!=4 || Array.Exists(formation,f=>f==null)) formation=CompanySetup.Standard();
            for(int i=0;i<4;i++) formation[i].Check((Group)(i+1));
            friends.Resize(49); enemies.Resize(50);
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
