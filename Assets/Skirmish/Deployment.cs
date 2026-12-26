using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum DetailBy { None, Shields, Braces, Heavy, MountedBows }
    public enum Lane { Centre, Left, Right }
    public enum Officer { None, Protector, Striker, Rider, Marksman, Adept }
    [Serializable]
    public struct RankEquipment
    {
        public FieldKit field;
        public Weapon weapon;
        public Launcher missile;
        public bool Valid=>field.Valid && (uint)weapon<Weaponry.Melee && (uint)missile<Weaponry.Ranged;
    }

    [Serializable]
    public sealed class CompanySetup
    {
        public Group group;
        public Lane lane;
        public DetailBy detail;
        public void CycleDetail()
        {
            detail=group switch {
                Group.Foot=>detail==DetailBy.None?DetailBy.Shields:detail==DetailBy.Shields?DetailBy.Braces:DetailBy.None,
                Group.Riders=>detail==DetailBy.None?DetailBy.Heavy:detail==DetailBy.Heavy?DetailBy.MountedBows:DetailBy.None,
                _=>DetailBy.None
            };
        }
        public string DetailName=>detail switch {
            DetailBy.Shields=>"Shield infantry",DetailBy.Braces=>"Pikemen",DetailBy.Heavy=>"Heavy cavalry",
            DetailBy.MountedBows=>"Horse archers",_=>"Keep together"
        };
        public Officer captain;
        // The companion who leads the division, plus one. Only campaigns know companions.
        public int leader;
        public Rank rank;
        public Order order;
        public Weapon weapon;
        public Mail armor;
        public Launcher missile;
        public FieldKit field;
        public RankEquipment veteran,elite;
        public void Issue(int tier,Loadout gear)
        {
            var chosen=new RankEquipment{field=gear.field,weapon=gear.weapon,missile=gear.ranged};
            if(tier==2)elite=chosen;
            else if(tier==1)veteran=chosen;
            else {field=gear.field;weapon=gear.weapon;missile=gear.ranged;}
        }
        public RankEquipment Equipment(int tier)
        {
            if(tier==2 && elite.field.chosen)return elite;
            if(tier==1 && veteran.field.chosen)return veteran;
            return new RankEquipment{field=field,weapon=weapon,missile=missile};
        }

        public CompanySetup(Group group,Lane lane,Weapon weapon,Mail armor)
        {
            this.group=group;this.lane=lane;this.weapon=weapon;this.armor=armor;
        }
        public static CompanySetup[] Standard()=>new[]{
            new CompanySetup(Group.Foot,Lane.Centre,Weapon.Sword,Mail.Leather),
            new CompanySetup(Group.Bows,Lane.Right,Weapon.Axe,Mail.Leather),
            new CompanySetup(Group.Riders,Lane.Left,Weapon.Pike,Mail.Chain),
            new CompanySetup(Group.Mystics,Lane.Centre,Weapon.Maul,Mail.Rune)
        };
        public void Check(Group expected)
        {
            group=expected;
            if(!(group==Group.Foot && detail is DetailBy.Shields or DetailBy.Braces ||
                 group==Group.Riders && detail is DetailBy.Heavy or DetailBy.MountedBows))detail=DetailBy.None;
            if(!field.Valid)field=default;
            if(!veteran.Valid)veteran=default;
            if(!elite.Valid)elite=default;
            lane=BattlePlan.Known(lane);captain=BattlePlan.Known(captain);rank=BattlePlan.Known(rank);
            order=(Order)Mathf.Clamp((int)order,0,2);
            weapon=BattlePlan.Known(weapon);armor=BattlePlan.Known(armor);missile=BattlePlan.Known(missile);
        }
        public static int Index(Role role)=>role switch {Role.Archer=>1,Role.Cavalry=>2,Role.Mage=>3,_=>0};
        public Vector3 Origin(Battlefield field)
        {
            float x=lane==Lane.Centre?0:lane==Lane.Left?-11:11;
            return field.Point(x, 8-field.South-group switch {Group.Bows=>13, Group.Mystics=>16,Group.Riders=>10,_=>7});
        }
        public Loadout Outfit(int tier=0)
        {
            var equipment=Equipment(tier);
            return new Loadout {
                weapon=equipment.weapon,mail=armor,ranged=equipment.missile,field=equipment.field
            };
        }
    }

    public sealed partial class BattleHud
    {
        void FormationPage()
        {
            var plan=battle.Plan;
            Ranks(plan.formation,plan.friends,false,()=>{plan.deploy=false;Setup();},()=>{plan.deploy=true;Setup();});
        }

        // The campaign limits officers to recruited companions, and gear to types the captain owns.
        void Ranks(CompanySetup[] list,Roster roster,bool campaign,Action plain,Action apply)
        {
            Overlay=true;
            var panel=Page("Placement",Middle,0,0,1180,664);
            void Again()=>Ranks(list,roster,campaign,plain,apply);
            Write(panel,-45,"ORDER OF MARCH",30);
            Write(panel,-88,campaign?"A companion can lead each division and train it. Troops use standard kit and equipment types you own.":
                "Choose a starting sector, shape and order for each division. Select a captain to train that group.",17,Quiet);
            string[] heading={"Division","Sector","Shape","Order","Captain","Melee","Armor","Detach / Bow"};
            for(int c=0;c<8;c++) Label(panel,Top,-493+c*141,-148,132,32,15,Accent).text=heading[c];
            for(int i=0;i<4;i++)
            {
                int row=i;
                float y=-202-i*79;
                var group=list[i];
                Label(panel,Top,-493,y,130,54,17,Cream).text=group.group+"   "+roster[i];
                void Select(int x,string name,Action change)
                {
                    Button(panel,name,Top,-493+141*x,y,133,()=>{change();Again();});
                }
                T Gear<T>(T value,int slot) where T:struct,Enum
                {
                    do value=Next(value); while(campaign && !World.Issued(slot,Convert.ToInt32(value),row));
                    return value;
                }
                Select(1,group.lane.ToString(),()=>group.lane=Next(group.lane));
                Select(2,group.rank.ToString(),()=>group.rank=Next(group.rank));
                Select(3,group.order.ToString(),()=>group.order=(Order)(((int)group.order+1)%3));
                Select(4,campaign && group.leader>0?Notables.Pal(group.leader-1)+"\n"+group.captain:group.captain.ToString(),()=>
                {
                    if(campaign) World.Promote(group); else group.captain=Next(group.captain);
                });
                Select(5,group.weapon.ToString(),()=>group.weapon=Gear(group.weapon,0));
                Select(6,group.armor.ToString(),()=>group.armor=Gear(group.armor,2));
                if(group.group==Group.Bows) Select(7,group.missile.ToString(),()=>group.missile=Gear(group.missile,1));
                else if(group.group is Group.Foot or Group.Riders)Select(7,group.DetailName,group.CycleDetail);
                else Label(panel,Top,494,y,132,40,16,Quiet).text="Spells";
            }
            Write(panel,-484,"Open field only. Selected foot form the Vanguard and riders the Reserve. Cycle divisions to command them.",15,Accent);
            Write(panel,-514,"Protector   +15 health      /      Striker   +4 melee damage      /      Rider   +2 mounted speed",16,Quiet);
            Write(panel,-542,"Marksman   +3 damage of shots      /      Adept   +6 damage of spells",16,Quiet);
            bool inspect=campaign?World.inspect:battle.Plan.inspect;
            Button(panel,"Reset ranks",Top,-430,-602,228,()=>{CompanySetup.Standard().CopyTo(list,0);Again();});
            Button(panel,"Use defaults",Top,-184,-602,230,plain);
            Button(panel,"Inspect ranks   /   "+(inspect?"On":"Off"),Top,94,-602,300,()=>
            {
                if(campaign)World.inspect=!inspect;else battle.Plan.inspect=!inspect;
                Again();
            },inspect);
            Button(panel,"Apply deployment",Top,403,-602,284,apply,true);
        }
    }
}
