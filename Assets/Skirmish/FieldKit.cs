using System;

namespace Briarwatch
{
    // Slot one is the wearer's graded melee weapon. Launcher refers to the
    // graded ranged weapon. Extra melee weapons are plain issues from stores.
    public enum Carry { Empty, Launcher, Ammunition, Shield, Sword, Pike, Maul, Axe }

    // Value type so copying a loadout or deploying a fighter never shares edits.
    [Serializable]
    public struct FieldKit
    {
        public bool chosen, casting;
        public Carry second, third, fourth;
        public Art opening, reserve;
        public const int Slots=4;
        public Carry this[int slot]
        {
            get=>slot switch {1=>second,2=>third,3=>fourth,_=>throw new ArgumentOutOfRangeException(nameof(slot))};
            set
            {
                switch(slot)
                {
                    case 1:second=value;break;
                    case 2:third=value;break;
                    case 3:fourth=value;break;
                    default:throw new ArgumentOutOfRangeException(nameof(slot));
                }
            }
        }

        public static Carry Blade(Weapon type)=>(Carry)((int)Carry.Sword+(int)type);
        public static Weapon Melee(Carry item)=>(Weapon)((int)item-(int)Carry.Sword);
        public int Count(Carry item)=>(second==item?1:0)+(third==item?1:0)+(fourth==item?1:0);
        public bool Has(Art art)=>casting && (opening==art || reserve==art);
        public bool Offensive=>casting && (Attack(opening) || Attack(reserve));
        public static bool Attack(Art art)=>art is Art.Ember or Art.Rime or Art.Starbolt;
        public Art Other(Art art)=>art==opening?reserve:opening;
        public bool Valid
        {
            get
            {
                if(!chosen)return true;
                if((uint)opening>4 || (uint)reserve>4 || opening==reserve)return false;
                for(int i=1;i<Slots;i++)
                {
                    var item=this[i];
                    if((uint)item>(int)Carry.Axe || item is not (Carry.Empty or Carry.Ammunition) && Count(item)>1)return false;
                }
                return true;
            }
        }
        public static FieldKit Standard(Role role,Art first=Art.Ember)
        {
            bool captain=role==Role.Captain, archer=role==Role.Archer, mage=role==Role.Mage;
            var kit=new FieldKit {
                chosen=true,casting=captain || mage,
                opening=mage?Art.Rime:first,reserve=first==Art.Mend?Art.Ember:Art.Mend
            };
            if(captain || archer){kit.second=Carry.Launcher;kit.third=Carry.Ammunition;}
            if(captain || role is Role.Infantry or Role.Cavalry)kit.fourth=Carry.Shield;
            return kit;
        }
        public bool Prepare(int slot,Art spell,int power)
        {
            if((uint)slot>1 || !Arts.Allowed(spell,power))return false;
            if(spell==(slot==0?reserve:opening)) (opening,reserve)=(reserve,opening);
            else if(slot==0)opening=spell;
            else reserve=spell;
            casting=true;
            return true;
        }

        public void ClearDuplicate(Weapon primary)
        {
            for(int i=1;i<Slots;i++)if(this[i]==Blade(primary))this[i]=Carry.Empty;
        }
        public FieldKit Resolve(Role role,Weapon primary,int power,Art legacy=Art.Ember)
        {
            var kit=chosen && Valid?this:Standard(role,legacy);
            kit.ClearDuplicate(primary);
            // A newly recruited soldier can inherit a template from a higher
            // rank, and changes of allegiance can remove the Ash Focus bonus.
            if(!Arts.Allowed(kit.opening,power))kit.opening=kit.reserve==Art.Ember?Art.Rally:Art.Ember;
            if(!Arts.Allowed(kit.reserve,power))kit.reserve=kit.opening==Art.Rally?Art.Ember:Art.Rally;
            if(role==Role.Captain)kit.casting=true;
            return kit;
        }
        public int Capacity(Launcher missile,Calling calling)
        {
            if(Count(Carry.Launcher)==0)return 0;
            int bundles=Count(Carry.Ammunition);
            // Throwing weapons include their first bundle.
            if(missile==Launcher.Javelin)bundles++;
            if(bundles==0)return 0;
            return bundles*(missile switch {Launcher.Crossbow=>12,Launcher.Javelin=>8,_=>18})+
                (calling==Calling.Hunter?6:0);
        }
    }
}
