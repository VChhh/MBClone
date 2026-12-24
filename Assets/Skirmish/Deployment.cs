using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Lane { Centre, Left, Right }
    public enum Officer { None, Protector, Striker, Rider }
    [Serializable]
    public sealed class CompanySetup
    {
        public Group group;
        public Lane lane;
        public Officer captain;
        public Rank rank;
        public Order order;
        public Weapon weapon;
        public Mail armor;
        public Launcher missile;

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
        public static int Index(Role role)=>role switch {Role.Archer=>1,Role.Cavalry=>2,Role.Mage=>3,_=>0};
        public Vector3 Origin(Battlefield field)
        {
            float x=lane==Lane.Centre?0:lane==Lane.Left?-11:11;
            return field.Point(x, group switch {Group.Bows=>-13, Group.Mystics=>-16,Group.Riders=>-10,_=>-7});
        }
        public Loadout Outfit()=>new() {
            weapon=weapon,mail=armor,ranged=missile,power=captain==Officer.Striker?2:0,
            riding=captain==Officer.Rider?3:0
        };
    }

    public sealed partial class BattleHud
    {
        void FormationPage()
        {
            var panel=Page("Placement",Middle,0,0,1180,664);
            var plan=battle.Plan;
            Write(panel,-45,"ORDER OF MARCH",30);
            Write(panel,-88,"Choose a starting sector, shape and order for each division. Select a captain to train that group.",17,Quiet);
            string[] heading={"Division","Sector","Shape","Order","Captain","Melee","Armor","Ranged"};
            for(int c=0;c<8;c++) Label(panel,Top,-493+c*141,-148,132,32,15,Accent).text=heading[c];
            for(int i=0;i<4;i++)
            {
                float y=-206-i*82;
                var group=plan.formation[i];
                Label(panel,Top,-493,y,130,54,17,Cream).text=group.group+"   "+plan.friends[i];
                void Select(int x,string name,Action change)
                {
                    Button(panel,name,Top,-493+141*x,y,133,()=>{change();FormationPage();});
                }
                Select(1,group.lane.ToString(),()=>group.lane=Next(group.lane));
                Select(2,group.rank.ToString(),()=>group.rank=Next(group.rank));
                Select(3,group.order.ToString(),()=>group.order=(Order)(((int)group.order+1)%3));
                Select(4,group.captain.ToString(),()=>group.captain=Next(group.captain));
                Select(5,group.weapon.ToString(),()=>group.weapon=Next(group.weapon));
                Select(6,group.armor.ToString(),()=>group.armor=Next(group.armor));
                if(group.group==Group.Bows) Select(7,group.missile.ToString(),()=>group.missile=Next(group.missile));
                else Label(panel,Top,494,y,132,40,16,Quiet).text=group.group==Group.Mystics?"Spells":"-";
            }
            Write(panel,-522,"Protector   +15 health      /      Striker   +4 melee damage      /      Rider   +2 mounted speed",16,Quiet);
            Button(panel,"Reset ranks",Top,-352,-602,245,()=>{plan.formation=CompanySetup.Standard();FormationPage();});
            Button(panel,"Use defaults",Top,-58,-602,270,()=>{plan.deploy=false;Setup();});
            Button(panel,"Apply deployment",Top,295,-602,375,()=>{plan.deploy=true;Setup();},true);
        }
    }
}
