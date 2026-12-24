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
                        House.Ash=>index%3==0?Weapon.Maul:Weapon.Sword,House.Free=>index%3==0?Weapon.Axe:Weapon.Sword,_=>Weapon.Sword};
                    // Trained foot soldiers keep a pike for horses.
                    if(tier>0 && house!=House.Ash) kit.second=Carry.Pike;
                    break;
                case Role.Archer:
                    gear.ranged=house switch {House.Tide=>index%(tier>0?2:4)==1?Launcher.Crossbow:Launcher.Bow,
                        House.Thorn=>index%3==1?Launcher.Javelin:Launcher.Bow,House.Free=>index%3==1?Launcher.Crossbow:Launcher.Bow,_=>Launcher.Bow};
                    if(tier==2 && house==House.Tide) kit.fourth=Carry.Ammunition;
                    break;
                case Role.Cavalry:
                    // Thorn riders throw before they charge home.
                    if(house==House.Thorn && tier>0 && index%2==0){gear.ranged=Launcher.Javelin;kit.second=Carry.Launcher;}
                    else if(house!=House.Thorn && index%3==1) gear.weapon=house==House.Ash?Weapon.Axe:Weapon.Sword;
                    break;
                case Role.Mage:
                    (kit.opening,kit.reserve)=house switch {
                        House.Thorn=>(Art.Ember,Art.Rally),
                        House.Ash=>tier>0?(Art.Starbolt,Art.Ember):(Art.Ember,Art.Rime),
                        House.Free=>(Art.Ember,Art.Mend),
                        _=>(Art.Rime,Art.Mend)};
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
