using System;
using UnityEngine;

namespace Briarwatch
{
    public enum Line { Right, Left, High, Thrust }
    public enum Wound { Cut, Pierce, Blunt, Fire, Frost }
    public enum Zone { Torso, Head, Legs, Mount }
    // Saved as numbers, so new kinds only go at the end. Weaponry.cs describes them.
    public enum Weapon { Sword, Pike, Maul, Axe, Spear, Greatsword, Halberd, Dagger, Rapier, Mace, Flail, Soulscythe, Runestaff, Emberblade, Frostaxe, Stormhammer }
    public enum Launcher { Bow, Crossbow, Javelin, Warbow, Repeater, Sling, Hatchet, Knife, Firepot, Chakram, Frostbow, Wand }
    public enum Mail { Leather, Chain, Plate, Rune }
    public enum Art { Ember, Rime, Mend, Rally, Starbolt, Float, Ward, Lightning, Icewall, Blink, Summon, Comet }
    public enum Order { Charge, Follow, Hold, Advance, Withdraw, Retreat }
    public enum Rank { Line, Column, Wedge, Square, Shieldwall }
    // The last two are detachments made in battle. No soldier belongs to them by trade.
    public enum Group { All, Foot, Bows, Riders, Mystics, Vanguard, Reserve }
    public enum Goal { Rout, Control, Defend, Siege, Duel, Hold }
    public enum Region { Pass, Quarry, Orchard, Ford, Hamlet }
    public enum Weather { Clear, Rain, Snow, Fog }
    public enum House { Tide, Thorn, Ash, Free }
    public enum Calling { Warden, Hunter, Seer, Lancer }
    public enum Temper { Recruit, Veteran, Elite }

    [Serializable]
    public sealed class Loadout
    {
        public FieldKit field;
        // The normal Focus bonus from a troop's rank is already in focus in battle.
        public int MagicPower(Role role,int extraFocus=0)
        {
            int aptitude=role switch {Role.Captain=>calling==Calling.Seer?3:2,Role.Mage=>2,_=>1};
            return aptitude+Mathf.Clamp(focus,0,999)+Mathf.Max(0,extraFocus);
        }
        public static int RankFocus(House house,int tier)=>house==House.Ash?2*tier:tier;
        public Weapon weapon;
        public Launcher ranged;
        public Mail mail;
        public Calling calling;
        public int skill, power, riding, focus, crest;
        public bool helm = true;
        public bool boots = true;
        // Types of head, hand and leg armor, and the captain's perks as one bit each.
        public int head=1, hands, legs=1, perks;
        // Parts of the main weapon. See Smithing.cs.
        public int blade, grip;
        public Grade headGrade=Grade.Plain, handsGrade=Grade.Plain, legsGrade=Grade.Plain;
        public bool Has(Perk p)=>(perks&(1<<(int)p))!=0;
        public Breed breed;
        // Looks: -1 leaves it to chance. Cloak 0 is the house color, otherwise a banner color.
        public int skin=-1, hair=-1, beard=-1, cloak;
        public Grade weaponGrade=Grade.Plain, rangedGrade=Grade.Plain, mailGrade=Grade.Plain, breedGrade=Grade.Plain;
        public void Check()
        {
            weapon=BattlePlan.Known(weapon);ranged=BattlePlan.Known(ranged);mail=BattlePlan.Known(mail);
            calling=BattlePlan.Known(calling);breed=BattlePlan.Known(breed);crest=Mathf.Clamp(crest,0,2);
            skin=Mathf.Clamp(skin,-1,4);hair=Mathf.Clamp(hair,-1,3);beard=Mathf.Clamp(beard,-1,1);cloak=Mathf.Clamp(cloak,0,Marches.Banners.Length);
            weaponGrade=BattlePlan.Known(weaponGrade);rangedGrade=BattlePlan.Known(rangedGrade);
            blade=Mathf.Clamp(blade,0,2);grip=Mathf.Clamp(grip,0,2);
            head=Mathf.Clamp(head,0,2);hands=Mathf.Clamp(hands,0,2);legs=Mathf.Clamp(legs,0,2);
            headGrade=BattlePlan.Known(headGrade);handsGrade=BattlePlan.Known(handsGrade);legsGrade=BattlePlan.Known(legsGrade);
            mailGrade=BattlePlan.Known(mailGrade);breedGrade=BattlePlan.Known(breedGrade);
        }
        public Loadout Copy() => (Loadout)MemberwiseClone();
        public void Choose(Calling value)
        {
            calling = value;
            weapon = value switch { Calling.Hunter => Weapon.Axe, Calling.Seer => Weapon.Maul,
                Calling.Lancer => Weapon.Pike, _ => Weapon.Sword };
            mail = value switch { Calling.Lancer => Mail.Plate, Calling.Seer => Mail.Rune,
                Calling.Hunter => Mail.Leather, _ => Mail.Chain };
            ranged = value switch { Calling.Hunter => Launcher.Crossbow, Calling.Lancer => Launcher.Javelin, _ => Launcher.Bow };
        }
    }

    [Serializable]
    public struct WeaponData
    {
        public string name;
        public Wound wound;
        public int light, heavy;
        public float length, recovery;
        public bool shield;
        public WeaponData(string label,Wound hit,int cut,int crush,float metres,float seconds,bool guard)
        {
            name=label; wound=hit; light=cut; heavy=crush; length=metres; recovery=seconds; shield=guard;
        }
    }

