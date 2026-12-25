using System;
using UnityEngine;

namespace Briarwatch
{
    // What sets a melee weapon apart, beyond the numbers in the Armory.
    [Flags]
    public enum Trait
    {
        None=0,
        Thrusts=1,      // Only ever thrusts.
        Braces=2,       // Stops a charging horse when held ready.
        Couches=4,      // Works as a lance at a gallop.
        Sweeps=8,       // Light blows reach everyone in the arc, too.
        Backstabs=16,   // Double damage from behind.
        Ripostes=32,    // More damage to an enemy who reels.
        Crushes=64,     // Ignores half of the armor.
        Wraps=128,      // Reaches around a raised guard.
        Reaps=256,      // Returns part of the damage as health.
        Channels=512,   // Strengthens the wielder's spells.
        Burns=1024,
        Chills=2048,
        Storms=4096,    // Lightning leaps to a second enemy.
        Splits=8192     // Double damage to shields.
    }

    // The order matches the Weapon enum. Damage, reach and speed are in the BriarwatchArmory asset.
    public readonly struct Pattern
    {
        public readonly Trait trait;
        public readonly int track, price, worth, iron, wood;
        public readonly string note;
        public Pattern(Trait trait,int track,int price,int worth,int iron,int wood,string note)
        {
            this.trait=trait;this.track=track;this.price=price;this.worth=worth;this.iron=iron;this.wood=wood;this.note=note;
        }
    }

    // Everything about a ranged weapon. Damage is for the captain, troop for a soldier.
    public readonly struct Missile
    {
        public readonly int damage, troop, bundle, track, price, worth;
        public readonly float speed, reload, rest;
        public readonly Wound wound;
        public readonly bool thrown;
        public readonly string note;
        public Missile(int damage,int troop,float speed,float reload,float rest,int bundle,Wound wound,bool thrown,int track,int price,int worth,string note)
        {
            this.damage=damage;this.troop=troop;this.speed=speed;this.reload=reload;this.rest=rest;this.bundle=bundle;
            this.wound=wound;this.thrown=thrown;this.track=track;this.price=price;this.worth=worth;this.note=note;
        }
    }

    public static class Weaponry
    {
        // Families of weapons, in the order of the campaign's practice records.
        const int Blades=0, Poles=1, Hammers=2, Axes=3, Bows=4, Crossbows=5, Thrown=6;
        public static readonly string[] Families={"Blades","Polearms","Hammers","Axes","Bows","Crossbows and wands","Thrown weapons"};

        static readonly Pattern[] melee={
            new(Trait.None,Blades,25,18,2,1,"Quick, with room for a shield."),
            new(Trait.Thrusts|Trait.Braces|Trait.Couches,Poles,40,27,1,2,"Stops horses when braced. Couch it at a gallop."),
            new(Trait.None,Hammers,55,36,2,1,"Knocks people down, and takes prisoners alive."),
            new(Trait.None,Axes,70,45,1,2,"Slower than a sabre and stronger."),
            new(Trait.Thrusts|Trait.Braces,Poles,60,34,1,2,"Keeps a shield up behind a long point. Stops horses when braced."),
            new(Trait.Sweeps,Blades,110,62,3,1,"Every swing reaches all enemies in front of you."),
            new(Trait.Braces,Poles,105,60,2,2,"Cuts and thrusts from behind the first rank. Stops horses when braced."),
            new(Trait.Backstabs,Blades,35,22,1,1,"Very quick and short. Double damage from behind."),
            new(Trait.Ripostes,Blades,95,54,2,1,"Half as much damage again to an enemy who reels."),
            new(Trait.Crushes,Hammers,75,43,2,1,"Ignores half of the armor. Takes prisoners alive."),
            new(Trait.Wraps,Hammers,90,50,2,1,"The chain swings around a raised guard."),
            new(Trait.Sweeps|Trait.Reaps,Poles,240,130,3,2,"Magic. Sweeps, and returns a fifth of the damage as health."),
            new(Trait.Channels,Poles,190,104,1,3,"Magic. Spells hit 20% harder and mana returns faster while you hold it."),
            new(Trait.Burns,Blades,230,125,3,1,"Magic. The enemy burns for three seconds."),
            new(Trait.Chills,Axes,210,115,2,2,"Magic. The enemy is slowed for four seconds."),
            new(Trait.Storms|Trait.Crushes,Hammers,260,140,4,1,"Magic. Lightning leaps from the enemy you hit to the next one.")
        };

