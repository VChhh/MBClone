using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum ArmOrder { Automatic, Polearms, Shields, Sidearms, Blunt }

    public sealed partial class Skirmish
    {
        readonly List<(Company side,Vector3 at,Transform flag,float time)> fallenFlags=new();
        public int DroppedStandards=>fallenFlags.Count;
        void DropStandard(Fighter u)
        {
            u.TakeColors(false);
            var p=u.Position;
            var flag=Node(null,"Fallen colors",p);
            flag.rotation=Quaternion.Euler(0,0,32);
            models.Part(flag,Wood,new(0,1,0),new(.08f,2.2f,.08f),'r');
            models.Part(flag,u.Cloth,new(.5f,1.65f,0),new(1,.8f,.07f));
            models.Part(flag,Gold,new(.5f,2.05f,0),new(1,.08f,.08f));
            fallenFlags.Add((u.Team,p,flag,Elapsed+3));
        }
        int StandardNear(Fighter u)
        {
            if(!u.Present || u.Bearer || u.Summoned || u.Climbing || u.Stagger>0)return -1;
            for(int i=0;i<fallenFlags.Count;i++)
            {
                var f=fallenFlags[i];
                if(f.side==u.Team && (u.Position-f.at).sqrMagnitude<=4 &&
                    !Field.Blocked(u.Chest,f.at+Vector3.up))return i;
            }
            return -1;
        }
        public bool PickUpStandard(Fighter u)
        {
            int i=StandardNear(u);
            if(i<0)return false;
            Destroy(fallenFlags[i].flag.gameObject);
            fallenFlags.RemoveAt(i);
            u.TakeColors();
            Announce(u.Team==Company.Guard?"Our banner flies again":"They recovered their banner");
            cues.Play("Horn",u.Position,.4f);
            return true;
        }
        float flagClock;
        void RecoverStandards(float dt)
        {
            if(fallenFlags.Count==0 || (flagClock-=dt)>0)return;
            flagClock=.25f;
            foreach(var u in units)
            {
                if(u==Player || !u.Present || u.Brain==null || u.Brain.Fleeing || u.Mounted)continue;
                int i=StandardNear(u);
                if(i>=0 && fallenFlags[i].time<=Elapsed)PickUpStandard(u);
                if(fallenFlags.Count==0)return;
            }
        }

        public bool OrdersAvailable=>!UnderOrders && !Dummy && !Leaderless && !Challenging && Plan.goal!=Goal.Duel;
        public void WeaponOrder(Group group,ArmOrder wanted)
        {
            TakeBack();
            foreach(var d in troopOrders)
            {
                if(group!=Group.All && Orders(group)!=d)continue;
                d.Led=false;d.Weapons=wanted;
                if(d.VolleyAt>0){d.VolleyAt=0;d.Release=d.HoldFire=false;}
            }
            Announce(group+"   /   "+wanted);
        }
        bool PreferredBlade(Fighter u,ArmOrder order)
        {
            for(int i=0;i<FieldKit.Slots;i++)
            {
                if(i>0 && u.Gear.field[i]<Carry.Sword)continue;
                Weapon w=i==0?u.Primary:FieldKit.Melee(u.Gear.field[i]);
                var arm=Arsenal.weapons[(int)w];
                bool match=order switch {
                    ArmOrder.Polearms=>w.Has(Trait.Braces),
                    ArmOrder.Shields=>arm.shield && u.Shield>0 && u.Gear.field.Count(Carry.Shield)>0,
                    ArmOrder.Sidearms=>!w.Has(Trait.Braces) && arm.shield,
                    ArmOrder.Blunt=>arm.wound==Wound.Blunt,
                    _=>false
                };
                if(!match)continue;
                if(u.Swing<=0 && u.Stagger<=0)u.Draw(i,Arsenal);
                return true;
            }
            return false;
        }

        public bool Withdrawing {get;private set;}
        public bool AtRear=>(Player.Position-Field.Exit(Player.Position,true)).sqrMagnitude<36;
        public string WithdrawalGoal=>AtRear?Pressed?"Shake off the pursuers":"Leave the field":
            "Fall back to the southern edge   /   "+Mathf.CeilToInt(Vector3.Distance(Player.Position,Field.Exit(Player.Position,true)))+" m";
        public bool CanWithdraw=>CanBreakOff && Field.Open && !InLastStand;
        public void CoverRetreat(Group group)
        {
            if(!CanWithdraw)return;
            if(Withdrawing){Issue(Group.All,Order.Follow,Player.Position);return;}
            if(group==Group.All)group=Group.Foot;
            Issue(Group.All,Order.Retreat,Player.Position);
            Issue(group,Order.Hold,Player.Position);
            Withdrawing=true;
            Announce("Cover the withdrawal   /   "+group);
        }
    }

    public sealed partial class BattleHud
    {
        void FieldOrdersPage()
        {
            var page=Page("Field orders",Middle,0,0,840,630);
            Write(page,-46,"Field orders",30);
            var group=battle.Selected;
            Button(page,"Division   /   "+group,Top,0,-110,510,()=>{battle.CycleGroup();FieldOrdersPage();});
            if(battle.Inspecting)
            {
                Button(page,"Place division",Top,0,-230,410,()=>{battle.PlaceRanks();battle.TogglePause();});
                Button(page,"Resume",Top,0,-316,410,battle.TogglePause);
                Write(page,-437,"Interact to place   /   Attack to start",18,Accent);
                return;
            }
            Write(page,-171,"Use carried weapons when available",18,Quiet);
            Button(page,battle.Orders(group).Spears?"Release spears":"Brace spears",Top,245,-290,235,()=>
            {battle.SpearRanks(group);FieldOrdersPage();},battle.Orders(group).Spears);
            if(battle.CanPost)
            {
                var post=battle.Orders(group).Guard;
                Button(page,"Defense   /   "+Skirmish.WatchName(post),Top,0,-369,560,()=>
                {battle.PostDefense(group,Next(post));FieldOrdersPage();});
            }
            for(int i=0;i<5;i++)
            {
                var choice=(ArmOrder)i;
                Button(page,choice.ToString(),Top,(i%3-1)*245,-225-i/3*65,235,()=>
                    {battle.WeaponOrder(group,choice);FieldOrdersPage();},battle.Orders(group).Weapons==choice);
            }
            if(battle.Plan.goal==Goal.Siege && battle.Field.Closed && !battle.InLastStand)
            {
                var post=battle.Orders(group).Post;
                Button(page,"Siege duty   /   "+Skirmish.PostName(post),Top,0,-375,550,()=>
                    {battle.AssignPost(group,Next(post));FieldOrdersPage();});
                Wrap(page,-454,"Cycle to assign a route. Use again while climbing to fight on the wall.",17,Quiet,740,80);
            }
            if(battle.CanYieldYard)
                Button(page,"Fall back to the inner gate",Top,0,-453,565,()=>
                {battle.TogglePause();battle.YieldYard();});
            if(battle.CanWithdraw)
            {
                string name=battle.Withdrawing?"Cancel withdrawal":"Cover withdrawal   /   "+(group==Group.All?Group.Foot:group);
                Button(page,name,Top,0,-369,560,()=>{battle.CoverRetreat(group);battle.TogglePause();});
                Wrap(page,-432,"The selected division holds here. Archers and badly hurt troops leave first. Reach the southern edge clear of pursuers.",17,Quiet,730,88);
            }
            int ally=battle.AvailableArmy;
            if(ally>=0)Button(page,"Request aid   /   "+World.lords[ally].name,Top,0,-502,550,()=>
            {battle.RequestArmy();battle.TogglePause();});
            Button(page,"Resume",Top,-165,-560,300,battle.TogglePause,true);
            Button(page,"Back",Top,165,-560,300,()=>SetScreen(battle.State));
        }
    }

    public sealed partial class Skirmish
    {
        public void CycleGroup()=>Selected=NextGroup(Selected);
    }
}
