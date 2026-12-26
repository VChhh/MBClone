using UnityEngine;

namespace Briarwatch
{
    // The captain can split a division in battle. Half of it becomes a detachment with its own orders.
    public sealed partial class Skirmish
    {
        const int Commands=7;
        public int Strength(Group group)
        {
            int n=0;
            foreach(var u in units) if(u!=Player && u.Present && u.Team==Company.Guard && (group==Group.All || u.Under==group)) n++;
            return n;
        }

        // Read the actual issue after rank upgrades. Neither a captain nor a new
        // soldier is created by assigning this formation.
        void FormDetails()
        {
            if(!Plan.deploy || !Field.Open || Plan.waylay)return;
            bool moved=false;
            foreach(var setup in Plan.formation)
            {
                if(setup.detail==DetailBy.None)continue;
                Group detail=setup.group==Group.Foot?Group.Vanguard:Group.Reserve;
                var picked=units.FindAll(u=>u.Present && u.Team==Company.Guard && u!=Player &&
                    u.Title==null && u.Division==setup.group && Matches(u,setup.detail));
                if(picked.Count==0)continue;
                var d=Orders(detail);
                var source=Orders(setup.group);
                d.Shape=source.Shape;d.Order=source.Order;
                d.Point=Field.Clamp(source.Point+Vector3.right*(setup.lane==Lane.Right?-8:8));
                for(int i=0;i<picked.Count;i++)
                {
                    var u=picked[i];
                    u.Detail=detail;
                    var at=ClearSpawn(Field.Clamp(d.Point+d.Offset(i,picked.Count)));
                    u.Teleport(at,0);
                    if(u.Ride!=null)u.Ride.Root.position=u.Position;
                }
                moved=true;
            }
            if(moved)Number();
        }

        static bool Matches(Fighter u,DetailBy by)
        {
            if(by==DetailBy.Heavy)return u.Mounted && !u.Loaded && u.Gear.mail is Mail.Chain or Mail.Plate;
            if(by==DetailBy.MountedBows)return u.Mounted && u.Loaded && !Weaponry.Of(u.Gear.ranged).thrown;
            if(by==DetailBy.Shields)return u.ShieldUp;
            if(u.Primary.Has(Trait.Braces))return true;
            for(int i=1;i<FieldKit.Slots;i++)
            {
                var item=u.Gear.field[i];
                if(item>=Carry.Sword && FieldKit.Melee(item).Has(Trait.Braces))return true;
            }
            return false;
        }

        // Splits a division, or sends a detachment back to the divisions it came from.
        public void Split(Group group)
        {
            if(group==Group.All){Announce("Select a division to split");return;}
            if(group>=Group.Vanguard)
            {
                foreach(var u in units) if(u.Detail==group && u.Team==Company.Guard) u.Detail=Group.All;
                Number();
                Orders(group).CancelSpecial();
                Selected=Group.All;
                Announce(group+"   /   Rejoined");
                return;
            }
            var free=Strength(Group.Vanguard)==0?Group.Vanguard:Strength(Group.Reserve)==0?Group.Reserve:Group.All;
            if(free==Group.All){Announce("Both detachments are in use");return;}
            if(Strength(group)<2){Announce("Too few to split");return;}
            // The dead of an earlier detachment do not count.
            foreach(var u in units) if(u.Detail==free) u.Detail=Group.All;
            bool take=false;int moved=0;
            foreach(var u in units)
            {
                if(u==Player || !u.Present || u.Team!=Company.Guard || u.Under!=group) continue;
                if(take){u.Detail=free;moved++;}
                take=!take;
            }
            var from=Orders(group);var to=Orders(free);
            to.CancelSpecial();
            to.Weapons=from.Weapons;
            to.Order=from.Order;to.Shape=from.Shape;to.Gap=from.Gap;to.Point=from.Point;to.Forward=from.Forward;
            to.HoldFire=from.HoldFire;to.OnFoot=from.OnFoot;to.Priority=from.Priority;
            Number();
            Selected=free;
            Announce($"{free}   /   {moved} split off");
        }

        // Give everyone a place in the ranks of the group that now commands them.
        void Number()
        {
            System.Array.Clear(groups,0,groups.Length);
            foreach(var u in units)
                if(u!=Player && u.Present && u.Team==Company.Guard && u.Brain!=null)
                {
                    u.Slot=groups[(int)u.Under]++;
                    u.Brain.Think=u.Brain.Repath=0;
                }
        }

        Group NextGroup(Group from)
        {
            for(int i=1;i<=Commands;i++)
            {
                var next=(Group)(((int)from+i)%Commands);
                if(next<Group.Vanguard || Strength(next)>0) return next;
            }
            return Group.All;
        }
    }
}
