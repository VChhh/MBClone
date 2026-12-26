using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        public Group Selected {get;private set;}
        readonly Directive[] troopOrders={new(),new(),new(),new(),new(),new(),new()};
        public Directive Orders(Group group) => troopOrders[(int)group];
        public string OpponentPlan {get;private set;}="Advance";
        readonly int[] groups=new int[Commands];
        bool attackFlanks;
        float planTimer;

        const int RampartSpots=16;
        int perches;

        void Deploy(Company team,Roster roster)
        {
            var slots=new int[5];
            var seen=new int[4];
            int first=units.Count;
            bool ally=team==Company.Guard;
            if(ally && Plan.deploy && Plan.goal!=Goal.Hold && Elapsed<=0)
                foreach(var template in Plan.formation)
                {
                    var directive=Orders(template.group);
                    directive.Order=template.order;
                    directive.Shape=template.rank;
                    directive.Point=template.Origin(Field);
                }
            // Larger armies stand wider rather than deeper.
            int span=Mathf.Min(roster.Total,Plan.Walled?roster.Total>50?14:10:Mathf.Clamp(roster.Total/4,10,24));
            for(int i=0;i<roster.Total;i++)
            {
                Role role=roster.At(i);
                int row=i/span;
                int width=Mathf.Min(span,roster.Total-row*span);
                float x=(i%span-(width-1)*.5f)*(span>6 ? 2.3f : 3.1f);
                // Defenders of a keep start inside it, and its attackers outside.
                bool south=Plan.goal==Goal.Hold?!ally:ally;
                float front=south?Field.South:Field.North,z=front+row*2.1f;
                int tier=roster.TierAt(i);
                int sort=CompanySetup.Index(role);
                House? folk=ally && Plan.mix!=null?roster==Plan.friends?People(sort,seen[sort]++):Plan.allied:null;
                int recruit=i-roster.foot+Plan.volunteers.Count;
                bool call=ally && role==Role.Infantry && roster==Plan.friends && recruit>=0;
                Loadout plain=null;
                var deserter=!ally && roster==Plan.enemies && Plan.runaways!=null?Plan.runaways.deserters[i]:null;
                if(deserter!=null){plain=deserter.arms;folk=deserter.house;}
                if(call)
                {
                    folk=Plan.volunteers[recruit];
                    plain=new Loadout{helm=false,head=0,legs=0,boots=false};
                    HouseArms.Issue(plain,role,folk.Value,0,recruit);
                }
                if(role==Role.Archer || role==Role.Mage) z+=3.6f;
                if(role==Role.Cavalry) x+=(i%span>=width*.5f ? 4 : -4);
                if(ally && Mathf.Abs(x)<1.35f && Mathf.Abs(z-front-4)<2) x-=1.75f;
                if(Plan.Walled && team!=Stormers && role==Role.Archer && Field.Closed && perches<RampartSpots)
                {
                    // Skip the stretch above each ladder.
                    int k=perches++/2;
                    float side=perches%2==0?-1:1, along=6+k*2.2f+(k>=2?2.4f:0);
                    var archer=Spawn(team,role,side*along,2.65f,tier:tier,folk:folk);
                    archer.Perch(Battlefield.WallTop);
                    archer.Slot=slots[(int)archer.Division]++;
                    if(!ally && Plan.difficulty==Temper.Elite) archer.Train(15);
                    if(ally){archer.transform.rotation=Quaternion.Euler(0,180,0);groups[(int)archer.Division]++;if(OnExpedition)archer.Courage=Mood(archer);}
                    continue;
                }
                int kind=CompanySetup.Index(role);
                var setup=Plan.formation[kind];
                Vector3 origin=Field.Point(x,south?-z:z);
                if(ally && Plan.deploy && Plan.goal!=Goal.Hold)
                {
                    var d=Orders(setup.group);
                    origin=Field.Clamp(d.Point+d.Offset(slots[kind+1],roster[kind]));
                }
                var spawn=ClearSpawn(origin);
                var u=Spawn(team,role,spawn.x-Field.Center.x,spawn.z-Field.Center.z,plain,tier:tier,folk:folk);
                u.transform.rotation=Quaternion.Euler(0,south?0:180,0);
                if(deserter!=null){u.Runaway=deserter;u.Title=deserter.Name;}
                if(call)u.Train(-18);
                else if(ally && Trainer(setup,out int taught)==Officer.Protector)u.Train(14+taught);
                if(ally && OnExpedition)u.Courage=Mood(u);
                u.Slot=slots[(int)u.Division]++;
                if(!ally && Plan.difficulty==Temper.Elite) u.Train(15);
                if(ally) groups[(int)u.Division]++;
            }
            RaiseColors(team,first);
            if(!ally) RaiseWarlord(slots);
        }

        // Companions march beside the captain and never count toward the roster.
        void DeployHeroes()
        {
            for(int i=0;i<Plan.heroes.Count;i++)
            {
                var (id,hero)=Plan.heroes[i];
                float side=(i%2==0?-1:1)*(2.6f+i/2*1.8f);
                var at=ClearSpawn(Field.Point(side,Plan.goal==Goal.Hold?Field.North+2:-3-Field.South));
                var u=Spawn(Company.Guard,Hero.Job(id),at.x-Field.Center.x,at.z-Field.Center.z,hero.gear);
                if(hero.rides && !Plan.Walled){u.Ride=new Steed(models,u.Position,hero.gear.breed,hero.gear.breedGrade);u.Mount(true);}
                u.Train(25+10*hero.level);
                u.Champion=id;u.Title=Notables.Pal(id);
                TakeCharge(u,id);
                u.Slot=groups[(int)u.Under]++;
            }
        }

        // Keep reinforcements and crowded custom ranks outside rocks, horses and other soldiers.
        Vector3 ClearSpawn(Vector3 origin)
        {
            Vector3 p=origin;
            for(int i=0;i<240;i++)
            {
                bool crowded=Plan.rows!=null && Field.Spiked(p) || Field.Blocked(p+Vector3.up,p+Vector3.up+Vector3.forward*.12f,.83f)
                    || (Horse.Root.position-p).sqrMagnitude<2.7f;
                if(!crowded)
                    foreach(var u in units)
                        if(u.Present && (u.Position-p).sqrMagnitude<1.96f){crowded=true;break;}
                if(!crowded)return p;
                p=Field.Clamp(origin+Quaternion.Euler(0,137.5f*i,0)*Vector3.forward*(1.5f*Mathf.Sqrt(i+1)));
            }
            return p;
        }

        // A charge through empty ground is always unrestricted. Sight and cover
        // determine which division the captain can point out to the company.
        public Group AimDivision(Ray sightline)
        {
            sightline.origin=sightline.GetPoint(Mathf.Max(0,Vector3.Dot(Player.Chest-sightline.origin,sightline.direction)));
            Group target=Group.All;
            float nearest=float.PositiveInfinity;
            foreach(var u in units)
            {
                if(u.Team!=Company.Raider || !u.Present || (u.Position-Player.Position).sqrMagnitude>Sight*Sight) continue;
                float height=u.Mounted?2.8f:2;
                var bounds=new Bounds(u.Position+Vector3.up*(height*.5f),new Vector3(1.45f,height,1.45f));
                if(Vector3.Dot(bounds.center-sightline.origin,sightline.direction)<=0)continue;
                if(!bounds.IntersectRay(sightline,out float depth) || depth>=nearest || Field.Blocked(sightline.origin,u.Chest)) continue;
                nearest=depth;target=u.Division;
            }
            return target;
        }

        public void Issue(Group group,Order instruction,Vector3 point,Group target=Group.All)
        {
            Withdrawing=false;
            TakeBack();
            foreach(var o in troopOrders)
            {
                if(group!=Group.All && o!=Orders(group)) continue;
                o.CancelSpecial();
                o.Order=instruction;
                o.Watch=o.Led=false;
                o.Priority=instruction==Order.Charge?target:Group.All;
                o.Point=Field.Clamp(point);
                o.Forward=chase.Heading*Vector3.forward;
                if(instruction==Order.Advance) o.Point=Field.Clamp(o.Point+o.Forward*6);
                if(instruction==Order.Withdraw) o.Point=Field.Clamp(o.Point-o.Forward*6);
            }
            Regroup=Orders(Group.All).Order==Order.Follow;
            foreach(var unit in units)
                if(unit.Team==Company.Guard && (group==Group.All || unit.Under==group) && unit.Brain!=null)
                    unit.Brain.Think=unit.Brain.Repath=0;
            Announce(group+"   /   "+instruction+(Orders(group).Priority==Group.All?"":"   /   "+target));
            cues.Play("Horn",.3f);
            if(instruction==Order.Charge) Shout(Company.Guard);
        }

        void UpdateCommand(float dt)
        {
            NoticeLeft-=dt;
            if(UnderOrders){FollowOrders();return;}
            int present=0;
            foreach(var u in units) if(u.Present && u.Team==Company.Raider) present|=1<<(int)u.Division;
            foreach(var d in troopOrders)
                if(d.Priority!=Group.All && (present&(1<<(int)d.Priority))==0) d.Priority=Group.All;
            var c=Controls;
            if(c.Tactics) Tactical=!Tactical;
            if(c.Pad && c.Commanding && Tactical)
            {
                if(c.Command==0){c.Command=-1;c.PassOrder=true;}
                if(c.FireOrder){c.FireOrder=false;c.Salvo=true;}
            }
            if(c.GroupNext) {Selected=NextGroup(Selected); Announce(Selected.ToString());}
            if(c.Split) Split(Selected);
            if(c.Lead) HandOver(Selected);
            if(c.Face) Face(Selected);
            if(c.PassOrder) RideThrough(Selected,AimDivision(chase.Aim));
            if(c.Salvo) Volley(Selected);
            if(c.Order) Issue(Group.All,Regroup?Order.Charge:Order.Follow,Player.Position);
            if(c.Command>=0 || c.Focus)
            {
                var ray=chase.Aim;
                var point=Player.Position;
                var order=c.Focus ? Order.Hold : (Order)c.Command;
                if(order==Order.Hold)
                {
                    var terrain=Terrain.activeTerrain.GetComponent<TerrainCollider>();
                    point=terrain.Raycast(ray,out var h,90) ? h.point : ray.GetPoint(32);
                }
                Issue(Selected,order,point,order==Order.Charge?AimDivision(ray):Group.All);
            }
            if(c.Formation || c.Spacing || c.FireOrder || c.RideOrder)
            {
                var d=Orders(Selected);
                Rank next=d.Shape==Rank.Shieldwall?Rank.Line:d.Shape+1;
                float gap=d.Gap>2 ? 1.1f : d.Gap<1.5f ? 1.65f:2.6f;
                bool hold=!d.HoldFire, walk=!d.OnFoot;
                foreach(var o in troopOrders)
                {
                    if(Selected!=Group.All && o!=d) continue;
                    if(c.Formation)o.Shape=next;
                    if(c.Spacing)o.Gap=gap;
                    if(c.FireOrder){o.HoldFire=hold;o.VolleyAt=0;o.Release=false;}
                    if(c.RideOrder){o.OnFoot=walk;o.PassUntil=0;o.Regrouping=false;}
                }
                Announce(c.FireOrder ? hold?"Hold fire":"Fire at will" : c.RideOrder ?
                    walk?"Dismount":"Remount" : $"{Selected}   /   {d.Shape}   /   {d.Interval:0.0} m");
            }
            SpecialOrders();
            Counsel(dt);
            Captaincy(dt);
            Direct(dt);
        }

        // The enemy's plan. It goes on when nobody commands the company.
        void Direct(float dt)
        {
            UpdateWarlord(dt);
            planTimer-=dt;
            if(planTimer>0) return;
            planTimer=2;
            attackFlanks=Count(Company.Guard)>1 && Plan.difficulty!=Temper.Recruit;
            OpponentPlan=Commanded && Stance!=Stance.Press?StanceName:InLastStand?"Last stand":Plan.goal==Goal.Hold?"Storm the walls":Plan.goal==Goal.Siege && Field.Closed?"Guard gate":
                Plan.goal==Goal.Defend || Plan.goal==Goal.Control?"Contest standard":
                Commanded?StanceName:attackFlanks?"Pin and flank":"Pursue";
        }

        void DriveSoldier(Fighter u,float dt)
        {
            var ai=u.Brain;
            ai.ThinkAbout(u,this,dt);
            var enemy=u.Target;
            if(Field.InnerHP>0 && FightAtGate(u,dt))return;
            if(u.Climbing){u.Move(Vector3.zero,Vector3.zero,dt,Field);return;}
            // Mages in a ritual stand still until it is over.
            if(Chanting(u)){u.Blocking=false;u.Move(Vector3.zero,Vector3.ProjectOnPlane(rites[(int)u.Team].Target-u.Position,Vector3.up).normalized,dt,Field);return;}

            bool allied=u.Team==Company.Guard, storming=!Raiding && Plan.Walled && u.Team==Stormers, led=allied || Commanded;
            var order=allied?Orders(u.Under):foeOrders[(int)u.Division];
            if(allied && GuardCaptain(u,dt))return;
            if(allied && TowerDuty(u,order,dt))return;
            var preference=order.Spears?ArmOrder.Polearms:order.Weapons;
            bool specified=allied && preference!=ArmOrder.Automatic && !u.Perched && PreferredBlade(u,preference);
            bool holdFire=allied && (order.HoldFire || specified);
            if(ai.Charging>0)
            {
                if(!enemy || u.Flash>0 || u.Stagger>0 || holdFire || ai.Fleeing || order.Order==Order.Retreat ||
                   Field.Blocked(u.Chest,enemy.Chest))
                {
                    ai.Charging=0;ai.Magic=1;
                }
                else
                {
                    // Stand still, shield down, and keep facing the target until the bolt flies.
                    u.Blocking=false;
                    u.Move(Vector3.zero,Vector3.ProjectOnPlane(enemy.Position-u.Position,Vector3.up).normalized,dt,Field);
                    ai.Charging=Mathf.Max(0,ai.Charging-dt);
                    if(ai.Charging==0) Cast(u,Art.Starbolt,enemy.Chest);
                    return;
                }
            }
            if(allied && order.VolleyAt>0 && AimVolley(u,enemy,dt))return;
            if(u.Perched && WallCombat(u,dt))return;
            if(u.Perched)
            {
                if(u.Shots>0){if(!holdFire) HoldRampart(u,enemy,dt);return;}
                u.Descend(Field.Ladders[u.Position.x<Field.Center.x?0:1].landing+Vector3.forward);
                u.Bow=false;
            }
            if(allied && u.Ride!=null && u.Ride.Alive && order.OnFoot==u.Mounted)
            {
                if(u.Mounted) {u.Mount(false);u.Ride.Root.position=Field.Clamp(u.Position+Vector3.right*1.3f);}
                else if((u.Position-u.Ride.Root.position).sqrMagnitude<=4) u.Mount(true);
                else
                {
                    var approach=ai.Travel(u,this,u.Ride.Root.position,4,"Remount");
                    u.Move(approach,approach,dt,Field);return;
                }
            }
            if(!InLastStand && (allied && Withdrawing && (u.Health*2<u.MaxHealth || u.Job==Role.Archer) || ai.Fleeing || led && order.Order==Order.Retreat))
            {
                var exit=Field.Exit(u.Position,allied!=(Plan.goal==Goal.Hold));
                if((exit-u.Position).sqrMagnitude<6) {u.Rout();return;}
                var escape=ai.Travel(u,this,exit,5,"Flee");
                u.Move(escape,escape,dt,Field);return;
            }
            if(!enemy && Plan.goal is not (Goal.Siege or Goal.Hold or Goal.Control)) return;
            var toward=enemy ? enemy.Position-u.Position : Vector3.forward*100;
            toward.y=0;
            float distance=toward.magnitude;
            bool returning=allied && order.Regrouping && (u.Position-order.Point).sqrMagnitude>25;
            bool engage=!returning && distance<2.5f;
            var face=toward.normalized;
            Vector3 destination=enemy ? enemy.Position : Field.Objective;
            string intent="Press";
            bool ordered=false;
            bool behindWall=enemy && Field.Blocked(u.Chest,enemy.Chest);
            bool guardGate=Field.Closed && !storming && behindWall;
            bool reliefFight=u.ReliefFor>=0 || enemy && enemy.ReliefFor>=0 && distance<16 && u.Slot%2==0;
            // When only a few are left on both sides, the mages close in as well, or it takes minutes until somebody wins.
            bool shouldShoot=(u.Loaded || u.Job==Role.Mage && u.Gear.field.Offensive && (Count(u.Team)>3 || enemy && Count(enemy.Team)>3)) &&
                distance>3.1f && !holdFire && !behindWall;
            if(u.Swing<=0)
            {
                u.Bow=shouldShoot && u.Loaded;
                if(!specified && !shouldShoot && enemy && u.CanAttack)ChooseBlade(u,enemy);
            }
            // A division that holds a place defends it together, and then goes back. A shieldwall never opens.
            if(!engage && allied && enemy && order.Order==Order.Hold && !order.Regrouping && order.Shape!=Rank.Shieldwall && !order.Spears && !u.Bow && !behindWall)
            {
                float ground=order.Guard==Defense.Reserve?5:u.Mounted?16:9;
                engage=distance<ground && Vector3.ProjectOnPlane(enemy.Position-order.Point,Vector3.up).sqrMagnitude<ground*ground;
            }
            // Nobody leaves the stakes for an enemy on the other side.
            if(engage && allied && Plan.camp && order.Order==Order.Hold && Field.Sheltered(enemy.Position,u.Position)) engage=false;
            if(led && order.Order!=Order.Charge && !engage)
            {
                destination=order.Order==Order.Follow ? Player.Position : order.Point;
                if(order.Guard!=Defense.Free)
                {
                    int width=Mathf.Min(6,groups[(int)u.Under]);
                    if(width>0)destination+=new Vector3((u.Slot%width-(width-1)*.5f)*1.35f,0,u.Slot/width*1.45f);
                }
                else destination+=order.Offset(u.Slot,allied?groups[(int)u.Under]:foeGroups[(int)u.Division]);
                if(u.Division==Group.Bows || u.Division==Group.Mystics) destination-=order.Forward*2.8f;
                // The captain of a division stands in front of it.
                if(u.Heads!=Group.All && order.Shape!=Rank.Square) destination=(order.Order==Order.Follow?Player.Position:order.Point)+order.Forward*(u.Heads is Group.Bows or Group.Mystics?-1:1.8f);
                ordered=true;
                intent="Form";
            }
            else if(!allied && Plan.robbers!=null && !engage && !shouldShoot && u.Slot%2==0 &&
                Field.NextWagon(u.Position,out var cart) && distance>4)
            {
                destination=cart;intent="Raid wagon";ordered=true;
            }
            else if(storming && Field.Closed && Field.Inside(u.Position) && !engage && u.Slot%2==0 && (!enemy || distance>5))
            {
                destination=Field.Door+Vector3.forward*2;intent="Unbar";ordered=true;
            }
            else if(!reliefFight && !Raiding && Field.Closed && (storming ? !Field.Inside(u.Position) : !enemy || behindWall || distance>14))
            {
                destination=Field.Door+new Vector3((u.Slot%9-4)*1.2f,0,6.5f-Mathf.Abs(u.Slot%9-4)*.6f+u.Slot/9*1.4f);
                intent="Hold gate";
                ordered=true;
                if(storming && SiegeDuty(u,out destination,out intent)) return;
                if(storming && intent!="Cover" && (u.Position-Field.Door).sqrMagnitude<13)
                {
                    face=Vector3.forward;
                    u.Bow=false;
                    if(u.CanAttack) u.StartSwing();
                }
            }
            else if(!reliefFight && !Raiding && !InLastStand && (!allied || order.Priority==Group.All || !enemy || enemy.Division!=order.Priority) &&
                (Plan.goal is Goal.Control or Goal.Siege or Goal.Defend or Goal.Hold) && !engage &&
                (!shouldShoot || !enemy || distance>19) && (!Plan.Walled || storming || distance>9) && (u.Slot%2==0 || !enemy))
            {
                destination=Field.Objective+Vector3.right*(u.Slot%5-2);
                intent="Contest";
                ordered=true;
            }
            else if(u.Mounted && distance>8 && (allied || attackFlanks) && Elapsed<4)
            {
                destination+=Vector3.right*ai.Flank*6; intent="Flank";
            }
            else if(!allied && attackFlanks && u.Job==Role.Infantry && u.Slot%3==2 && distance>4)
            {
                destination+=Vector3.Cross(Vector3.up,face)*ai.Flank*2.6f;
                intent="Envelop";
            }
            if(!holdFire && SoldierSpell(u,enemy,behindWall,distance) && ai.Charging>0)return;
            // Riders in the open never stand still in front of the enemy.
            if(!ordered && !order.Regrouping && u.Mounted && !behindWall && (order.PassUntil==0 && !holdFire && Harry(u,enemy,distance,dt) || Gallop(u,enemy,distance,dt))) return;
            float range=shouldShoot?Bowshot(u,enemy):u.Reach*.76f;
            // Soldiers hurry over open ground and slow down before they meet the enemy.
            float speed=u.Mounted?9+u.Gear.riding*.67f:ordered || Field.Open && distance>16?3.9f:2.7f;
            float remain=Vector3.Distance(destination,u.Position);
            bool move=ordered?remain>.85f:behindWall || distance>range;
            Vector3 v=move ? ai.Travel(u,this,Field.Clamp(destination),speed,intent):Vector3.zero;
            if(shouldShoot && !ordered && distance<6 && distance>3.2f) v=-face*1.65f;
            if(move && (ordered || behindWall || u.Mounted) && v.sqrMagnitude>.01f) face=v.normalized;
            bool skilled=allied || Plan.difficulty!=Temper.Recruit;
            if(skilled && enemy && !u.Bow && distance<enemy.Reach+.35f && enemy.WindingUp &&
               ai.Retaliate<=0 && u.CanAttack && u.Stagger<=0)
            {
                ai.Retaliate=Plan.difficulty==Temper.Elite?1.15f:1.8f;
                if(ai.StrikeIndex++%4==2) u.Dodge(Vector3.Cross(Vector3.up,face)*ai.Flank);
                else {ai.Defend=.44f;u.GuardLine=enemy.Cut;}
            }
            u.Blocking=ai.Defend>0 && !u.Bow && !u.WindingUp && u.Stagger<=0;
            if(enemy && enemy.Mounted && u.Gear.weapon.Has(Trait.Braces) && distance<5 && distance>2.35f)
                u.Blocking=true;
            if(allied && order.Watch && ordered && !engage && !move && !shouldShoot) face=order.Forward;
            bool wall=led && order.Shape==Rank.Shieldwall && !u.Mounted &&
                order.Order is Order.Hold or Order.Advance or Order.Withdraw or Order.Follow;
            if(wall && !engage)
            {
                v=Vector3.ClampMagnitude(v,2.5f);
                if(u.ShieldUp && u.Cooldown<=0 && u.Stagger<=0)
                {
                    u.Blocking=true;
                    face=behindWall?order.Forward:toward.normalized;
                }
            }
            else if(TakesCover(u,distance) && !shouldShoot)
            {
                u.Blocking=true;
                v*=.72f;
                face=behindWall && !allied?face:toward.normalized;
            }
            if(!SetSpears(u,order,specified,ref v,ref face))
                AvoidCrowd(u,ref v,wall || order.Spears?1.05f:1.52f);
            u.Move(u.WindingUp && !u.Mounted ? Vector3.zero : v,face,dt,Field);
            if(!enemy || !u.CanAttack || distance>range+.34f || behindWall || guardGate) return;
            if(shouldShoot)
            {
                if(u.Shots<=0)return;
                u.Shots--;
                projectiles.Launch(u,enemy.Chest+enemy.Motion*(distance/40)+Stray(u,distance),false);
                Alarm(enemy);
                cues.Play("Bow",u.Position,.35f);
                u.Shoot(Weaponry.Of(u.Gear.ranged).rest);
            }
            else if(skilled && KickGuard(u,enemy,distance)) {}
            else if(u.InArc(enemy) && Mathf.Abs(enemy.Position.y-u.Position.y)<2.4f)
            {
                var side=(Line)((ai.StrikeIndex++ + u.Slot)%4);
                u.LowStrike=enemy.Mounted;
                u.StartSwing(skilled && ai.StrikeIndex%4==0,side);
            }
        }

        // How far a soldier shoots. High ground adds to it, and shooting uphill takes away.
        float Bowshot(Fighter u,Fighter enemy)
        {
            // Spells do not carry as far as arrows.
            if(!Field.Open || !u.Loaded) return Mathf.Min(19,Sight);
            return Mathf.Min(27+(enemy?Mathf.Clamp((u.Position.y-enemy.Position.y)*2,-5,9):0),Sight);
        }
        // Long shots land around their mark rather than on it.
        static Vector3 Stray(Fighter u,float distance)
        {
            float wide=Mathf.Max(0,distance-15)*.06f,turn=u.Shots*2.4f+u.Slot;
            return new Vector3(Mathf.Sin(turn),Mathf.Cos(turn*1.7f)*.4f,Mathf.Cos(turn))*wide;
        }
        // Enemies that somebody on the player's side can see. In fog and at night an army has to look for the other.
        public bool Spotted(Fighter enemy)
        {
            if(!Field.Open) return true;
            float far=Sight*Sight*1.7f;
            foreach(var u in units) if(u.Present && u.Team==Company.Guard && (u.Position-enemy.Position).sqrMagnitude<far) return true;
            return false;
        }

        // Choose a pike for a charge and a shield-compatible arm for close foot combat.
        void ChooseBlade(Fighter u,Fighter enemy)
        {
            if(u.MeleeSlot==0 && u.NextBlade()==0)return;
            bool charge=u.Mounted || enemy.Mounted;
            int slot=0;
            int Score(Weapon weapon)=>charge?(weapon.Has(u.Mounted?Trait.Couches:Trait.Braces)?2:0):
                u.Shield>0 && u.Gear.field.Count(Carry.Shield)>0 && Arsenal.weapons[(int)weapon].shield?1:0;
            int best=Score(u.Primary);
            for(int i=1;i<FieldKit.Slots;i++)
            {
                var item=u.Gear.field[i];
                if(item<Carry.Sword)continue;
                int score=Score(FieldKit.Melee(item));
                if(score>best){best=score;slot=i;}
            }
            if(u.MeleeSlot!=slot)u.Draw(slot,Arsenal);
        }

        bool SoldierSpell(Fighter u,Fighter enemy,bool blocked,float distance)
        {
            var kit=u.Gear.field;
            var ai=u.Brain;
            if(!kit.casting || ai.Magic>0 || !u.CanAttack)return false;
            Art? choice=null;
            var target=u.Chest;
            if(kit.Has(Art.Mend))
                foreach(var friend in units)
                    if(friend.Present && friend.Team==u.Team && friend.Health<friend.MaxHealth*.45f &&
                        (friend.Position-u.Position).sqrMagnitude<81){choice=Art.Mend;break;}
            if(!choice.HasValue && enemy && !blocked && distance<23)
            {
                var next=ai.UseReserve?kit.reserve:kit.opening;
                if(kit.Has(Art.Comet) && Useful(u,Art.Comet,enemy,distance,out target))choice=Art.Comet;
                else if(Useful(u,next,enemy,distance,out target))choice=next;
                else if(Useful(u,kit.Other(next),enemy,distance,out target))choice=kit.Other(next);
            }
            if(!choice.HasValue)return false;
            Art art=choice.Value;
            ai.UseReserve=art==kit.opening;
            ai.Magic=u.Job==Role.Mage?6:14;
            if(art==Art.Starbolt){ai.Charging=1.15f;return true;}
            Cast(u,art,target);
            return true;
        }

        void HoldRampart(Fighter u,Fighter enemy,float dt)
        {
            if(!enemy) return;
            var toward=enemy.Position-u.Position;toward.y=0;
            u.Bow=true;
            u.Move(Vector3.zero,toward,dt,Field);
            if(!u.CanAttack || toward.magnitude>Mathf.Min(26,Sight+4) || Field.Blocked(u.Chest,enemy.Chest)) return;
            if(SoldierSpell(u,enemy,false,toward.magnitude))return;
            u.Shots--;
            projectiles.Launch(u,enemy.Chest+enemy.Motion*(toward.magnitude/40),false);
            Alarm(enemy);
            cues.Play("Bow",u.Position,.35f);
            u.Shoot(u.Gear.ranged<=Launcher.Javelin?2.35f:Weaponry.Of(u.Gear.ranged).rest);
        }

        // Reuse the bins for this bounded arena. A cell is wider than a separation
        // radius plus one movement step, so the eight neighbours suffice.
        readonly Dictionary<Vector2Int,List<Fighter>> cells=new();
        static Vector2Int Cell(Vector3 p)=>new(Mathf.FloorToInt(p.x/3),Mathf.FloorToInt(p.z/3));

        void IndexSoldiers()
        {
            foreach(var cell in cells.Values) cell.Clear();
            foreach(var soldier in units)
            {
                if(!soldier.Present) continue;
                var id=Cell(soldier.Position);
                if(!cells.TryGetValue(id,out var cell)) cells[id]=cell=new List<Fighter>(6);
                cell.Add(soldier);
            }
        }

        void AvoidCrowd(Fighter unit,ref Vector3 velocity,float interval)
        {
            var p=unit.Position;
            var centre=Cell(p);
            for(int x=centre.x-1;x<=centre.x+1;x++)
                for(int z=centre.y-1;z<=centre.y+1;z++)
                {
                    if(!cells.TryGetValue(new Vector2Int(x,z),out var cell)) continue;
                    foreach(var mate in cell)
                    {
                        if(unit==mate || mate.Team!=unit.Team || !mate.Present) continue;
                        Vector3 offset=p-mate.Position;
                        if(offset.sqrMagnitude>=Mathf.Min(2.3f,interval*interval)) continue;
                        offset.y=0;
                        velocity+=offset.normalized*((interval-offset.magnitude)*3);
                    }
                }
        }
    }
}