        static readonly Missile[] missiles={
            new(48,12,35,.68f,2.35f,18,Wound.Pierce,false,Bows,25,18,"Loses force in the rain."),
            new(70,19,49,1.75f,3.15f,12,Wound.Pierce,false,Crossbows,40,27,"Slow, strong, and rain does not matter."),
            new(60,16,23,.82f,2.65f,8,Wound.Pierce,true,Thrown,55,36,"Short range. Comes with its first bundle."),
            new(62,16,44,1.05f,2.95f,14,Wound.Pierce,false,Bows,85,48,"Strong and flat. It cannot be used on horseback. Loses force in the rain."),
            new(30,9,40,.4f,1.6f,24,Wound.Pierce,false,Crossbows,120,68,"Looses bolt after bolt. Each one is weak."),
            new(36,10,33,.6f,2.2f,26,Wound.Blunt,true,Thrown,30,19,"Stones are easy to find. Takes prisoners alive."),
            new(66,18,21,.95f,2.8f,6,Wound.Cut,true,Thrown,70,40,"Heavy and short. Splits shields."),
            new(30,9,29,.36f,1.5f,16,Wound.Pierce,true,Thrown,45,27,"Fast to throw, for close work."),
            new(52,16,17,1.5f,3.6f,4,Wound.Fire,true,Thrown,110,64,"Bursts into flame where it lands."),
            new(44,12,26,1.1f,3,3,Wound.Cut,true,Thrown,210,115,"Magic. Cuts through three enemies and flies back to your hand."),
            new(42,11,38,.85f,2.6f,14,Wound.Frost,false,Bows,220,120,"Magic. Slows whoever it hits, and guards do not stop it."),
            new(38,10,46,.62f,2.2f,20,Wound.Fire,true,Crossbows,230,125,"Magic. The sparks fly straight, and guards do not stop them.")
        };

        public static int Melee=>melee.Length;
        public static int Ranged=>missiles.Length;
        public const int FirstMagicBlade=(int)Weapon.Soulscythe, FirstMagicMissile=(int)Launcher.Chakram;

        public static Pattern Of(Weapon weapon)=>melee[(int)weapon];
        public static Missile Of(Launcher launcher)=>missiles[(int)launcher];
        public static bool Has(this Weapon weapon,Trait trait)=>(melee[(int)weapon].trait&trait)!=0;
        // Slot 0 is melee and slot 1 is ranged, as in the pack.
        public static int Kinds(int slot)=>slot==0?melee.Length:missiles.Length;
        public static bool Magic(int slot,int index)=>index>=(slot==0?FirstMagicBlade:FirstMagicMissile);
        public static int Price(int slot,int index)=>slot==0?melee[index].price:missiles[index].price;
        public static int Worth(int slot,int index)=>slot==0?melee[index].worth:missiles[index].worth;
        public static string Note(int slot,int index)=>slot==0?melee[index].note:missiles[index].note;

        // One piece of loot in seven comes from a mage's workshop.
        public static int Find(System.Random rng,int slot)
        {
            int magic=slot==0?FirstMagicBlade:FirstMagicMissile;
            return rng.Next(7)==0?magic+rng.Next(Kinds(slot)-magic):rng.Next(magic);
        }
    }

    // Effects of the more unusual weapons.
    public sealed partial class Skirmish
    {
        // A blow that has already landed, with the damage the target took.
        void Aftereffect(Fighter unit,Fighter target,int taken)
        {
            var weapon=unit.Gear.weapon;
            if(taken<=0 || weapon<=Weapon.Axe) return;
            if(weapon.Has(Trait.Reaps)) unit.Heal(Mathf.CeilToInt(taken*.2f));
            if(weapon.Has(Trait.Chills) && target.Alive) target.Chill=4;
            if(weapon.Has(Trait.Burns) && target.Alive) target.Ignite(unit,unit==Player?8:4);
            if(!weapon.Has(Trait.Storms)) return;
            Fighter next=null;
            float best=25;
            foreach(var other in units)
            {
                if(other==target || !other.Present || other.Team==unit.Team) continue;
                float d=(other.Position-target.Position).sqrMagnitude;
                if(d>=best || Field.Blocked(target.Chest,other.Chest)) continue;
                best=d;next=other;
            }
            if(!next) return;
            projectiles.Arc(target.Chest,next.Chest);
            Damage(unit,next,Mathf.Max(1,taken*2/5),Wound.Fire);
        }

        // Fire keeps hurting once a second. Whoever lit it gets the credit.
        void Smoulder(Fighter unit,float dt)
        {
            int harm=unit.Smoulder(dt,out var from);
            if(harm<=0 || !from) return;
            Damage(from,unit,Worn(from,unit,harm),Wound.Fire);
        }

        // Extra force that depends on how the enemy stands.
        static float Opening(Fighter unit,Fighter target)
        {
            var weapon=unit.Gear.weapon;
            if(weapon.Has(Trait.Backstabs) && Vector3.Dot(target.transform.forward,(target.Position-unit.Position).normalized)>.35f) return 2;
            return weapon.Has(Trait.Ripostes) && target.Stagger>0?1.5f:1;
        }
    }
}
