using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        // Only a real band within riding distance can attack a friendly trader.
        public Band Threat(Traveler t)
        {
            Band closest=null;
            float best=120*120;
            foreach(var b in bands)
            {
                float gap=(b.At-t.At).sqrMagnitude;
                if(b.calm>day || b.men<=0 || gap>=best)continue;
                closest=b;best=gap;
            }
            return closest;
        }

        public bool CanFightForCart(Traveler t)=>afield && !Barred && !concealed && t!=null && t.trader &&
            t.load>0 && travelers.Contains(t) && (t.At-Spot).sqrMagnitude<=Touch*Touch &&
            (Ally(t.house)?Threat(t)!=null:Hostile(t.house));

        // Resolve the manifest before the calendar advances. Cargo still in
        // transit will reach market by the ordinary road and delivery rules.
        public string ResolveCart(BattlePlan plan,bool won,int left)
        {
            var t=plan.caravan;
            if(t==null || !travelers.Contains(t))return null;
            plan.caravan=null;
            int loads=Mathf.Clamp(left,0,t.load);
            if(plan.robbers!=null)
            {
                if(won)bands.Remove(plan.robbers);
                else loads=0;
                t.load=loads;
                if(loads==0)travelers.Remove(t);
                Favor(t.from,loads>0?loads:-2);
                return "Loads saved   /   "+loads;
            }
            if(!won)
            {
                t.load=loads;
                if(loads==0)travelers.Remove(t);
                return "Loads escaped   /   "+loads;
            }
            int taken=Mathf.Clamp(Wagons-Load,0,loads);
            cargo[t.item]+=taken;
            travelers.Remove(t);
            Favor(t.from,-8);
            return "Loads captured   /   "+taken+"   /   "+Good(t.item);
        }
    }

    public sealed partial class Battlefield
    {
        public sealed class Freight
        {
            public Vector3 at;
            public readonly List<Transform> sacks=new();
            public int loads;
            public float danger;
            public Steed animal;
        }
        readonly List<Freight> wagons=new();
        public IReadOnlyList<Freight> Wagons=>wagons;
        public int LoadsLeft {get;private set;}

        void ParkWagons(BattlePlan plan)
        {
            LoadsLeft=plan.caravan.load;
            int left=LoadsLeft;
            for(int i=0;i<2 && left>0;i++)
            {
                int loads=i==0?(left+1)/2:left;
                left-=loads;
                float side=i==0?-1:1;
                float x=side*4,z=plan.robbers!=null?5-South:North-5;
                // Keep each wagon in the same lane as its pack animal, clear of trees.
                for(int k=0;k<8;k++)
                {
                    var p=Point(x,z)+Vector3.up;
                    if(!Blocked(p-Vector3.forward*2,p+Vector3.forward*4,1.3f) && !Wading(Point(x,z)))break;
                    x=side*(4+(k%3)*2.8f);z+=plan.robbers!=null?-1:1;
                }
                Barricade(x,z,2.3f,3.2f,true);
                var cart=new Freight{at=Point(x,z),loads=loads,animal=new Steed(m,Point(x,z+3.1f))};
                foreach(int flank in new[]{-1,1})
                    m.Part(cart.animal.Root,"8B5131",new(flank*.48f,1.05f,0),new(.4f,.65f,1));
                var body=new Bounds(cart.animal.Root.position+Vector3.up,new Vector3(1.3f,2,2.4f));
                walls.Add(body);
                var box=cart.animal.Root.gameObject.AddComponent<BoxCollider>();
                box.center=Vector3.up;box.size=body.size;
                for(int n=0;n<loads;n++)
                    cart.sacks.Add(m.Part(null,"DAA84F",cart.at+new Vector3(0,1.25f,n*.94f-.48f),new(1.65f,.64f,.83f)));
                wagons.Add(cart);
            }
        }
        public bool NextWagon(Vector3 from,out Vector3 target)
        {
            target=default;
            float best=float.PositiveInfinity;
            foreach(var cart in wagons)
            {
                float d=(from-cart.at).sqrMagnitude;
                if(cart.loads<=0 || d>=best)continue;
                best=d;
                target=cart.at+Vector3.right*(from.x<cart.at.x?-1.9f:1.9f);
            }
            return best<float.PositiveInfinity;
        }

        public void LoseLoad(Freight cart)
        {
            if(cart.loads<=0)return;
            cart.sacks[--cart.loads].gameObject.SetActive(false);
            LoadsLeft--;
            cart.danger=0;
        }
    }

    public sealed partial class Skirmish
    {
        string CartMission=>(Plan.robbers!=null?"Defend caravan":"Intercept caravan")+"   /   "+
            "Loads left   /   "+Field.LoadsLeft+" / "+Plan.caravan.load;

        void GuardCargo(float dt)
        {
            foreach(var cart in Field.Wagons)
            {
                if(cart.loads<=0)continue;
                bool protectedByUs=false,thieves=false;
                foreach(var u in units)
                {
                    if(!u.Present || u.Brain!=null && u.Brain.Fleeing || (u.Position-cart.at).sqrMagnitude>25)continue;
                    if(u.Team==Company.Guard)protectedByUs=true;
                    else if(u.Team==Company.Raider)thieves=true;
                }
                bool exposed=!protectedByUs && (Plan.robbers!=null?thieves:Elapsed>35);
                if(exposed && cart.danger==0)Announce(cart.at.x<Field.Center.x?"Protect the left wagon":"Protect the right wagon");
                cart.danger=exposed?cart.danger+dt:0;
                if(cart.danger<6)continue;
                Field.LoseLoad(cart);
                projectiles.Burst(cart.at+Vector3.up,1.2f,"+E0B07A");
                Announce(Plan.robbers!=null?"Raiders took a load":"A load got away");
            }
        }
    }
}
