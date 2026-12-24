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

        void RaiseLadders()
        {
            for(int side=-1;side<=1;side+=2)
            {
                float x=12*side;
                Ladders.Add((Point(x,1),Point(x,5.4f)));
                var frame=Node(null,"Ladder",Point(x,1.25f));
                frame.localRotation=Quaternion.Euler(10,0,0);
                foreach(float dx in new[]{-.36f,.36f}) m.Part(frame,Hide,new(dx,2.4f,0),new(.1f,4.8f,.1f));
                for(int i=1;i<11;i++) m.Part(frame,Wood,new(0,i*.43f,0),new(.72f,.08f,.08f));
            }
        }
    }

    // Allies push the ram to the gate. It only swings while someone is beside it.
    public sealed class Ram
    {
        readonly Transform root, log;
        readonly Battlefield field;
        float swing=2.4f;
        public Vector3 Position=>root.position;
        public bool Arrived {get;private set;}

        public Ram(Models m,Battlefield field)
        {
            this.field=field;
            root=Node(null,"Ram",field.Point(-3,-15));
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
            if(crew==0 || field.GateHP<=0) return false;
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
    public sealed class Mangonel
    {
        readonly Transform root, arm;
        public float Reload {get;private set;}=5;
        public Vector3 Position=>root.position;
        public Vector3 Cup=>root.position+Vector3.up*3.1f;

        public Mangonel(Models m,Battlefield field)
        {
            root=Node(null,"Mangonel",field.Point(8,-17));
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
        readonly float[] ladderFree=new float[2];
        int salvo;

        void PrepareSiege()
        {
            if(Plan.goal!=Goal.Siege) return;
            Ram=new Ram(models,Field);
            Engine=new Mangonel(models,Field);
        }

        void UpdateSiege(float dt)
        {
            if(Ram==null) return;
            ladderFree[0]-=dt;ladderFree[1]-=dt;
            int crew=0;
            foreach(var u in units)
                if(u.Present && u.Team==Company.Guard && !u.Mounted && !u.Climbing && (u.Position-Ram.Position).sqrMagnitude<11) crew++;
            if(Ram.Tick(crew,dt)) HitGate(55);
            Engine.Tick(dt);
            if(Engine.Reload>0) return;
            // Aim at the archers on the wall while any remain, then at the gate.
            Fighter mark=null;
            int skip=salvo%3;
            foreach(var u in units)
                if(u.Present && u.Perched && (mark==null || skip-->0)) mark=u;
            if(mark || Field.GateHP>0) LooseEngine(mark?mark.Chest:Field.Door+Vector3.up*1.6f);
        }

        void LooseEngine(Vector3 target)
        {
            salvo++;
            Engine.Loose();
            projectiles.Lob(Player,Engine.Cup,target);
            cues.Play("Engine",Vector3.Distance(Engine.Position,Player.Position));
        }

        public void HitGate(int power)
        {
            if(Field.GateHP<=0) return;
            Field.Batter(power);
            projectiles.Burst(Field.Door+Vector3.up*1.4f,1);
            cues.Play("Gate",Vector3.Distance(Field.Door,Player.Position)*.5f);
            if(Field.GateHP==0) Announce("The gate is down");
        }

        int FreeLadder(Vector3 from)
        {
            if(Field.GateHP<=0) return -1;
            for(int i=0;i<Field.Ladders.Count;i++)
                if(ladderFree[i]<=0 && Vector3.ProjectOnPlane(Field.Ladders[i].foot-from,Vector3.up).sqrMagnitude<2.6f) return i;
            return -1;
        }

        void Scale(Fighter u,int ladder)
        {
            ladderFree[ladder]=1.5f;
            u.StartClimb(Field.Ladders[ladder].foot,Field.Ladders[ladder].landing);
        }

        // Splits the storming party between the ram, the ladders and the gate.
        // Returns true when the soldier has started to climb.
        bool SiegeDuty(Fighter u,out Vector3 destination,out string intent)
        {
            if(u.Job is Role.Archer or Role.Mage)
            {
                destination=Field.Point((u.Slot%8-3.5f)*2.3f,-7-u.Slot/8*2);intent="Cover";
                return false;
            }
            // Climb once the gate is failing, so both assaults arrive together.
            if(u.Job==Role.Infantry && u.Slot%4==2 && Field.GateHP<Battlefield.GateMax*.4f)
            {
                int side=u.Slot/4%2;
                destination=Field.Ladders[side].foot;intent="Escalade";
                if(FreeLadder(u.Position)!=side) return false;
                Scale(u,side);
                return true;
            }
            if(u.Job==Role.Infantry && u.Slot<5){destination=Ram.Station(u.Slot);intent="Ram";return false;}
            destination=Field.Door+new Vector3((u.Slot%5-2)*.86f,0,-1.6f);intent="Breach";
            return false;
        }

        // The E key prefers whatever is within reach over the horse.
        string Reachable()
        {
            if(Player.Mounted || Player.Climbing) return null;
            if(FreeLadder(Player.Position)>=0) return "Climb";
            if(Engine!=null && (Engine.Position-Player.Position).sqrMagnitude<9)
                return Engine.Reload>0?$"Mangonel   {Engine.Reload:0} s":"Loose the mangonel";
            return null;
        }

        bool UseNearby()
        {
            if(Player.Mounted || Player.Climbing) return false;
            int ladder=FreeLadder(Player.Position);
            if(ladder>=0){Scale(Player,ladder);return true;}
            if(Engine==null || (Engine.Position-Player.Position).sqrMagnitude>=9) return false;
            if(Engine.Reload<=0) LooseEngine(projectiles.AimPoint(Player,chase.Aim));
            return true;
        }

        public string Handy {get;private set;}
    }
}