    [CreateAssetMenu(menuName="Briarwatch/Armory")]
    public sealed class Armory : ScriptableObject
    {
        public WeaponData[] weapons = {
            new("Sabre",Wound.Cut,38,68,2.75f,.53f,true),
            new("Pike",Wound.Pierce,41,72,3.65f,.83f,false),
            new("Maul",Wound.Blunt,48,82,2.4f,.84f,false),
            new("Axe",Wound.Cut,43,74,2.48f,.67f,true),
            new("Spear",Wound.Pierce,34,58,3.15f,.64f,true),
            new("Greatsword",Wound.Cut,50,92,3.1f,.88f,false),
            new("Halberd",Wound.Cut,47,84,3.35f,.92f,false),
            new("Dagger",Wound.Pierce,25,46,2.05f,.34f,true),
            new("Rapier",Wound.Pierce,33,54,2.85f,.45f,false),
            new("Mace",Wound.Blunt,40,72,2.35f,.68f,true),
            new("Flail",Wound.Blunt,42,78,2.6f,.8f,true),
            new("Soulscythe",Wound.Cut,46,84,3.1f,.9f,false),
            new("Runestaff",Wound.Blunt,34,60,3,.66f,false),
            new("Emberblade",Wound.Cut,42,74,2.8f,.58f,true),
            new("Frostaxe",Wound.Cut,44,78,2.5f,.68f,true),
            new("Stormhammer",Wound.Blunt,50,88,2.5f,.88f,false)
        };

        static readonly int[,] guards={{3,6,10},{0,1,3},{2,4,7}};
        // What a piece of head, hand or leg armor takes off a hit. Slots 4 to 6, as in the pack.
        public static int Guard(int slot,int index,Grade grade)=>Mathf.Max(0,guards[slot-4,index]+(guards[slot-4,index]>0?(int)grade-1:0));

        public static int Protection(Loadout gear,Zone zone,Wound hit)
        {
            if (zone == Zone.Mount) return 0;
            if (hit is Wound.Fire or Wound.Frost) return gear.mail == Mail.Rune ? 26 : gear.focus;
            if (zone == Zone.Head) return gear.helm ? Guard(4,gear.head,gear.headGrade) : 0;
            if (zone == Zone.Legs) return gear.boots ? Guard(6,gear.legs,gear.legsGrade) : 0;
            int armor = gear.mail switch { Mail.Chain => 9, Mail.Plate => 16, Mail.Rune => 3, _ => 0 };
            armor = Mathf.Max(0,armor+((int)gear.mailGrade-1)*2)+Guard(5,gear.hands,gear.handsGrade);
            return hit == Wound.Cut ? armor : hit == Wound.Pierce ? armor/2 : armor/4;
        }

        public static Line Direction(Vector2 delta,Line fallback)
        {
            if (delta.sqrMagnitude < 3) return fallback;
            return Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? delta.x > 0 ? Line.Right : Line.Left : delta.y > 0 ? Line.High : Line.Thrust;
        }

        // Sweep the weapon from shoulder to tip across the contact part of the animation.
        // A thrust has a narrower corridor. Low attacks can intercept a mount.
        public static bool Contact(Fighter from,Fighter to,out Zone zone,bool friendlyFire=false)
        {
            zone = Zone.Torso;
            if (!from.InArc(to,friendlyFire)) return false;
            Vector3 local = from.transform.InverseTransformPoint(to.Position);
            bool vertical = from.Cut == Line.High || from.Cut == Line.Thrust;
            bool low = from.LowStrike || to.Mounted && !from.Mounted && from.Cut != Line.High;
            float y = (from.Mounted ? 1.96f : 1.16f) + (from.Cut == Line.High ? .55f : low ? -.69f : 0);
            if (from.Mounted && !to.Mounted) y -= .65f;
            if (from.Crouched) y -= .38f;
            if (to.Crouched && from.Cut == Line.High) y -= .5f;
            if (to.Mounted && y - local.y < 1.42f) zone = Zone.Mount;
            else if (y-local.y > (to.Mounted ? 2.37f : to.Crouched ? 1.02f : 1.52f)) zone = Zone.Head;
            else if (y-local.y < (to.Crouched ? .45f : .72f)) zone = Zone.Legs;

            float halfWidth = to.Mounted ? .62f : .43f;
            var target = new Bounds(new Vector3(local.x,local.y + (to.Mounted ? 1.4f : to.Crouched ? .68f : 1),local.z),
                new Vector3(halfWidth*2, to.Mounted ? 2.8f : to.Crouched ? 1.36f : 2,halfWidth*2));
            var pivot = new Vector3(.12f,y,0);
            float arc = vertical ? 7 : from.Mounted ? 90 : 63;
            for (int i=0; i<=12; i++)
            {
                float t = i/12f;
                float degrees = Mathf.Lerp(-arc,arc,from.Cut == Line.Left ? 1-t : t);
                var ray = new Ray(pivot,Quaternion.Euler(0,degrees,0)*Vector3.forward);
                if (target.IntersectRay(ray,out float distance) && distance <= from.Reach) return true;
            }
            return false;
        }

        public static int Force(Fighter attacker, Fighter defender)
        {
            Vector3 axis = (defender.Position-attacker.Position).normalized;
            float momentum = Mathf.Clamp(Vector3.Dot(attacker.Motion-defender.Motion,axis)*.045f,-.36f,.75f);
            int baseHit = attacker.Heavy ? attacker.Tool.heavy : attacker.Tool.light + (attacker.Backhand ? 6 : 0);
            if (attacker.Job != Role.Captain) baseHit = Mathf.RoundToInt(baseHit*.4f);
            if (attacker.Heavy && attacker.Gear.Has(Perk.HeavyHands)) baseHit = Mathf.RoundToInt(baseHit*1.15f);
            return Mathf.RoundToInt((baseHit + attacker.Gear.power*2 + attacker.Gear.skill) *
                (1 + momentum + attacker.Charge*.38f));
        }
    }
}
