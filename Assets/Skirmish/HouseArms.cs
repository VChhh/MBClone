namespace Briarwatch
{
    // What enemy soldiers bring to battle. Each house has its own habits, and variety grows with rank.
    // The choice follows a soldier's place in the army, so the same battle always meets the same enemy.
    public static class HouseArms
    {
        public static void Issue(Loadout gear,Role role,House house,int tier,int index)
        {
            var kit=FieldKit.Standard(role);
            switch(role)
            {
                case Role.Infantry:
                    // Every fourth soldier already holds a pike. Only elites add a sidearm to it.
                    if(gear.weapon==Weapon.Pike){if(tier==2) kit.second=Carry.Sword;break;}
                    gear.weapon=house switch {House.Thorn=>index%2==0?Weapon.Axe:Weapon.Sword,
                        House.Ash=>index%3==0?Weapon.Maul:Weapon.Sword,House.Free=>index%3==0?Weapon.Axe:index%6==5?Weapon.Dagger:Weapon.Sword,_=>index%3==2?Weapon.Spear:Weapon.Sword};
                    // Veterans choose their own arms, and a few elites own enchanted ones.
                    if(tier>0) gear.weapon=house switch {
                        House.Thorn when index%4==3=>Weapon.Flail,House.Thorn when tier==2 && index%4==1=>Weapon.Greatsword,
                        House.Ash when index%3==1=>Weapon.Mace,House.Ash when tier==2 && index%6==2=>Weapon.Emberblade,
                        House.Free when index%3==1=>Weapon.Spear,House.Free when tier==2 && index%6==5=>Weapon.Rapier,
                        House.Tide when tier==2 && index%5==0=>Weapon.Halberd,_=>gear.weapon};
                    // Trained foot soldiers keep a pike for horses.
                    if(tier>0 && house!=House.Ash && !gear.weapon.Has(Trait.Braces)) kit.second=Carry.Pike;
                    break;
                case Role.Archer:
                    gear.ranged=house switch {House.Tide=>index%(tier>0?2:4)==1?Launcher.Crossbow:Launcher.Bow,
                        House.Thorn=>index%3==1?Launcher.Javelin:Launcher.Bow,House.Free=>index%3==1?Launcher.Crossbow:index%3==2 && tier==0?Launcher.Sling:Launcher.Bow,_=>Launcher.Bow};
                    if(tier>0) gear.ranged=house switch {
                        House.Tide when tier==2 && index%2==0=>Launcher.Warbow,House.Thorn when index%3==2=>Launcher.Hatchet,
                        House.Ash when index%4==1=>tier==2?Launcher.Wand:Launcher.Firepot,House.Free when tier==2 && index%3==2=>Launcher.Repeater,_=>gear.ranged};
                    if(tier==2 && house==House.Tide) kit.fourth=Carry.Ammunition;
                    break;
                case Role.Cavalry:
                    // Raiders of the open country and the light riders of House Thorn shoot from the saddle.
                    if(house==House.Thorn && index%4==1 || house==House.Free && index%3==2)
                    {
                        gear.weapon=Weapon.Sword;gear.ranged=Launcher.Bow;gear.breed=Breed.Courser;
                        kit.second=Carry.Launcher;kit.third=Carry.Ammunition;
                        break;
                    }
                    // Other Thorn riders throw before they charge home.
                    if(house==House.Thorn && tier>0 && index%2==0){gear.ranged=Launcher.Javelin;kit.second=Carry.Launcher;}
                    else if(house!=House.Thorn && index%3==1) gear.weapon=house==House.Ash?Weapon.Axe:Weapon.Sword;
                    break;
                case Role.Mage:
                    if(tier==2) gear.weapon=Weapon.Runestaff;
                    (kit.opening,kit.reserve)=house switch {
                        House.Thorn=>(tier>0?Art.Lightning:Art.Ember,Art.Rally),
                        House.Ash=>tier>0?(Art.Starbolt,Art.Ember):(Art.Ember,Art.Rime),
                        House.Free=>(tier==2?Art.Summon:Art.Ember,Art.Mend),
                        _=>tier==2?(Art.Rime,Art.Icewall):tier==1?(Art.Rime,Art.Ward):(Art.Rime,Art.Mend)};
                    break;
                default: return;
            }
            // The best soldiers of House Ash all know a little magic.
            if(tier==2 && house==House.Ash && role!=Role.Mage)
                (kit.casting,kit.opening,kit.reserve)=(true,role==Role.Archer?Art.Ember:Art.Rally,role==Role.Archer?Art.Rally:Art.Ember);
            gear.field=kit;
        }
    }
}
