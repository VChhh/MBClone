using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        public BattlePlan Plan {get;private set;} = new();
        public Armory Arsenal {get;private set;}
        bool ownsArmory;
        public Art Spell {get;private set;}
        public int DamageDealt {get;private set;}
        public int Wounded {get;private set;}
        public int LostGuard {get;private set;}
        public int RaiderLoss {get;private set;}
        public int Wave => Plan.waves-reserves+1;
        public string Notice {get;private set;}
        public float NoticeLeft {get;private set;}
        public float Progress {get;private set;}
        public float CastTime {get;private set;}
        public float ReadyPower {get;private set;}
        public bool Tactical {get;private set;}
        public bool Finished => State==Phase.Won || State==Phase.Lost;
        int reserves;
        Line pending=Line.Right;
        public string Mission => Inspecting?InspectionGoal:UnderOrders?ServiceOrder:Field.InnerHP>0?InnerMission:Withdrawing?WithdrawalGoal:Plan.caravan!=null?CartMission:Raiding?RaidMission:Challenging ? $"Duel on foot   /   {Mathf.CeilToInt(45-duelTime)} s" : State==Phase.Practice ? "Destroy the training target" : Plan.goal switch {
            Goal.Control => $"Control the ring   {Progress:0} / 15 s",
            Goal.Defend => $"Protect the banner   {Mathf.Max(0,Watchtime-Elapsed):0}s   |   Breach {Progress:0} / 12",
            Goal.Siege when InStreet => $"Clear the street   {Count(Company.Raider)+Waiting(Company.Raider)} left",
            Goal.Hold when InStreet => $"Hold the street   {Count(Company.Raider)+Waiting(Company.Raider)} left",
            Goal.Siege when InHall => $"Clear the great hall   {Count(Company.Raider)+Waiting(Company.Raider)} left",
            Goal.Hold when InHall => $"Last stand in the great hall   {Count(Company.Raider)+Waiting(Company.Raider)} left",
            Goal.Siege => Field.Closed ? $"Break the gate   {Mathf.CeilToInt(100f*Field.GateHP/Field.GateFull)}%   or the old wall   {Mathf.CeilToInt(100f*Field.WallHP/Field.WallFull)}%" : $"{(Plan.town?"Secure the courtyard":"Secure the keep")}   {Progress:0} / 10",
            Goal.Hold => Field.Closed ? $"{(Plan.town?"Hold the town":"Hold the keep")}   Gate {Mathf.CeilToInt(100f*Field.GateHP/Field.GateFull)}%   Old wall {Mathf.CeilToInt(100f*Field.WallHP/Field.WallFull)}%" : $"They are inside   Breach {Progress:0} / 12",
            Goal.Duel => Plan.arena ? Plan.waves==0?"Practice bout":$"Tournament   Round {Wave} / {Plan.waves+1}" : "Defeat the challenger", _ => reserves>0 ? $"Break their ranks   Wave {Wave} / {Plan.waves+1}" : "Defeat the raiders and survive"
        };

        public void Announce(string text)
        {
            Notice=text;
            NoticeLeft=1.75f;
        }

        public void SelectArt(Art spell)
        {
            if((uint)spell>=Arts.Count || CastTime>0)return;
            if(State==Phase.Ready)
            {
                if(!Arts.Allowed(spell,Plan.captain.MagicPower(Role.Captain)))return;
                Plan.art=spell;
                if(Plan.captain.field.chosen)
                {
                    if(Plan.captain.field.reserve==spell) Plan.captain.field.reserve=Plan.captain.field.opening;
                    Plan.captain.field.opening=spell;
                }
            }
            else if(!Player.Gear.field.Has(spell) || !Arts.Allowed(spell,Player.MagicPower))return;
            Spell=spell;
        }

        void DrivePlayer(float dt)
        {
            var c=Controls;
            if(!Player.Preparing) ReadyPower=0;
            if(Player.Aloft) Handy=null;
            else {Gather();Handy=Reachable();}
            if(Challenging && c.Mount)Announce("Duel on foot");
            else if(c.Mount && !Player.Aloft && UseNearby()) {}
            else if(c.Mount && !Dummy && Plan.goal==Goal.Duel && Plan.lists!=Lists.Mounted) Announce("Duel on foot");
            else if(c.Mount) ToggleMount();
            if(c.CycleArt && CastTime<=0) {SelectArt(Player.Gear.field.Other(Spell)); Announce(Spell.ToString());}
            if(Player.Cooldown<=0 && !Player.Preparing && CastTime<=0)
            {
                if(c.Sword || c.CycleWeapon)
                {
                    int next=Player.Bow?0:Player.NextBlade();
                    if(!Challenging && c.CycleWeapon && next==0 && !Player.Bow && Player.HasLauncher)Player.Bow=true;
                    else Player.Draw(next,Arsenal);
                }
                if(c.Bow && !Challenging)
                {
                    if(Player.HasLauncher)Player.Bow=true;
                    else Announce("No ranged weapon equipped.");
                }
            }
            bool zoom=c.Aim && Player.Bow;
            var delta=c.Pointer+c.Stick*8;
            if(c.Aim && Player.Preparing) {Player.Cancel(); ReadyPower=0; Announce("Feint");}
            Player.Blocking=c.Aim && !Player.Bow && Player.Cooldown<=0 && CastTime<=0 && Player.Stagger<=0;
            if(Player.Blocking)
            {
                Player.GuardLine=Armory.Direction(delta,Player.GuardLine);
                if(!Player.ManualGuard)
                    foreach(var u in units)
                        if(u.Present && u.WindingUp && u.InArc(Player)){Player.GuardLine=u.Cut;break;}
            }
            chase.Turn(Options.Turn(c.Pointer,c.Stick,dt)*(zoom?.5f:1));
            var move=Vector2.ClampMagnitude(c.Move,1);
            var facing=chase.Heading*Vector3.forward;
            var v=chase.Heading*new Vector3(move.x,0,move.y);
            if(c.Dodge && !Player.Aloft) {Player.Crouch(false);Player.Dodge(v.sqrMagnitude>.01f?v:-facing);}
            if(!Player.Floating)
            {
                if(c.Jump && CastTime<=0) Player.Jump();
                if(c.Crouch) Player.Crouch(!Player.Crouched);
            }
            if(Player.Mounted)
            {
                rideSpeed=Mathf.MoveTowards(rideSpeed,move.y*(c.Sprint?13:8)*Player.Ride.Pace*(Player.Gear.Has(Perk.Fleet)?1.08f:1),dt*(8+Player.Gear.riding));
                v=Player.transform.forward*rideSpeed;
                facing=Quaternion.Euler(0,move.x*65,0)*facing;
            }
            else if(Player.Floating) v*=c.Sprint ? 9 : 6.5f;
            else v*=CastTime>0 ? 1 : Player.Crouched ? 2.4f : c.Aim || Player.Preparing ? 2.55f : c.Sprint ? 7.9f : 5.1f;
            Player.Move(v,facing,dt,Field);
            chase.Frame(Player,false,zoom,dt);

            if(CastTime>0)
            {
                bool chanting=Chanting(Player);
                if(Player.Flash>0 && !Player.Gear.Has(Perk.Unbroken) || c.Aim || Player.DodgeTime>1.2f)
                {
                    Drop(Player);
                    CastTime=0; cues.Stop(); SpellDelay=.45f; Announce("Focus broken"); return;
                }
                // A ritual keeps its own time and ends for everybody at once.
                if(chanting){CastTime=Mathf.Max(.01f,rites[0].Left);return;}
                CastTime=Mathf.Max(0,CastTime-dt);
                if(CastTime<=0) Cast(Player,Art.Starbolt,projectiles.AimPoint(Player,chase.Aim));
                return;
            }
            if(Player.Preparing)
            {
                pending=Armory.Direction(delta,pending);
                Player.ReadyLine=pending;
                ReadyPower=Mathf.Min(1,ReadyPower+dt*1.5f);
                if(!c.Held)
                {
                    Player.StartSwing(false,pending,ReadyPower);
                    ReadyPower=0;
                }
                return;
            }
            if((c.Kick || c.Heavy && c.Aim && !Player.Bow) && Shove(Player)) return;
            if(!Player.CanAttack) return;
            if(c.Attack && CanDrop && !WallOpponent(Player,3)){DropStone();return;}
            if(Challenging && c.Fire){Announce("Duel on foot");return;}
            if(c.Fire && Spell==Art.Float && Player.Floating) Alight("You sink to the ground");
            else if(c.Fire)
            {
                if(!Player.Gear.field.Has(Spell) || !Arts.Allowed(Spell,Player.MagicPower))return;
                int cost=SpellCost(Spell);
                if(SpellDelay>0 || Mana<cost) {Announce("Recovering");return;}
                if(Spell==Art.Starbolt) { CastTime=1.15f; cues.Charge(); }
                else if(Spell==Art.Float) TakeOff();
                else Cast(Player,Spell,projectiles.AimPoint(Player,chase.Aim));
            }
            else if(c.Attack && Player.Bow)
            {
                if(Ammo<=0){Announce("Out of ammunition");return;}
                if(!Player.Loaded){Announce("The warbow is too tall for the saddle");return;}
                Ammo--;
                cues.Play("Bow");
                var aim=projectiles.AimPoint(Player,chase.Aim);
                if(Player.Mounted && !Player.Gear.Has(Perk.HorseArcher)) aim+=chase.Heading*Vector3.right*(Mathf.Sin(Elapsed*19)*Player.Speed*.066f/(1+Player.Gear.riding));
                projectiles.Launch(Player,aim,false);
                Player.Shoot(Weaponry.Of(Player.Gear.ranged).reload);
            }
            else if(!Player.Bow && (c.Attack || c.Heavy))
            {
                pending=Armory.Direction(delta,Player.Backhand || Player.Cooldown>0 ? Line.Left:Line.Right);
                Player.LowStrike=c.Move.y<-.25f;
                if (c.Held && !c.Heavy)
                {
                    Player.Preparing=true; Player.ReadyLine=pending; ReadyPower=0;
                }
                else Player.StartSwing(c.Heavy,pending);
            }
        }

        public int SpellCost(Art art)=>Player.Gear.Has(Perk.Thrift)?Arts.Cost(art)*4/5:Arts.Cost(art);

        void Cast(Fighter caster,Art art,Vector3 target)
        {
            if(!caster.Gear.field.Has(art) || !Arts.Allowed(art,caster.MagicPower))return;
            if(!Feasible(caster,art,target,out var why)){if(caster==Player) Announce(why);return;}
            if(caster==Player)
            {
                Mana-=SpellCost(art);
                Exert(2,SpellCost(art)/2f);
                cues.Stop(); cues.Report();
                SpellDelay=Arts.Rest(art);
            }
            cues.Play(art is Art.Mend or Art.Rally or Art.Ward or Art.Blink or Art.Summon?"Heal":"Fire",caster.Position);
            caster.Shoot(caster==Player?.68f:1.4f);
            if(art is Art.Mend or Art.Rally)
            {
                foreach(var u in units)
                {
                    if(u.Team!=caster.Team || !u.Present || (u.Position-caster.Position).sqrMagnitude>Grace(caster)) continue;
                    if(art==Art.Mend) u.Heal(Worn(caster,u,32+caster.Gear.focus*3));
                    else { u.Haste=7; u.Courage=100; }
                }
                projectiles.Burst(caster.Chest,4,art==Art.Mend?"+5BFFD8":"+F6DA6A");
                if(caster==Player) Announce(art==Art.Mend?"Company healed":"Rally   /   Haste");
            }
            else if(art>=Art.Ward) Weave(caster,art,target);
            else projectiles.Launch(caster,target,true,art);
        }

        void Strike(Fighter unit)
        {
            cues.Play("Swing",unit.Position,unit==Player?.5f:.3f);
            if(StrikeInner(unit))return;
            Fighter closest=null;
            float best=float.PositiveInfinity;
            Zone zone=Zone.Torso;
            bool sweep=unit==Player && (unit.Mounted || unit.Heavy) || unit.Gear.weapon.Has(Trait.Sweeps);
            if(!Raiding && !InLastStand && Field.GateHP>0 && unit.Team==Stormers &&
                !Field.Inside(unit.Position) && (unit.Position-Field.Door).sqrMagnitude<15 && unit.transform.forward.z>.25f)
            {
                HitGate(unit==Player?unit.Heavy?34:16:2);
                return;
            }
            bool met=false;
            foreach(var other in units)
            {
                if(Challenging && other!=Player && other!=rival)continue;
                if(!Armory.Contact(unit,other,out var where,Plan.friendlyFire) || Field.Blocked(unit.Chest,other.Chest)) continue;
                if(sweep){Melee(unit,other,where);met=true;}
                else
                {
                    float d=(other.Position-unit.Position).sqrMagnitude;
                    if(d>=best) continue;
                    best=d; closest=other; zone=where;
                }
            }
            if(closest) Melee(unit,closest,zone);
            else if(!met) Chop(unit);
        }

        // Soldiers wear each other down slowly, so that a battle lasts long enough to lead. Their healing is
        // as slow. The captain's own blows, and blows against the captain, count in full.
        public const float Grind=.3f;
        public int Worn(Fighter attacker,Fighter target,float harm)=>
            Mathf.Max(1,Mathf.RoundToInt(attacker==Player || target==Player || InHall?harm:harm*Grind));

        void Melee(Fighter unit,Fighter target,Zone where)
        {
            var type=unit.Cut==Line.Thrust ? Wound.Pierce : unit.Tool.wound;
            var pattern=Weaponry.Of(unit.Gear.weapon);
            int before=target.Health;
            Damage(unit,target,Worn(unit,target,Armory.Force(unit,target)*Opening(unit,target)),type,where,unit.Cut,pattern.track,trait:pattern.trait);
            if(!Challenging)Aftereffect(unit,target,before-target.Health);
        }

        public void Damage(Fighter attacker,Fighter target,int amount,Wound kind=Wound.Cut,
            Zone zone=Zone.Torso,Line? incoming=null,int track=-1,bool distant=false,Trait trait=Trait.None)
        {
            if(Challenging && (target!=rival && target!=Player || attacker!=Player && attacker!=rival))return;
            if(!Playing || InTown || !target.Present || attacker==target ||
                (target.Team==attacker.Team && !Plan.friendlyFire)) return;
            if(zone==Zone.Mount && target.Mounted)
            {
                target.Ride.Hit(target.Gear.Has(Perk.Saddleborn)?Mathf.CeilToInt(amount*.75f):amount);
                if(!target.Ride.Alive)
                {
                    target.Mount(false);
                    target.Stun(1.1f,true);
                    if(target==Player){ rideSpeed=0; Announce(target.Ride==Horse?"Rowan fell":"Your horse fell"); }
                }
                projectiles.Burst(target.Position+Vector3.up,.8f);
                return;
            }
            bool practising=OnExpedition && attacker==Player && target.Team==Company.Raider && (uint)track<Marches.WeaponCount;
            if(practising) amount+=World.Proficiency(track);
            if(target==Player) amount=Mathf.Max(1,Mathf.RoundToInt(amount*Plan.harm));
            if(Plan.camp) amount=Mathf.Max(1,Mathf.CeilToInt(amount*Behind(attacker,target)));
            // Battlements cover the archers who stand on them.
            if(target.Perched && !attacker.Perched) amount=Mathf.CeilToInt(amount*.3f);
            // Shooting down from the wall adds force.
            else if(attacker.Perched && kind==Wound.Pierce) amount=Mathf.RoundToInt(amount*1.6f);
            if(distant) Alarm(target);
            int shield=target.Shield;
            int taken=target.Hit(amount,attacker.Position,kind,zone,incoming,trait);
            if((trait&Trait.Splits)!=0 || attacker.Gear.Has(Perk.ShieldBreaker)) target.Shield=Mathf.Max(0,target.Shield*2-shield);
            cues.Impact(target.Position,taken<=0 || shield>target.Shield,!target.Alive);
            if(shield>0 && target.Shield==0 && (target==Player || attacker==Player)) Announce("Shield broken");
            if(taken<=0)
            {
                if(target.Blocking && incoming.HasValue)
                {
                    attacker.Stun(target.Gear.Has(Perk.Duelist)?.5f:.2f);
                    projectiles.Burst(target.Chest,.52f,"+BAF0FF");
                    if(target==Player) Announce("Parried");
                }
                return;
            }
            if(kind==Wound.Frost) target.Chill=4;
            if(kind==Wound.Blunt && taken>=40) target.Stun(.68f,true);
            if(attacker==Player)
            {
                HitMarker=.22f;
                DamageDealt+=taken;
                if(practising) Exert(track<4?0:1,taken/3f);
                if(practising && World.Practise(track,taken,distant))
                    Announce(Marches.WeaponName(track)+"   /   Rank "+World.Proficiency(track));
                if(!target.Alive && target.Team!=Player.Team && !target.Summoned)
                {
                    Kills++;
                }
            }
            // A spirit is nobody's loss.
            if(!target.Alive && !target.Summoned)
            {
                if(target.Team!=attacker.Team) Credit(attacker);
                Subdue(attacker,target,kind);
                Unhorse(target);
                LeaveBehind(target);
                if(target.Title!=null && !Plan.arena && target.Runaway==null) Mourn(target);
                if(target.Team==Company.Guard) LostGuard++;
                if(target.Team==Company.Raider) RaiderLoss++;
                // One death matters less to a larger army.
                float shock=14*Mathf.Min(1,8f/Mathf.Max(1,Count(target.Team)));
                foreach(var other in units)
                    if(other.Present && other.Team==target.Team && (other.Position-target.Position).sqrMagnitude<100)
                        other.Courage-=shock*Firmness(other);
                if(target.Bearer) ColorsLost(target);
            }
            projectiles.Burst(target.Chest,.6f);
        }

        public void RideContact(Fighter rider,float dt)
        {
            Impale(rider);
            if(!rider.Mounted) return;
            rider.Ride.Follow(rider,dt);
            if(rider.Speed>2.5f && rider.Ride.Strode) cues.Play("Hoof",rider.Position,.45f);
            if(rider.CollisionDelay>0 || rider.Speed<(rider.LanceDelay>0?4.5f:6)) return;
            foreach(var victim in units)
            {
                if(victim.Team==rider.Team || !victim.Present) continue;
                var d=victim.Position-rider.Position;
                bool lance=rider.Couched && rider.LanceDelay<=0;
                if(d.sqrMagnitude>(lance?10:2.8f) || Vector3.Dot(d.normalized,rider.transform.forward)<.68f) continue;
                // The first enemy takes the full weight. Those behind him are run down at less speed.
                bool first=rider.LanceDelay<=0;
                rider.CollisionDelay=.16f;
                rider.LanceDelay=LanceRest;
                if(rider.Brain!=null) rider.Brain.Struck=true;
                if(victim.Braced && Vector3.Dot(victim.transform.forward,-d.normalized)>.35f)
                {
                    Damage(victim,rider,Worn(victim,rider,65),Wound.Pierce,Zone.Mount);
                    rider.Stun(.7f);
                    if(rider==Player) rideSpeed=0;
                }
                else
                {
                    if(first && Plan.flankShock && Field.Open && rider.Speed>=6)FlankContact(rider,victim);
                    if(rider==Player) rideSpeed*=Shoved; else rider.Slow(Shoved);
                    Damage(rider,victim,Worn(rider,victim,rider.Speed*(lance?rider.Gear.Has(Perk.Lancer)?8.75f:7:first?2:1)),lance?Wound.Pierce:Wound.Blunt,track:lance?Weaponry.Of(rider.Gear.weapon).track:-1);
                    victim.Stun(.62f,true);
                    victim.Push(Vector3.Cross(Vector3.up,rider.transform.forward)*(Vector3.Dot(d,rider.transform.right)<0?-1:1));
                }
                break;
            }
        }

        // How long a banner has to be protected. The enemy's march there does not count.
        float Watchtime=>75+Mathf.Max(0,Field.Opening-16)/3;

        void ResolveBattle(float dt)
        {
            if(Raiding)
            {
                if(Player.Alive)return;
                EndRaid();
            }
            if(!Player.Alive && !CarryOn()){End(false);return;}
            if(State==Phase.Practice)
            {
                if(!Dummy.Alive) End(true);
                return;
            }
            if(InLastStand){ResolveHall(dt);return;}
            Relieve();
            if(Count(Company.Raider)==0)
            {
                if(reserves>0)
                {
                    reserves--;
                    if(Plan.goal==Goal.Duel) NextRival();
                    else Deploy(Company.Raider,Plan.enemies);
                    hud.SetScreen(State);
                    Announce("Reinforcements");
                    cues.Play("Horn");
                }
                else if(Plan.goal is not (Goal.Control or Goal.Siege)) {End(true);return;}
            }
            if(Plan.goal is Goal.Rout or Goal.Duel) return;
            int mine=0,theirs=0;
            foreach(var u in units)
                if(u.Present && !u.Climbing && (u.Position-Field.Objective).sqrMagnitude<=16)
                    if(u.Team==Company.Guard) mine++; else theirs++;
            // A ring that both sides fight over belongs to nobody until one of them has twice as many there.
            int balance=mine-theirs;
            if(!Plan.Walled && Mathf.Max(mine,theirs)<2*Mathf.Min(mine,theirs)) balance=0;
            int direction=Plan.goal is Goal.Defend or Goal.Hold ? -1 : 1;
            Progress=Mathf.Clamp(Progress+Mathf.Sign(balance)*direction*(balance==0?0:dt),0,16);
            if(Plan.goal==Goal.Defend)
            {
                if(Progress>=12) End(false);
                else if(Elapsed>=Watchtime) End(true);
            }
            else if(Plan.goal==Goal.Hold)
            {
                if(Progress>=12 && !LastStand()) End(false);
            }
            else if(Progress>=(Plan.goal==Goal.Control?15:10) && (Plan.goal!=Goal.Siege || !LastStand())) End(true);
        }

        void End(bool victory)
        {
            Conclude(victory);
            SetPhase(victory?Phase.Won:Phase.Lost);
            if(!Learning && Plan.goal!=Goal.Duel) Rejoice(victory?Company.Guard:Company.Raider);
        }
    }

    public static class Arts
    {
        public const int Count=12;
        // Only the captain knows how to leave the ground.
        public static bool Alone(Art art)=>art is Art.Float or Art.Blink;
        public static bool Suits(Art art,Role role,int power)=>Allowed(art,power) && (!Alone(art) || role==Role.Captain);
        public static int Required(Art art)=>art switch {
            Art.Ember or Art.Rally or Art.Ward=>1,Art.Rime or Art.Mend or Art.Float or Art.Lightning or Art.Icewall or Art.Blink=>2,
            Art.Starbolt or Art.Summon or Art.Comet=>3,_=>int.MaxValue
        };
        public static bool Allowed(Art art,int power)=>(uint)art<Count && Required(art)<=power;
        public static int Cost(Art art) => art switch {
            Art.Ember or Art.Icewall=>35,Art.Rime=>25,Art.Mend or Art.Ward=>40,Art.Rally=>30,Art.Float=>12,Art.Lightning=>45,Art.Blink=>20,Art.Summon=>55,Art.Comet=>60,_=>50
        };
        // Seconds before the captain can cast again.
        public static float Rest(Art art)=>art switch {Art.Starbolt or Art.Comet=>5,Art.Blink=>1.5f,_=>3};
        public static string Note(Art art)=>art switch {
            Art.Ember=>"A ball of fire. Hurts everyone it bursts among.",
            Art.Rime=>"A ball of frost. Hurts less than fire, and slows.",
            Art.Mend=>"Heals everyone around you.",
            Art.Rally=>"Everyone around you moves faster and finds new courage.",
            Art.Starbolt=>"One strong bolt. It takes a moment, and a hit breaks it.",
            Art.Float=>"Fly over walls and heads for as long as the mana lasts.",
            Art.Ward=>"A shield of light around your people takes the next blows.",
            Art.Lightning=>"Strikes one enemy and leaps to three more. Stronger in the rain.",
            Art.Icewall=>"A wall of ice blocks the way for fifteen seconds.",
            Art.Blink=>"Jump up to twelve metres where you look, past enemies but not through walls.",
            Art.Summon=>"A spirit guard fights beside you for thirty seconds.",
            _=>"A ritual. With two to four mages near you, call down a comet on soldiers, engines and walls."
        };
    }
}
