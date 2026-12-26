using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        // Lords already at the settlement joined through Muster. Look down
        // the road for one uncommitted friendly host.
        public int ReliefLord(BattlePlan plan,bool field=false)
        {
            int chosen=-1;
            float best=field?160:110;
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.gone || l.held>0 || l.men<2 || (!field && l.at==here) || !Ally(l.house) || FightOf(i)!=null ||
                   plan.lords.Exists(o=>o.id==i))continue;
                if(field && (l.follow>0 || l.under>0 || SiegeOf(l.at)!=null || Beside(i)))continue;
                float range=Vector2.Distance(l.At,Spot);
                if(range<best){chosen=i;best=range;}
            }
            return chosen;
        }
    }

    public sealed partial class Battlefield
    {
        GameObject innerDoor;
        Bounds innerBlock;
        public int InnerHP {get;private set;}

        void BuildInnerGate()
        {
            InnerHP=360;
            var p=Point(0,0)+Vector3.up*2;
            var size=new Vector3(6,4,1.4f);
            innerDoor=m.Part(null,Wood,p,size).gameObject;
            innerDoor.AddComponent<BoxCollider>();
            innerBlock=new Bounds(p,size);walls.Add(innerBlock);
            foreach(int side in new[]{-1,1})
            {
                m.Part(innerDoor.transform,Hide,new(side*.24f,0,0),new(.035f,1,1.05f));
                m.Part(innerDoor.transform,Hide,new(0,side*.28f,0),new(1,.06f,1.05f));
            }
        }
        public void BreakInner(int force)
        {
            if(InnerHP<=0 || force<=0)return;
            InnerHP=Mathf.Max(0,InnerHP-force);
            if(InnerHP>0)return;
            innerDoor.SetActive(false);walls.Remove(innerBlock);Bake();
        }
    }

    public sealed partial class Skirmish
    {
        bool LargeTown=>Plan.town && (Plan.goal==Goal.Hold?Plan.friends:Plan.enemies).Total>=24;
        public bool CanYieldYard=>LargeTown && streetGuard>0 && !Raiding && Plan.goal==Goal.Hold &&
            !Field.Closed && !InLastStand && Player.Alive && Count(Company.Raider)>0;
        public bool YieldYard()=>CanYieldYard && LastStand();
        string InnerMission=>(Plan.goal==Goal.Hold?"Defend the inner gate":"Break the inner gate")+"   /   "+Field.InnerHP;

        bool StrikeInner(Fighter u)
        {
            if(Field.InnerHP<=0 || u.Team!=Stormers || u.transform.forward.z<.15f)return false;
            var p=u.Position-Field.Objective;
            if(Mathf.Abs(p.x)>3.5f || p.z>0 || -p.z>u.Reach+.8f)return false;
            Field.BreakInner(u==Player?u.Heavy?40:22:8);
            cues.Play("Gate",u.Position,.6f);
            if(Field.InnerHP==0)
            {
                foreach(var v in units)if(v.Brain!=null)v.Brain.Repath=0;
                Announce("The inner gate has fallen");
            }
            return true;
        }

        bool FightAtGate(Fighter u,float dt)
        {
            if(!InStreet)return false;
            bool attack=u.Team==Stormers;
            float x=attack?(u.Slot%5-2)*1.12f:(u.Slot%7-3)*1.65f;
            var to=Field.Point(x,attack?-1.55f:3+u.Slot/7*1.5f);
            var v=(to-u.Position).sqrMagnitude>1?u.Brain.Travel(u,this,to,3,"Inner gate"):Vector3.zero;
            AvoidCrowd(u,ref v,1);
            u.Bow=u.Blocking=false;
            u.Move(v,attack?Vector3.forward:Vector3.back,dt,Field);
            if(attack && (u.Position-to).sqrMagnitude<2.5f && u.CanAttack)u.StartSwing();
            return true;
        }

        int ReliefSpace=>BattlePlan.Most-Count(Company.Guard)-Waiting(Company.Guard)-(Plan.support?.Total??0)-1;
        public int AvailableArmy=>OnExpedition && !Inspecting && !Challenging && !Leaderless && !Withdrawing &&
            !ReliefArrived && Plan.relievingLord<0 && Plan.goal==Goal.Rout && Field.Open && !Plan.camp &&
            operation is Operation.Ambush or Operation.Patrol or Operation.Meet or Operation.Waylay && ReliefSpace>0
            ? World.ReliefLord(Plan,true):-1;

        public bool RequestArmy()
        {
            int id=AvailableArmy;
            if(id<0)return false;
            Plan.relievingLord=id;siegeTime=0;
            cues.Play("Horn");Announce("Reinforcements requested   /   "+World.lords[id].name);
            return true;
        }

        float siegeTime;
        public bool ReliefArrived {get;private set;}
        void BringRelief(float dt)
        {
            if(!OnExpedition || Plan.goal is not (Goal.Hold or Goal.Rout) || Plan.relievingLord<0 || ReliefArrived)return;
            int id=Plan.relievingLord;
            var l=World.lords[id];
            siegeTime+=dt;
            if(siegeTime<9+Vector2.Distance(l.At,World.Spot)*.1f)return;
            int n=Mathf.Min(l.men,12,ReliefSpace);
            if(n<=0)return;
            ReliefArrived=true;
            var party=World.Army(l.house,n);
            float wing=l.At.x<World.Spot.x?-1:1;
            for(int i=0;i<=n;i++)
            {
                var arrival=Plan.goal==Goal.Hold?Field.Point(wing*(10+i%6*2),-Field.South-10-i/6*2)
                    :Field.Clamp(Field.Point(wing*(Field.Radius-4-i/6*2),-4-i%6*2));
                var p=ClearSpawn(arrival);
                var unit=Spawn(Company.Guard,i==0?Role.Cavalry:party.At(i-1),p.x-Field.Center.x,p.z-Field.Center.z,
                    tier:i==0?2:party.TierAt(i-1),folk:l.house);
                unit.ReliefFor=id;
                if(i==0){unit.Lord=id;unit.Title=l.name;unit.Train(40);}
            }
            Number();Physics.SyncTransforms();
            cues.Play("Horn");Announce("Relief force   /   "+l.name);
        }
    }
}
