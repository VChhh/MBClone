using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        public void RideThrough(Group group,Group target)
        {
            if(!Field.Open || target==Group.All){Announce("Aim at a division on open ground");return;}
            bool sent=false;
            for(int i=1;i<Commands;i++)
            {
                var g=(Group)i;
                if(group!=Group.All && group!=g)continue;
                if(!units.Exists(u=>u!=Player && u.Present && u.Team==Company.Guard && u.Under==g && u.Mounted))continue;
                Issue(g,Order.Charge,Player.Position,target);
                var d=Orders(g);
                d.PassUntil=Elapsed+15;
                foreach(var u in units)
                    if(u!=Player && u.Team==Company.Guard && u.Under==g && u.Brain!=null)
                    {
                        u.Brain.Pass=Pass.Approach;
                        u.Brain.Struck=false;
                        u.Brain.PassTime=u.Brain.Pinned=0;
                    }
                sent=true;
            }
            Announce(sent?"One pass   /   "+target:"No mounted riders");
        }

        public bool PreparingVolley(Group group)
        {
            for(int i=1;i<Commands;i++)
                if((group==Group.All || group==(Group)i) && troopOrders[i].VolleyAt>0)return true;
            return false;
        }

        public void Volley(Group group)
        {
            bool armed=false,release=PreparingVolley(group);
            for(int i=1;i<Commands;i++)
            {
                var g=(Group)i;
                if(group!=Group.All && group!=g)continue;
                var d=Orders(g);
                if(release)
                {
                    if(d.VolleyAt>0)d.Release=true;
                    continue;
                }
                if(d.Order==Order.Retreat || !units.Exists(u=>u.Present && u!=Player && u.Team==Company.Guard && u.Under==g && u.CanShoot))continue;
                TakeBack();
                d.Led=false;
                d.Weapons=ArmOrder.Automatic;
                d.HoldFire=true;
                d.VolleyAt=Elapsed+1.15f;
                armed=true;
            }
            if(group==Group.All && armed)Orders(group).HoldFire=true;
            if(!release)Announce(armed?"Prepare volley   /   Press again to fire":"No ranged troops");
        }

        bool AimVolley(Fighter u,Fighter enemy,float dt)
        {
            if(!enemy || !enemy.Present || !u.CanShoot || u.Brain.Fleeing || u.Stagger>0 || u.Swing>0)return false;
            var toward=enemy.Position-u.Position;
            float distance=toward.magnitude;
            if(distance<3.2f || distance>(u.Perched?Mathf.Min(26,Sight+4):Bowshot(u,enemy)) ||
                Field.Blocked(u.Chest,enemy.Chest))return false;
            if(dt<=0)return true;
            u.Bow=u.Loaded;
            u.Blocking=false;
            toward.y=0;
            u.Move(Vector3.zero,toward.normalized,dt,Field);
            return true;
        }

        int LooseVolley(Group group)
        {
            int shots=0;
            foreach(var u in units)
            {
                if(u==Player || u.Team!=Company.Guard || u.Under!=group || !u.CanAttack || u.Brain==null)continue;
                var enemy=u.Target;
                if(!AimVolley(u,enemy,0))continue;
                float range=Vector3.Distance(enemy.Position,u.Position);
                if(u.Loaded)
                {
                    u.Shots--;
                    projectiles.Launch(u,enemy.Chest+enemy.Motion*(range/40)+Stray(u,range),false);
                    Alarm(enemy);
                    cues.Play("Bow",u.Position,.35f);
                    u.Shoot(Weaponry.Of(u.Gear.ranged).rest);
                }
                else
                {
                    var kit=u.Gear.field;
                    var art=FieldKit.Attack(kit.opening)?kit.opening:kit.reserve;
                    if(u.Brain.Magic>0 || !kit.Has(art) || !Useful(u,art,enemy,range,out var target))continue;
                    u.Brain.Magic=u.Job==Role.Mage?6:14;
                    Cast(u,art,target);
                }
                shots++;
            }
            return shots;
        }

        void SpecialOrders()
        {
            int shots=-1;
            for(int i=1;i<Commands;i++)
            {
                var d=troopOrders[i];
                if(d.Release && Elapsed>=d.VolleyAt)
                {
                    shots=Mathf.Max(0,shots)+LooseVolley((Group)i);
                    d.Release=false;d.VolleyAt=0;
                }
                if(d.PassUntil<=0)continue;
                bool contact=false;
                foreach(var u in units)
                    if(u.Present && u.Team==Company.Guard && u.Under==(Group)i && u.Mounted && u.Brain!=null &&
                        (u.Brain.Pass==Pass.Through || u.Brain.Struck)){contact=true;break;}
                if(contact)d.PassUntil=Mathf.Min(d.PassUntil,Elapsed+1.65f);
                if(d.Priority!=Group.All && Elapsed<d.PassUntil)continue;
                var forward=chase.Heading*Vector3.forward;
                Issue((Group)i,Order.Hold,Player.Position-forward*5);
                d.Regrouping=d.Watch=true;
                Announce("Regroup behind me");
            }
            if(shots>=0)Announce("Volley fire   /   "+shots);
        }
    }
}
