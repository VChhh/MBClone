using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // A tower on wheels. Once it stands at the wall, archers shoot from the top and soldiers climb it in quick order.
    public sealed class Belfry : Siegework
    {
        public const float Lane=-20.5f;
        readonly Transform ramp;
        readonly Battlefield field;
        public bool Docked {get;private set;}

        public Belfry(Models m,Battlefield field):base(m,"The siege tower",field.Point(Lane,-14),600,1.3f)
        {
            this.field=field;
            for(int x=-1;x<=1;x+=2)
            {
                m.Part(root,Hide,new(x*1.05f,2.9f,0),new(.12f,4.4f,2.1f));
                for(int z=-1;z<=1;z+=2)
                {
                    m.Part(root,Wood,new(x*1.02f,2.7f,z),new(.2f,5.2f,.2f));
                    m.Part(root,Ink,new(x*1.22f,.42f,z*.8f),new(.84f,.16f,.84f),'r',0,90);
                }
            }
            for(int i=0;i<3;i++) m.Part(root,Wood,new(0,.7f+i*1.7f,0),new(2.1f,.12f,2.1f));
            m.Part(root,Hide,new(0,3.4f,.98f),new(2,1.5f,.1f));
            ramp=Node(root,"Ramp",new(0,4.2f,1.05f));
            m.Part(ramp,Wood,new(0,.65f,0),new(1.7f,1.3f,.1f));
        }

        // Where an archer stands on top.
        public Vector3 Deck(int i)=>root.position+new Vector3((i-1)*.62f,5.3f,.2f);
        public Vector3 Station(int i)=>root.position+new Vector3(i==0?0:i==1?1.6f:-1.6f,0,i==0?-1.8f:-.6f);

        // Returns true on the step that it reaches the wall.
        public bool Tick(int crew,float dt)
        {
            if(Docked){ramp.localRotation=Quaternion.RotateTowards(ramp.localRotation,Quaternion.Euler(82,0,0),dt*110);return false;}
            if(crew==0) return false;
            var goal=field.Point(Lane,.75f);
            root.position=field.Ground(Vector3.MoveTowards(root.position,goal,dt*(.35f+.12f*Mathf.Min(crew,3))));
            if(Mathf.Abs(goal.z-root.position.z)>.05f) return false;
            Docked=true;
            field.Ladders.Add((field.Point(Lane,-.9f),field.Point(Lane,5.4f)));
            return true;
        }
    }

    // Stands on the gatehouse and shoots at whoever pushes the engines.
    public sealed class Ballista : Siegework
    {
        public float Reload {get;private set;}=6;

        public Ballista(Models m,Battlefield field):base(m,"The ballista",field.Point(4,3)+Vector3.up*6.1f,160,.9f)
        {
            m.Part(root,Wood,new(0,.35f,0),new(.3f,.7f,.3f));
            m.Part(root,Wood,new(0,.75f,-.1f),new(.22f,.18f,1.9f));
            foreach(int side in new[]{-1,1}) m.Part(root,Hide,new(side*.55f,.78f,-.75f),new(1.1f,.12f,.14f),'b',0,0);
            m.Part(root,Steel,new(0,.86f,-1),new(.07f,.07f,1.3f));
        }
        public Vector3 Muzzle=>root.position+new Vector3(0,.9f,-1.9f);
        public void Tick(float dt)=>Reload=Mathf.Max(0,Reload-dt);
        public void Loose(Vector3 target)
        {
            Reload=14;
            var way=root.position-target;way.y=0;
            if(way.sqrMagnitude>.1f) root.rotation=Quaternion.LookRotation(way);
        }
    }

    public sealed partial class Skirmish
    {
        public Belfry Tower {get;private set;}
        public Ballista Scorpion {get;private set;}
        // Three foot soldiers push the tower, and three archers use its top.
        readonly List<Fighter> pushers=new(), lookouts=new();
        float shift;
        int bolts;

        void PrepareEngines()
        {
            // Only a large army brings a tower against your walls.
            if((Plan.engines&Engines.Tower)!=0 && (Plan.goal==Goal.Siege || Plan.enemies.Total>=30)) Tower=new Belfry(models,Field);
            if(Plan.ballista) Scorpion=new Ballista(models,Field);
        }

        void UpdateEngines(float dt)
        {
            if(Tower!=null)
            {
                shift-=dt;
                if(shift<=0 && !Tower.Docked)
                {
                    // Others step in for those who fall.
                    shift=1;pushers.Clear();
                    foreach(var u in units)
                        if(u.Present && u.Team==Stormers && u.Job==Role.Infantry && !u.Climbing && u.Lord<0 &&
                            (Ram==null || u.Slot>=5) && !Field.Inside(u.Position)) pushers.Add(u);
                    pushers.Sort((x,y)=>x.Slot-y.Slot);
                    if(pushers.Count>3) pushers.RemoveRange(3,pushers.Count-3);
                }
                int crew=0;
                foreach(var u in units)
                    if(u.Present && u.Team==Stormers && !u.Mounted && !u.Climbing && (u.Position-Tower.Position).sqrMagnitude<11) crew++;
                if(Tower.Tick(crew,dt))
                {
                    Announce("The siege tower is at the wall");cues.Play("Gate",Tower.Position,.6f);
                    foreach(var u in units)
                        if(lookouts.Count<3 && u.Present && u.Team==Stormers && u.Job==Role.Archer && u.Shots>0 && u.Champion<0) lookouts.Add(u);
                }
                for(int i=0;i<lookouts.Count;i++)
                {
                    var u=lookouts[i];
                    if(u.Present && !u.Climbing && !u.Perched && (u.Position-Tower.Deck(i)).sqrMagnitude<.5f) u.Perch(0);
                }
            }
            if(Scorpion==null) return;
            Scorpion.Tick(dt);
            if(Scorpion.Reload>0 || !Field.Closed) return;
            // Every third bolt goes for an engine.
            var frame=++bolts%3==0?(Siegework)Ram ?? Tower:null;
            if(frame!=null && (frame.Position-Field.Door).sqrMagnitude<900){LooseBallista(frame.Position+Vector3.up*1.2f);return;}
            Fighter mark=null;
            float best=float.MaxValue;
            foreach(var u in units)
            {
                if(!u.Present || u.Team!=Stormers || Field.Inside(u.Position)) continue;
                float d=(u.Position-Field.Door).sqrMagnitude;
                if(d<best){best=d;mark=u;}
            }
            if(mark && best<900) LooseBallista(mark.Chest);
        }

        // Somebody has to stand near the gatehouse to work it.
        void LooseBallista(Vector3 target)
        {
            Fighter crew=null;
            foreach(var u in units)
                if(u.Present && u.Team!=Stormers && u.Team!=Company.Target && (u.Position-Field.Door).sqrMagnitude<150){crew=u;break;}
            if(!crew) return;
            Scorpion.Loose(target);
            projectiles.Bolt(crew,Scorpion.Muzzle,target);
            cues.Play("Engine",Scorpion.Position,.7f);
        }

        bool AtBallista=>Scorpion!=null && Player.Perched && Player.Position.x>Field.Center.x && Player.Position.x<Field.Center.x+8;
    }
}
