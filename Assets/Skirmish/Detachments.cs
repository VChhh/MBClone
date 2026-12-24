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

        // Splits a division, or sends a detachment back to the divisions it came from.
        public void Split(Group group)
        {
            if(group==Group.All){Announce("Select a division to split");return;}
            if(group>=Group.Vanguard)
            {
                foreach(var u in units) if(u.Detail==group && u.Team==Company.Guard) u.Detail=Group.All;
                Number();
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
