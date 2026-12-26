using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // A camp behind wagons and stakes, for a company that is attacked in the open. Shots and long weapons pass
    // over the barricades. Nobody walks or rides through them, so the enemy has to come by the gaps.
    public sealed partial class Battlefield
    {
        public const float StakeHeight=.95f;
        readonly System.Collections.Generic.List<Bounds> stakes=new();

        // True when a barricade stands between the two, close in front of the second one.
        public bool Sheltered(Vector3 from,Vector3 to)
        {
            if(stakes.Count==0 || standingRows) return false;
            var way=from-to;way.y=0;
            float far=way.magnitude;
            if(far<.01f) return false;
            var ray=new Ray(to,way/far);
            foreach(var s in stakes)
            {
                var b=s;b.Expand(new Vector3(0,6,0));
                if(b.IntersectRay(ray,out float d) && d<Mathf.Min(far,4.5f)) return true;
            }
            return false;
        }
        // Points that stop a horse.
        public bool Spiked(Vector3 at)
        {
            foreach(var s in stakes){var b=s;b.Expand(new Vector3(2.2f,6,2.2f));if(b.Contains(at)) return true;}
            return false;
        }

        void Barricade(float x,float z,float width,float depth,bool wagon)
        {
            var center=Point(x,z)+Vector3.up*(StakeHeight*.5f);
            var size=new Vector3(width,StakeHeight,depth);
            var root=Node(null,wagon?"Wagon":"Stakes",center);
            root.gameObject.AddComponent<BoxCollider>().size=size;
            // Nobody walks through, but a level shot from the shoulder passes even where the ground is uneven.
            walls.Add(new Bounds(center+Vector3.down*.125f,size-Vector3.up*.25f));
            stakes.Add(new Bounds(center,size));
            if(wagon)
            {
                m.Part(root,Wood,new(0,.02f,0),new(width*.82f,.5f,depth*.96f));
                m.Part(root,"C9B68F",new(0,.34f,0),new(width*.7f,.34f,depth*.8f),'g');
                foreach(int side in new[]{-1,1}) foreach(int end in new[]{-1,1})
                    m.Part(root,Hide,new(side*width*.43f,-.14f,end*depth*.3f),new(.72f,.1f,.72f),'r',0,90);
                return;
            }
            m.Part(root,Hide,new(0,.1f,0),new(width,.12f,.12f));
            m.Part(root,Hide,new(0,-.3f,0),new(width,.5f,depth*.7f),'g');
            for(float dx=-width*.5f+.25f;dx<width*.5f;dx+=.5f)
            {
                m.Part(root,Wood,new(dx,.05f,.18f),new(.09f,1.15f,.09f),'r',34);
                m.Part(root,Bone,new(dx,.52f,.5f),new(.09f,.22f,.09f),'c',34);
            }
        }

        void Entrench()
        {
            Barricade(0,-4.4f,5.6f,.8f,false);
            foreach(int side in new[]{-1,1})
            {
                Barricade(side*10.9f,-4.4f,8.6f,.8f,false);
                Barricade(side*16.4f,-8.6f,1.7f,4.2f,true);
                Barricade(side*16.8f,-15.4f,1.7f,4.2f,true);
            }
            foreach(int side in new[]{-1,1})
            {
                // Tents and a fire behind the lines.
                var tent=Point(side*7,-23.5f);
                for(int k=-1;k<=1;k+=2) m.Part(null,"D9CDA6",tent+new Vector3(k*.62f,.75f,0),new(.09f,1.95f,2.6f),'b',0,k*38);
                m.Part(null,Hide,tent+Vector3.up*.75f,new(.08f,1.5f,.08f),'r');
            }
            m.Part(null,"+FF9A3C",Point(0,-22)+Vector3.up*.3f,new(.5f,.8f,.5f),'c');
        }
    }

    public sealed partial class Marches
    {
        // Whether the company can fight from behind its own wagons, and the timber that costs.
        public const int StakeTimber=1;
        [NonSerialized] public bool entrench;
        [NonSerialized] public Lane[] stakeRows;
        public bool attacked;
        public bool CanPlace(Operation op)=>!concealed && (op switch {
            Operation.Ambush=>ambush>0 && !hunted && duty<0,
            Operation.Meet=>attacked && foe>=0 && Fray==null && !(Shielded && Fortified),
            Operation.Guard=>!afield && Shielded && !Fortified && !Barred,
            _=>false
        });
        public bool CanEntrench=>ambush>0 || foe>=0 && !(Shielded && Fortified);
        bool Stake(BattlePlan plan,Operation op)
        {
            bool wanted=entrench;
            entrench=false;
            // Besiegers already have a camp when the garrison comes out.
            plan.camp=op==Operation.Sortie;
            plan.rows=null;
            if(stakeRows!=null)
            {
                var rows=stakeRows;stakeRows=null;
                if(wanted || rows.Length!=3 || !CanPlace(op) || plan.waylay)return false;
                if(cargo[(int)TradeGood.Timber]<StakeTimber){message="Stakes need a load of timber.";return false;}
                cargo[(int)TradeGood.Timber]-=StakeTimber;
                plan.rows=(Lane[])rows.Clone();
                return true;
            }
            if(!wanted || op is not (Operation.Meet or Operation.Ambush) || !CanEntrench) return true;
            int wood=(int)TradeGood.Timber;
            if(cargo[wood]<StakeTimber){message="Stakes need a load of timber.";return false;}
            cargo[wood]-=StakeTimber;
            plan.camp=true;
            return true;
        }
    }

    public sealed partial class Skirmish
    {
        // Whoever stands behind the stakes takes a third of what comes from the other side, and half of that when crouched.
        const float Cover=.35f;
        float Behind(Fighter attacker,Fighter target)=>
            Plan.camp && target.Team==Company.Guard && !target.Aloft && Field.Sheltered(attacker.Position,target.Position)?target.Crouched?Cover*.5f:Cover:1;

        // Horses of the enemy that gallop onto the stakes are hurt and stop.
        void Impale(Fighter rider)
        {
            if(Plan.rows==null && (!Plan.camp || rider.Team==Company.Guard) || rider.Speed<3 || rider.Stagger>0 || !Field.Spiked(rider.Position)) return;
            if(Plan.rows!=null)
            {
                rider.Slow(0);rider.CollisionDelay=.8f;
                if(rider==Player)rideSpeed=0;
            }
            rider.Ride.Hit(45);
            rider.Stun(.8f);
            projectiles.Burst(rider.Position+Vector3.up,.8f);
            if(rider.Ride.Alive) return;
            rider.Mount(false);
            rider.Stun(1.1f,true);
        }

        // Behind stakes the company waits in line until the captain says otherwise.
        void ManTheCamp()
        {
            if(!Plan.camp || Plan.deploy) return;
            for(int g=0;g<Commands;g++)
            {
                var o=troopOrders[g];
                o.Order=Order.Hold;o.Forward=Vector3.forward;o.Watch=true;
                o.Point=Field.Point(0,(Group)g switch {Group.Bows=>-6.6f,Group.Mystics=>-9.4f,Group.Riders=>-12,_=>-6});
            }
        }
    }
}
