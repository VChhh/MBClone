using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Battlefield
    {
        public const int GateMax=1200;
        public const float WallTop=4;
        // Foot is outside the wall, Landing is inside it.
        public readonly List<(Vector3 foot,Vector3 landing)> Ladders=new();
        public bool Inside(Vector3 p)=>p.z-Center.z>3.2f;
        // Keep a walker on one side of the gatehouse and off the ends of the wall.
        public float RampartStep(float x,float step)
        {
            float side=x>=Center.x?1:-1, along=Mathf.Clamp(Mathf.Abs(x-Center.x)+step*side,5.6f,27);
            // Nobody steps over a gap in the wall.
            if(Breached && side>0)
            {
                float left=BreachX-BreachWidth*.5f-.4f,right=BreachX+BreachWidth*.5f+.4f;
                along=x-Center.x<BreachX?Mathf.Min(along,left):Mathf.Max(along,right);
            }
            return Center.x+side*along;
        }

        readonly Transform[] ladderFrames=new Transform[2];
        public void TiltLadder(int side,float raised)
        {
            ladderFrames[side].localRotation=Quaternion.Euler(Mathf.Lerp(-89,10,raised),0,0);
        }
        void RaiseLadders()
        {
            for(int side=-1;side<=1;side+=2)
            {
                float x=12*side;
                BuildStairs(side);
                Ladders.Add((Point(x,1),Point(x,5.4f)));
                var frame=Node(null,"Ladder",Point(x,1.25f));
                ladderFrames[Ladders.Count-1]=frame;
                frame.localRotation=Quaternion.Euler(10,0,0);
                foreach(float dx in new[]{-.36f,.36f}) m.Part(frame,Hide,new(dx,2.4f,0),new(.1f,4.8f,.1f));
                for(int i=1;i<11;i++) m.Part(frame,Wood,new(0,i*.43f,0),new(.72f,.08f,.08f));
            }
        }
    }

    // Allies push the ram to the gate. It only swings while someone is beside it.
    public sealed class Ram : Siegework
    {
        readonly Transform log;
        readonly Battlefield field;
        float swing=2.4f;
        public bool Arrived {get;private set;}

        public Ram(Models m,Battlefield field):base(m,"The ram",field.Point(-3,-15),500,1.6f)
        {
            this.field=field;
            for(int x=-1;x<=1;x+=2)
            {
                m.Part(root,Wood,new(x*.75f,.55f,0),new(.18f,.2f,3.3f));
                m.Part(root,Hide,new(x*.62f,2.28f,0),new(1.45f,.12f,3.5f),'b',0,x*-28);
                for(int z=-1;z<=1;z+=2)
                {
                    m.Part(root,Wood,new(x*.75f,1.25f,z*1.35f),new(.15f,1.5f,.15f));
                    m.Part(root,Ink,new(x*.95f,.42f,z*1.1f),new(.8f,.16f,.8f),'r',0,90);
                }
            }
            log=Node(root,"Log",new(0,1.15f,0));
            m.Part(log,Wood,Vector3.zero,new(.5f,3.6f,.5f),'r',90);
            m.Part(log,Steel,new(0,0,1.95f),new(.62f,.62f,.62f),'g',90);
        }

        public Vector3 Station(int i)=>root.position+root.right*(i%2==0?1.5f:-1.5f)+root.forward*(i/2%2==0?.7f:-.9f);

        // Returns true on the step that the log strikes the gate.
        public bool Tick(int crew,float dt)
        {
            if(crew==0 || !field.Closed) return false;
            var goal=field.Point(0,.35f);
            if(!Arrived)
            {
                var way=goal-root.position;way.y=0;
                Arrived=way.magnitude<.08f;
                float turn=way.magnitude>2.5f?90*dt:140*dt;
                root.rotation=Quaternion.RotateTowards(root.rotation,way.magnitude>2.5f?Quaternion.LookRotation(way):Quaternion.identity,turn);
                root.position=field.Ground(Vector3.MoveTowards(root.position,goal,dt*(.55f+.15f*Mathf.Min(crew,4))));
                return false;
            }
            root.rotation=Quaternion.identity;
            swing-=dt;
            log.localPosition=new(0,1.15f,swing>.35f?-Mathf.Min(1,(2.4f-swing)*.6f)*.9f:Mathf.Lerp(.75f,-.9f,Mathf.Max(0,swing)/.35f));
            if(swing>0) return false;
            swing=2.4f;
            return true;
        }
    }

    // Shells the wall on its own. The player can take a shot at the crosshair instead.
    public sealed class Mangonel : Siegework
    {
        readonly Transform arm;
        public float Reload {get;private set;}=5;
        public Vector3 Cup=>root.position+Vector3.up*3.1f;

        public Mangonel(Models m,Battlefield field):base(m,"The mangonel",field.Point(8,-17),300,1.4f)
        {
            for(int x=-1;x<=1;x+=2)
            {
                m.Part(root,Wood,new(x*.8f,.45f,0),new(.24f,.26f,3));
                m.Part(root,Wood,new(x*.8f,1.2f,.35f),new(.2f,1.7f,.24f),'b',-14);
                for(int z=-1;z<=1;z+=2) m.Part(root,Ink,new(x*1.05f,.4f,z*1.1f),new(.8f,.15f,.8f),'r',0,90);
            }
            m.Part(root,Hide,new(0,1.95f,.2f),new(1.8f,.2f,.24f));
            arm=Node(root,"Arm",new(0,.7f,0));
            m.Part(arm,Wood,new(0,1.25f,0),new(.18f,2.6f,.18f));
            m.Part(arm,Hide,new(0,2.55f,0),new(.62f,.2f,.62f),'g');
        }

        public void Tick(float dt)
        {
            Reload=Mathf.Max(0,Reload-dt);
            arm.localRotation=Quaternion.Euler(Mathf.Lerp(8,-76,Mathf.Clamp01((8.5f-Reload)/3)),0,0);
        }
        public void Loose()=>Reload=9;
    }

    public sealed partial class Skirmish
    {
        public Ram Ram {get;private set;}
        public Mangonel Engine {get;private set;}
        readonly float[] ladderFree=new float[3];
        int salvo;
        bool needCover;

        // Siege: the captain's company storms the wall. Hold: the enemy does.
        public Company Stormers=>Plan.goal==Goal.Hold?Company.Raider:Company.Guard;

        void PrepareSiege()
        {
            if(!Plan.Walled) return;
            if((Plan.engines&Engines.Ram)!=0) Ram=new Ram(models,Field);
            if((Plan.engines&Engines.Mangonel)!=0) Engine=new Mangonel(models,Field);
            PrepareEngines();
            if(Plan.door && Plan.goal==Goal.Siege){Field.Batter(Field.GateHP);Announce("The small gate is open");}
        }

        void UpdateSiege(float dt)
        {
            if(!Plan.Walled || InLastStand) return;
            BringRelief(dt);
            UpdateLadders(dt);
            UpdateStones(dt);
            Unbar(dt);
            Relieve(dt);
            for(int i=0;i<ladderFree.Length;i++) ladderFree[i]-=dt;
            UpdateEngines(dt);
            if(Field.Closed)
            {
                // A lone soldier can spend minutes chopping through the gate. Once
                // the assault thins out, idle archers and mages join in as well.
                int outside=0;
                foreach(var u in units)
                {
                    if(!u.Present || u.Team!=Stormers || u==Player || u.Summoned || u.Climbing || u.Perched ||
                       u.Brain.Fleeing || Field.Inside(u.Position) || CoversAssault(u))continue;
                    if(++outside==2)break;
                }
                needCover=outside>=2;
            }
            int crew=0;
            if(Ram!=null) foreach(var u in units)
                if(u.Present && u.Team==Stormers && !u.Mounted && !u.Climbing && (u.Position-Ram.Position).sqrMagnitude<11) crew++;
            if(Ram!=null && Ram.Tick(crew,dt)) HitGate(55);
            if(Engine==null) return;
            Engine.Tick(dt);
            if(Engine.Reload>0) return;
            // Aim at the archers on the wall while any remain, then open a way in. A ram takes care of the gate.
            Fighter mark=null;
            int skip=salvo%3;
            foreach(var u in units)
                if(u.Present && u.Perched && u.Team!=Stormers && (mark==null || skip-->0)) mark=u;
            if(!mark && !Field.Closed) return;
            bool wall=Ram!=null || Field.WallHP/StoneForce<Field.GateHP/60;
            LooseEngine(mark?mark.Chest:wall?Field.Weak+Vector3.up*1.8f:Field.Door+Vector3.up*1.6f);
        }

        // What a mangonel's stone does to the old wall and to other engines.
        public const int StoneForce=90;
        void LooseEngine(Vector3 target)
        {
            // Shots need an owner on the storming side to deal damage.
            Fighter crew=Stormers==Company.Guard && Player.Alive?Player:null;
            if(!crew) foreach(var u in units) if(u.Present && u.Team==Stormers){crew=u;break;}
            if(!crew) return;
            salvo++;
            Engine.Loose();
            projectiles.Lob(crew,Engine.Cup,target);
            cues.Play("Engine",Engine.Position);
        }

        public void HitGate(int power)
        {
            if(InLastStand || Field.GateHP<=0) return;
            Field.Batter(power);
            projectiles.Burst(Field.Door+Vector3.up*1.4f,1);
            cues.Play("Gate",Field.Door,.8f);
            if(Field.GateHP==0) Announce("The gate is down");
        }

        // A ram without a crew stops. Two soldiers from the rear take over then, but no more: every
        // extra soldier under the gate is one less on the ladders and at the breach.
        float relief;
        void Relieve(float dt)
        {
            relief-=dt;
            if(relief>0 || Ram==null || !Field.Closed) return;
            relief=1;
            int crew=0;
            var rear=new List<Fighter>();
            foreach(var u in units)
            {
                if(!u.Present || u.Team!=Stormers || u.Job!=Role.Infantry || u.Climbing || Field.Inside(u.Position)) continue;
                if(u.Slot<5) crew++; else rear.Add(u);
            }
            rear.Sort((x,y)=>y.Slot-x.Slot);
            for(int i=0;crew<2 && i<rear.Count;i++,crew++) rear[i].Slot=crew;
        }

        // Two attackers inside who hold the gate for four seconds can open it.
        float unbar;
        public bool Unbarring=>unbar>0;
        void Unbar(float dt)
        {
            if(!Field.Closed){unbar=0;return;}
            int storm=0,guard=0;
            foreach(var u in units)
            {
                if(!u.Present || u.Climbing || u.Perched || !Field.Inside(u.Position) || (u.Position-Field.Door).sqrMagnitude>30) continue;
                if(u.Team==Stormers) storm++; else guard++;
            }
            unbar=storm>=2 && storm>guard?unbar+dt:0;
            if(unbar<4) return;
            Field.Batter(Field.GateHP);
            cues.Play("Gate",Field.Door);
            Announce("The gate was opened from inside");
        }

        int FreeLadder(Vector3 from)
        {
            if(!Field.Closed) return -1;
            for(int i=0;i<Field.Ladders.Count;i++)
                if(!LadderDown(i) && ladderFree[i]<=0 && Vector3.ProjectOnPlane(Field.Ladders[i].foot-from,Vector3.up).sqrMagnitude<2.6f) return i;
            return -1;
        }

        void Scale(Fighter u,int ladder)
        {
            ladderFree[ladder]=ladder==2?.7f:1.5f;
            u.StartClimb(Field.Ladders[ladder].foot,Field.Ladders[ladder].landing);
            if(ladder<2 && u.Team==Company.Guard && u!=Player && Orders(u.Under).Post is AssaultPost.Left or AssaultPost.Right)
                u.BoardWall=true;
        }

        static bool CoversAssault(Fighter u)=>u.CanShoot && u.Job is Role.Archer or Role.Mage;

        // Splits the storming party between the ram, the ladders and the gate.
        // Returns true when the soldier has started to climb.
        bool SiegeDuty(Fighter u,out Vector3 destination,out string intent)
        {
            if(u.Team==Company.Guard && AssignedPost(u,out destination,out intent,out bool busy))return busy;
            int post=lookouts.IndexOf(u);
            if(post>=0 && u.Shots>0 && Tower.Docked)
            {
                destination=Field.Ladders[2].foot;intent="Lookout";
                if(FreeLadder(u.Position)!=2) return false;
                ladderFree[2]=.7f;
                u.StartClimb(Field.Ladders[2].foot,Tower.Deck(post));
                return true;
            }
            if(CoversAssault(u) && (needCover || u.Target && !Field.Blocked(u.Chest,u.Target.Chest)))
            {
                destination=Field.Point((u.Slot%8-3.5f)*2.3f,-7-u.Slot/8*2);intent="Cover";
                return false;
            }
            if(Tower!=null && !Tower.Docked && pushers.Contains(u)){destination=Tower.Station(pushers.IndexOf(u));intent="Tower";return false;}
            // The tower's party goes together with the ladders, so nobody arrives alone.
            if(Tower!=null && Tower.Docked && u.Job==Role.Infantry && u.Slot%4==3 && (Ram==null || u.Slot>=5 && Field.GateHP<Field.GateFull*.4f))
            {
                destination=Field.Ladders[2].foot;intent="Escalade";
                if(FreeLadder(u.Position)!=2) return false;
                Scale(u,2);
                return true;
            }
            // Climb once the gate is failing, so both assaults arrive together.
            if(u.Job==Role.Infantry && (Ram==null?u.Slot%4!=3:u.Slot%4==2 && Field.GateHP<Field.GateFull*.4f))
            {
                int side=Ram==null?u.Slot%2:u.Slot/4%2;
                destination=Field.Ladders[side].foot;intent="Escalade";
                if(FreeLadder(u.Position)!=side) return false;
                Scale(u,side);
                return true;
            }
            if(Ram!=null && u.Job==Role.Infantry && u.Slot<5){destination=Ram.Station(u.Slot);intent="Ram";return false;}
            destination=Field.Door+new Vector3((u.Slot%5-2)*.86f,0,-1.6f);intent="Breach";
            return false;
        }

        string SiegeReach()
        {
            if(Raiding)return RaidReach();
            if(Plan.Walled && !InLastStand && Player.Climbing && (Player.OnLadder(Field.Ladders[0].foot) || Player.OnLadder(Field.Ladders[1].foot)))
                return Player.BoardWall?"Cross to courtyard":"Land on battlements";
            if(!Plan.Walled || InLastStand || Player.Mounted || Player.Climbing) return null;
            if(PushSide()>=0)return "Push ladder";
            if(FallenLadder()>=0)return "Raise ladder";
            if(AtBallista && Plan.goal==Goal.Hold) return Scorpion.Reload>0?$"Ballista   {Scorpion.Reload:0} s":"Loose the ballista";
            if(Player.Perched)return "Leave the wall";
            if(Field.Inside(Player.Position) && Stairs()>=0)return "Man the wall";
            if(Plan.goal==Goal.Hold)return null;
            if(FreeLadder(Player.Position)>=0) return "Climb";
            if(Engine!=null && (Engine.Position-Player.Position).sqrMagnitude<9)
                return Engine.Reload>0?$"Mangonel   {Engine.Reload:0} s":"Loose the mangonel";
            return null;
        }

        bool SiegeUse()
        {
            if(Raiding)return RaidUse();
            if(Plan.Walled && !InLastStand && Player.Climbing && (Player.OnLadder(Field.Ladders[0].foot) || Player.OnLadder(Field.Ladders[1].foot)))
            {
                Player.BoardWall=!Player.BoardWall;
                Announce(Player.BoardWall?"Land on battlements":"Cross to courtyard");return true;
            }
            if(!Plan.Walled || InLastStand || Player.Mounted || Player.Climbing) return false;
            int side=PushSide();
            if(side>=0){PushLadder(side,Player);return true;}
            side=FallenLadder();
            if(side>=0){lifting=side;Announce("Stay by the ladder");return true;}
            if(AtBallista && Plan.goal==Goal.Hold){if(Scorpion.Reload<=0) LooseBallista(projectiles.AimPoint(Player,chase.Aim));return true;}
            if(Player.Perched){LeaveParapet(Player);Physics.SyncTransforms();return true;}
            int stair=Stairs();
            if(stair>=0 && Field.Inside(Player.Position))
            {
                Player.Station(Field.Point(stair==0?-10.2f:10.2f,2.65f),Battlefield.WallTop);
                return true;
            }
            if(Plan.goal==Goal.Hold)return false;
            int ladder=FreeLadder(Player.Position);
            if(ladder>=0){Scale(Player,ladder);return true;}
            if(Engine==null || (Engine.Position-Player.Position).sqrMagnitude>=9) return false;
            if(Engine.Reload<=0) LooseEngine(projectiles.AimPoint(Player,chase.Aim));
            return true;
        }

        int Stairs()
        {
            for(int i=0;i<2;i++)
                if(Vector3.ProjectOnPlane(Field.Ladders[i].landing-Player.Position,Vector3.up).sqrMagnitude<6) return i;
            return -1;
        }

        public string Handy {get;private set;}
    }
}
