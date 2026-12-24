using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Counter { None, Market, Recruits }

    public sealed class Villager
    {
        public Fighter Body;
        public int Person=-1;
        public Counter Desk;
        public string Name;
        public readonly NavMeshPath Route=new();
        public Vector3 Home, Goal, Corner;
        public float Wait, Repath;
        public bool Notable=>Person>=0 || Desk!=Counter.None;
    }

    public sealed partial class Skirmish
    {
        readonly List<Villager> folk=new();
        public IReadOnlyList<Villager> Folk=>folk;
        public Villager Near {get;private set;}
        public bool InTown {get;private set;}

        // Walk around the current settlement. No campaign time passes.
        public void Visit()
        {
            if(State!=Phase.Ready || World==null) return;
            SaveWorld();
            InTown=true;
            Player.Equip(World.gear,Arsenal,House.Tide);
            Player.Sheathed=true;
            Horse.Root.gameObject.SetActive(false);
            var site=World.Site;
            Field.SetClimate(World.Country,World.Clock);
            Field.Settle(site,World.here);
            Place(World.here,"",Field.Point(1.9f,2.5f),BattlePlan.Color(site.owner));
            int seat=0;
            foreach(int who in World.PeopleHere())
                if(who>=Notables.Companion) Place(who,"",Field.Point(-6.5f+seat++*2.4f,-2),"6E5A86");
            Place(-1,"Trader",Field.Point(7,-3.6f),"A8713A",Counter.Market);
            Place(-1,"Recruiter",Field.Point(-8,-7.6f),"58707A",Counter.Recruits);
            string[] cloth={"8A6B4E","6F7F58","9A5B4A","5E7386","B09A6A","7B5C74"};
            int crowd=site.type==SiteType.Town?13:8;
            for(int i=0;i<crowd;i++)
            {
                float a=i*2.4f;
                Place(-1,"",Field.Point(Mathf.Sin(a)*(5+i%4*2),-3+Mathf.Cos(a)*(4+i%3*2)),cloth[i%cloth.Length]);
            }
            Physics.SyncTransforms();
            SetPhase(Phase.Visiting);
            chase.Frame(Player,false,false,0);
        }

        void Place(int person,string name,Vector3 at,string dress,Counter desk=Counter.None)
        {
            at=Field.OpenGround(at);
            var go=new GameObject(person>=0?Notables.Name(person):desk!=Counter.None?name:"Villager");
            go.transform.SetPositionAndRotation(at+Vector3.up*.04f,Quaternion.Euler(0,person>=0 || desk!=Counter.None?180:folk.Count*67,0));
            var body=go.AddComponent<Fighter>();
            body.Dress=dress;
            body.Setup(Company.Guard,Role.Villager,models,new Loadout{helm=folk.Count%3!=0},Arsenal,House.Tide);
            folk.Add(new Villager{Body=body,Person=person,Desk=desk,Name=person>=0?Notables.Name(person):name,
                Home=at,Goal=at,Corner=at,Wait=folk.Count*.7f});
        }

        void SimulateVisit(float dt)
        {
            var c=Controls;
            NoticeLeft-=dt;
            chase.Turn(c.Pointer*.105f+c.Stick*(155*dt));
            var move=Vector2.ClampMagnitude(c.Move,1);
            var v=chase.Heading*new Vector3(move.x,0,move.y)*(c.Sprint?6.5f:3.4f);
            Player.Move(v,v,dt,Field);
            Player.Advance(dt);
            Player.Pose(dt);
            chase.Frame(Player,false,false,dt);
            Near=null;
            float best=7;
            foreach(var p in folk)
            {
                var toPlayer=Vector3.ProjectOnPlane(Player.Position-p.Body.Position,Vector3.up);
                if(p.Notable)
                {
                    if(toPlayer.sqrMagnitude<best){best=toPlayer.sqrMagnitude;Near=p;}
                    p.Body.Move(Vector3.zero,toPlayer.sqrMagnitude<30?toPlayer:Vector3.back,dt,Field);
                }
                else Wander(p,dt);
                p.Body.Pose(dt);
            }
            if(!c.Mount || Near==null) return;
            hud.Meet(Near);
            c.ClearPresses();
        }

        void Wander(Villager p,float dt)
        {
            var body=p.Body;
            p.Wait-=dt;p.Repath-=dt;
            if(Vector3.ProjectOnPlane(p.Goal-body.Position,Vector3.up).sqrMagnitude<.5f)
            {
                if(p.Wait<=0)
                {
                    // Vary each walk without random state, so tests repeat exactly.
                    float a=(Elapsed*13+p.Home.x*7+p.Home.z*3)%6.283f;
                    p.Goal=Field.OpenGround(p.Home+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(3+Mathf.Abs(p.Home.x)%4));
                    p.Repath=0;p.Wait=6;
                }
                body.Move(Vector3.zero,Vector3.zero,dt,Field);
                return;
            }
            if(p.Repath<=0){p.Corner=Field.NextCorner(body.Position,p.Goal,p.Route);p.Repath=.4f;}
            if(p.Wait<-6) {p.Goal=body.Position;return;}
            var way=Vector3.ProjectOnPlane(p.Corner-body.Position,Vector3.up);
            body.Move(Vector3.ClampMagnitude(way*3,1.35f),way,dt,Field);
        }

        // Menus over a visit need the pointer. Closing them returns it to the camera.
        public void FreePointer(bool free)
        {
            Cursor.lockState=free || Controls.Touch?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=free;
        }
    }

    public sealed partial class Battlefield
    {
        // Solid volume without a mesh: collider, sight line and route hole together.
        void Solid(Vector3 center,Vector3 size)
        {
            var go=new GameObject("Solid");
            go.transform.position=center;
            go.AddComponent<BoxCollider>().size=size;
            walls.Add(new Bounds(center,size));
        }

        public Vector3 OpenGround(Vector3 p)
        {
            for(int i=0;i<60;i++)
            {
                var q=Clamp(p+Quaternion.Euler(0,137.5f*i,0)*Vector3.forward*(.7f*Mathf.Sqrt(i)));
                bool open=true;
                foreach(var wall in walls)
                {
                    var b=wall;b.Expand(new Vector3(1.3f,20,1.3f));
                    if(b.Contains(q)){open=false;break;}
                }
                if(open) return q;
            }
            return Ground(p);
        }

        void Cottage(float x,float z,float w,float d,float h,string wall,string roof,bool alongX=false)
        {
            var p=Point(x,z);
            Solid(p+Vector3.up*h*.5f,new(w,h+2,d));
            m.Part(town,"77746B",p+Vector3.up*.2f,new(w+.2f,.9f,d+.2f));
            m.Part(town,wall,p+Vector3.up*h*.5f,new(w,h,d));
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                m.Part(town,Hide,p+new Vector3(i*w*.5f,h*.5f,j*d*.5f),new(.24f,h,.24f));
            m.Part(town,Hide,p+Vector3.up*(h-.1f),new(w+.14f,.22f,d+.14f));
            float span=alongX?d:w, length=(alongX?w:d)+.9f, slope=span*.5f+.55f;
            for(int i=-1;i<=1;i+=2)
            {
                var slab=m.Part(town,roof,p+Vector3.up*(h+span*.21f)+(alongX?Vector3.forward:Vector3.right)*(i*span*.26f),new(slope*1.19f,.2f,length));
                slab.localRotation=Quaternion.Euler(0,alongX?-90:0,0)*Quaternion.Euler(0,0,-38*i);
            }
            // Gable ends, stepped to sit under the roof.
            for(int i=0;i<4;i++)
            {
                float width=span*(.86f-i*.23f);
                m.Part(town,wall,p+Vector3.up*(h+span*(.045f+i*.09f)),alongX?new(w-.12f,span*.095f,width):new(width,span*.095f,d-.12f));
            }
            m.Part(town,"8B8378",p+new Vector3(w*.24f,h+span*.42f,-d*.2f),new(.55f,1.5f,.55f));
            float face=z>-4?-1:1;
            m.Part(town,Ink,p+new Vector3(0,1.05f,face*d*.5f),new(1.05f,2.1f,.12f));
            m.Part(town,Wood,p+new Vector3(0,1,face*(d*.5f+.03f)),new(.85f,1.9f,.12f));
            for(int i=-1;i<=1;i+=2)
            {
                if(w<4.5f) break;
                var at=p+new Vector3(i*w*.31f,1.75f,face*d*.5f);
                m.Part(town,Hide,at,new(.95f,.95f,.14f));
                m.Part(town,"+FFD88A",at+Vector3.forward*face*.04f,new(.7f,.7f,.1f));
            }
        }

        Transform town;

        public void Settle(Settlement site,int seed)
        {
            town=Node(null,"Settlement",Vector3.zero);
            string banner=BattlePlan.Color(site.owner);
            string[] plaster=site.type==SiteType.Village?new[]{"B79B6C","A98A5E","C0A777"}:new[]{"D8C7A2","CBB28C","BFA98F"};
            string[] tiles=site.type==SiteType.Village?new[]{"B8923F","A9823A"}:site.type==SiteType.Town?new[]{"9C4F38","84452F"}:new[]{"4E6470","5A6F79"};
            float jitter=(seed*37%5-2)*.3f;
            void Home(float x,float z,float w,float d,float h,bool along=false)
            {
                int k=walls.Count;
                Cottage(x,z,w,d,h,plaster[k%3],tiles[k%2],along);
            }
            Home(-13+jitter,5,6,5,3.4f);Home(13-jitter,5,6,5,3.4f);
            Home(-15,-4,5,6,3,true);Home(15,-5+jitter,5,6,3,true);
            Home(-12,-15,6,5,3.1f);Home(12+jitter,-15,6,5,3.1f);
            if(site.type==SiteType.Town)
            {
                Home(-5,10,6,5,4.6f);Home(6,11,6,5,4.2f);Home(-19,11,5,5,3.8f);Home(19,11,5,5,3.8f);
                Cottage(0,19,8,7,6,"A9A79C","4E6470");
                var tower=Point(-6.3f,19);
                Solid(tower+Vector3.up*5,new(3,12,3));
                m.Part(town,"A9A79C",tower+Vector3.up*5,new(3,10,3));
                m.Part(town,"4E6470",tower+Vector3.up*11.6f,new(4,3.6f,4),'c');
                m.Part(town,Gold,tower+Vector3.up*9,new(.9f,.9f,3.2f),'r');
            }
            else if(site.type==SiteType.Village)
            {
                Home(0,13,7,5,3.4f);
                for(int f=-1;f<=1;f+=2)
                    for(int row=0;row<7;row++)
                    {
                        m.Part(town,"7B5B3C",Point(f*20,13+row*1.1f)+Vector3.up*.05f,new(8,.14f,.6f));
                        for(int i=0;i<9;i++) m.Part(town,(row+i)%2==0?"D6BF72":"8FA64B",Point(f*20-3.6f+i*.9f,13+row*1.1f)+Vector3.up*.4f,new(.3f,.8f,.3f),'c');
                    }
                for(int i=0;i<3;i++) m.Part(town,"D0AC52",Point(-8+i*8.5f,8.5f)+Vector3.up*.6f,new(1.9f,1.7f,1.9f),'g');
            }
            else
            {
                Cottage(0,17,14,8,6,"8C948F","4E6470",true);
                foreach(int side in new[]{-1,1})
                {
                    var t=Point(side*11,17);
                    Solid(t+Vector3.up*4,new(4,10,4));
                    m.Part(town,"7F8A88",t+Vector3.up*4.2f,new(4.4f,8.6f,4.4f),'r');
                    m.Part(town,"6B7776",t+Vector3.up*8.6f,new(5,.8f,5),'r');
                    m.Part(town,banner,t+new Vector3(0,5.6f,-2.2f),new(1.5f,3,.12f));
                }
                for(int i=0;i<3;i++)
                {
                    var post=Point(-5+i*2.2f,-15.5f);
                    m.Part(town,Hide,post+Vector3.up*.9f,new(.16f,1.8f,.16f));
                    m.Part(town,"D0AC52",post+Vector3.up*1.25f,new(.6f,.9f,.5f),'r');
                    m.Part(town,Hide,post+Vector3.up*1.35f,new(1.3f,.12f,.12f));
                }
            }
            // Well, market stalls, muster tent and lamps are shared by every settlement.
            var well=Point(-1.6f,-1.2f);
            Solid(well+Vector3.up*.5f,new(1.7f,3,1.7f));
            m.Part(town,"8C948F",well+Vector3.up*.45f,new(1.8f,.9f,1.8f),'r');
            m.Part(town,Ink,well+Vector3.up*.91f,new(1.3f,.06f,1.3f),'r');
            foreach(int side in new[]{-1,1}) m.Part(town,Hide,well+new Vector3(side*.8f,1.3f,0),new(.14f,2.2f,.14f));
            m.Part(town,tiles[0],well+Vector3.up*2.65f,new(2.3f,.9f,2.3f),'c');
            for(int i=0;i<3;i++)
            {
                var stall=Point(7+i*.4f,-1.6f-i*4.4f);
                Solid(stall+Vector3.up*.5f,new(3,3,1.5f));
                m.Part(town,Wood,stall+Vector3.up*.5f,new(3,1,1.4f));
                foreach(int side in new[]{-1,1}) m.Part(town,Hide,stall+new Vector3(side*1.4f,1.3f,.5f),new(.11f,2.6f,.11f));
                for(int k=0;k<4;k++) m.Part(town,k%2==0?Bone:i==1?"B8923F":banner,stall+new Vector3(-1.2f+k*.8f,2.5f,-.05f),new(.8f,.09f,2.1f),'b',14);
                for(int k=0;k<5;k++) m.Part(town,new[]{"C24436","D6BF72","738940","A56A3A","859DA5"}[(k+i)%5],stall+new Vector3(-1.1f+k*.55f,1.14f,-.1f),new(.36f,.34f,.42f),'g');
            }
            var tent=Point(-8,-9.6f);
            Solid(tent+Vector3.up,new(3,4,2.4f));
            m.Part(town,banner,tent+Vector3.up*1.5f,new(4,3,4),'c');
            m.Part(town,Gold,tent+Vector3.up*3.1f,new(.2f,.5f,.2f),'c');
            foreach(var (x,z) in new[]{(-4f,-10f),(4f,-10f),(-4f,5f),(4f,5f)})
            {
                var lamp=Point(x,z);
                m.Part(town,Hide,lamp+Vector3.up*1.4f,new(.13f,2.8f,.13f));
                m.Part(town,"+FFD88A",lamp+Vector3.up*2.85f,new(.36f,.46f,.36f),'g');
                m.Part(town,banner,lamp+new Vector3(.34f,2.05f,0),new(.5f,1,.05f));
            }
            m.Batch(town);
            Bake();
        }

        // Distance the camera can move back before something solid blocks the view.
        public float Clearance(Vector3 from,Vector3 direction,float distance)
        {
            var ray=new Ray(from,direction);
            foreach(var wall in walls)
            {
                var b=wall;b.Expand(.5f);
                if(!b.Contains(from) && b.IntersectRay(ray,out float d) && d<distance) distance=Mathf.Max(.5f,d);
            }
            return distance;
        }
    }
}
