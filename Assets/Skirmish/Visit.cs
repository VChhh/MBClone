using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Counter { None, Market, Recruits, Tavern }
    public enum Room { Street, Tavern, Hall }

    public sealed class Villager
    {
        public Fighter Body;
        public int Person=-1;
        public Counter Desk;
        public Room Place;
        public string Name;
        public readonly NavMeshPath Route=new();
        public Vector3 Home, Goal, Corner;
        public float Wait, Repath;
        public bool Notable=>Person>=0 || Desk!=Counter.None;
    }

    // A door, smithy or arena gate that can be used without talking to anyone.
    public sealed class Spot
    {
        public Vector3 At;
        public string Label;
        public Room Place;
        public System.Action Act;
    }

    public sealed partial class Skirmish
    {
        readonly List<Villager> folk=new();
        readonly List<Spot> spots=new();
        public IReadOnlyList<Villager> Folk=>folk;
        public IReadOnlyList<Spot> Spots=>spots;
        public Villager Near {get;private set;}
        public Spot NearSpot {get;private set;}
        public bool InTown {get;private set;}
        public Room Where {get;private set;}

        // Walk around the current settlement. No campaign time passes.
        public void Visit()
        {
            if(State!=Phase.Ready || World==null || World.Barred || World.afield) return;
            if(World.Wanted(World.Site.owner)){World.message="The guards will not let you in. Pay your fine first.";return;}
            SaveWorld();
            InTown=true;
            Player.Equip(World.gear,Arsenal,World.side);
            Player.Sheathed=true;
            Horse.Root.gameObject.SetActive(false);
            var site=World.Site;
            Field.SetClimate(World.Country,World.Clock,false,World.Time);
            Field.Settle(site,World.here,World.Shade(World.Site.owner));
            bool keep=site.type==SiteType.Keep;
            var inside=keep?Room.Hall:Room.Tavern;
            Place(Notables.Of(World.here),"",Field.Plot("notable"),World.Shade(site.owner));
            int seat=0;
            foreach(int who in World.PeopleHere())
            {
                if(who==Notables.Of(World.here)) continue;
                bool lord=Marches.IsLord(who);
                var room=lord && !keep || keep && !lord?Room.Street:inside;
                var at=room==Room.Street?Field.Plot("guests")+Vector3.right*(seat%5*2.2f)+Vector3.back*(seat/5*1.6f):Field.Center+new Vector3(-4.6f+seat%4*2.3f,0,1.6f-seat/4*1.4f);
                seat++;
                Place(who,"",at,lord?World.Shade(World.lords[who-Marches.LordBase].house):"6E5A86",place:room);
            }
            Place(-1,"Trader",Field.Plot("trader"),"A8713A",Counter.Market);
            Place(-1,"Recruiter",Field.Plot("recruiter"),"58707A",Counter.Recruits);
            string[] cloth={"8A6B4E","6F7F58","9A5B4A","5E7386","B09A6A","7B5C74"};
            int crowd=site.type==SiteType.Town?13:8;
            for(int i=0;i<crowd;i++)
            {
                float a=i*2.4f;
                Place(-1,"",Field.Point(Mathf.Sin(a)*(5+i%4*2),-3+Mathf.Cos(a)*(4+i%3*2)),cloth[i%cloth.Length]);
            }
            if(!keep) Place(-1,"Innkeeper",Field.Center+new Vector3(4.2f,0,3.1f),"8C4F3A",Counter.Tavern,Room.Tavern);
            for(int i=0;i<4;i++)
                Place(-1,"",Field.Center+new Vector3(i%2==0?-4.7f:1.7f,0,i<2?-1.9f:.9f),keep?World.Shade(site.owner):cloth[i],place:inside);
            AddSpot(keep?"Enter the great hall":site.type==SiteType.Town?"Enter the tavern":"Enter the alehouse",Field.Plot("door"),Room.Street,()=>Enter(inside));
            AddSpot("Go outside",Field.Center+new Vector3(0,0,-4.2f),inside,()=>Enter(Room.Street));
            if(site.type==SiteType.Town)
            {
                AddSpot("Smith",Field.Plot("smith"),Room.Street,()=>{hud.Smith();});
                AddSpot("Tournament",Field.Plot("arena"),Room.Street,()=>{hud.Arena();});
            }
            Physics.SyncTransforms();
            foreach(var p in folk) p.Body.gameObject.SetActive(p.Place==Room.Street);
            SetPhase(Phase.Visiting);
            chase.Frame(Player,false,false,0);
        }

        void AddSpot(string label,Vector3 at,Room place,System.Action act)=>
            spots.Add(new Spot{Label=label,At=place==Room.Street?Field.OpenGround(at):at,Place=place,Act=act});

        void Place(int person,string name,Vector3 at,string dress,Counter desk=Counter.None,Room place=Room.Street)
        {
            if(place==Room.Street) at=Field.OpenGround(at);
            string title=person>=0?World.NameOf(person):desk!=Counter.None?name:"Villager";
            bool lord=Marches.IsLord(person);
            var go=new GameObject(title);
            go.transform.SetPositionAndRotation(at+Vector3.up*.04f,Quaternion.Euler(0,person>=0 || desk!=Counter.None?180:folk.Count*67,0));
            var body=go.AddComponent<Fighter>();
            body.Dress=dress;
            body.Sheathed=true;
            if(lord) body.Tier=2;
            body.Setup(Company.Guard,lord?Role.Infantry:Role.Villager,models,
                new Loadout{helm=lord || folk.Count%3!=0,mail=lord?Mail.Plate:Mail.Leather},Arsenal,World.side);
            folk.Add(new Villager{Body=body,Person=person,Desk=desk,Name=title,Place=place,Home=at,Goal=at,Corner=at,Wait=folk.Count*.7f});
        }

        // Going indoors swaps the street for a furnished room on the same spot.
        public void Enter(Room room)
        {
            if(!InTown || room==Where) return;
            Where=room;
            Field.ShowRoom(room,World.Shade(World.Site.owner));
            foreach(var p in folk)
            {
                bool here=p.Place==room;
                p.Body.gameObject.SetActive(here);
                if(here && room!=Room.Street) p.Body.transform.position=Field.Ground(p.Home)+Vector3.up*.04f;
            }
            var at=Field.Ground(room==Room.Street?spots[0].At:Field.Center+new Vector3(0,0,-3.2f));
            Player.Teleport(at,room==Room.Street?180:0);
            chase.Face(room==Room.Street?180:0);
            Physics.SyncTransforms();
            chase.Frame(Player,false,false,0);
            Near=null;NearSpot=null;
        }

        void SimulateVisit(float dt)
        {
            var c=Controls;
            NoticeLeft-=dt;
            chase.Turn(Options.Turn(c.Pointer,c.Stick,dt));
            var move=Vector2.ClampMagnitude(c.Move,1);
            var v=chase.Heading*new Vector3(move.x,0,move.y)*(c.Sprint?6.5f:3.4f);
            Player.Move(v,v,dt,Field);
            Player.Advance(dt);
            Player.Pose(dt);
            chase.Frame(Player,false,false,dt);
            Near=null;NearSpot=null;
            float best=7;
            foreach(var p in folk)
            {
                if(p.Place!=Where || !p.Body.gameObject.activeSelf) continue;
                var toPlayer=Vector3.ProjectOnPlane(Player.Position-p.Body.Position,Vector3.up);
                if(p.Notable)
                {
                    if(toPlayer.sqrMagnitude<best){best=toPlayer.sqrMagnitude;Near=p;}
                    p.Body.Move(Vector3.zero,toPlayer.sqrMagnitude<30?toPlayer:Vector3.back,dt,Field);
                }
                else if(Where==Room.Street) Wander(p,dt);
                else p.Body.Move(Vector3.zero,Vector3.zero,dt,Field);
                p.Body.Pose(dt);
            }
            foreach(var s in spots)
            {
                float d=Vector3.ProjectOnPlane(Player.Position-s.At,Vector3.up).sqrMagnitude;
                if(s.Place!=Where || d>=Mathf.Min(best,5)) continue;
                best=d;NearSpot=s;Near=null;
            }
            if(!c.Mount || Near==null && NearSpot==null) return;
            if(NearSpot!=null) NearSpot.Act();
            else hud.Meet(Near);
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
            go.transform.SetParent(solids,false);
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

        // Named places in the current settlement, chosen by its layout.
        readonly Dictionary<string,Vector3> plots=new();
        public Vector3 Plot(string name)=>plots[name];
        Transform town, solids, room;
        List<Bounds> street;
        float flip=1;
        Vector3 At(float x,float z)=>Point(flip*x,z);

        void Cottage(float x,float z,float w,float d,float h,string wall,string roof,bool alongX=false,bool sign=false)
        {
            var p=At(x,z);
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
            if(sign)
            {
                plots["door"]=p+Vector3.forward*face*(d*.5f+1.1f);
                m.Part(town,Hide,p+new Vector3(1.1f,2.75f,face*(d*.5f+.45f)),new(.1f,.1f,.95f));
                m.Part(town,Gold,p+new Vector3(1.1f,2.3f,face*(d*.5f+.62f)),new(.09f,.62f,.62f));
                m.Part(town,"+FFD88A",p+new Vector3(-1.1f,2.35f,face*(d*.5f+.3f)),new(.26f,.34f,.26f),'g');
            }
            for(int floor=0;floor<(h>4.4f?2:1);floor++)
                for(int i=-1;i<=1;i+=2)
                {
                    if(w<4.5f) break;
                    var at=p+new Vector3(i*w*.31f,1.75f+floor*2.1f,face*d*.5f);
                    m.Part(town,Hide,at,new(.95f,.95f,.14f));
                    m.Part(town,"+FFD88A",at+Vector3.forward*face*.04f,new(.7f,.7f,.1f));
                }
        }

        void Curtain(float x,float z,float w,float d,float h)
        {
            var p=At(x,z);
            Solid(p+Vector3.up*h*.5f,new(w,h+2,d));
            m.Part(town,"7F8A88",p+Vector3.up*h*.5f,new(w,h,d));
            float length=Mathf.Max(w,d);
            for(float t=-length*.5f+.6f;t<length*.5f;t+=1.7f)
                m.Part(town,"6B7776",p+new Vector3(w>d?t:0,h+.4f,w>d?0:t),new(w>d?.9f:w,.85f,w>d?d:.9f));
        }

        public void Settle(Settlement site,int seed,string banner)
        {
            town=Node(null,"Settlement",Vector3.zero);
            solids=Node(null,"Settlement walls",Vector3.zero);
            flip=seed%2==0?1:-1;
            string[] plaster=site.type==SiteType.Village?new[]{"B79B6C","A98A5E","C0A777"}:new[]{"D8C7A2","CBB28C","BFA98F"};
            string[] tiles=site.type==SiteType.Village?new[]{"B8923F","A9823A"}:site.type==SiteType.Town?new[]{"9C4F38","84452F"}:new[]{"4E6470","5A6F79"};
            float jitter=(seed*37%5-2)*.3f;
            void Home(float x,float z,float w,float d,float h,bool along=false,bool sign=false)
            {
                int k=walls.Count;
                Cottage(x,z,w,d,h,plaster[k%3],tiles[k%2],along,sign);
            }
            if(site.type==SiteType.Town)
            {
                // A street of tall houses that opens onto a market square below the town hall.
                foreach(int side in new[]{-1,1})
                {
                    Home(side*9.5f,-17,6,5,4.8f);Home(side*9.5f,-9.6f,6,5,4.4f+jitter*.4f);Home(side*9.5f,-2.4f,6,4.6f,4.8f);
                    Home(side*18,-13+jitter,5,6,3.8f,true);Home(side*18.5f,-4.5f,5,5,3.6f);
                }
                Home(-17,7,7,6,4.8f,false,true);Home(17,7,6,6,4.6f);
                Home(-13,16,6,5,4.2f);Home(13,16.5f,6,5,4.6f);
                Cottage(0,21,9,6,6,"A9A79C","4E6470");
                var tower=At(-7,21);
                Solid(tower+Vector3.up*5,new(3,12,3));
                m.Part(town,"A9A79C",tower+Vector3.up*5,new(3,10,3));
                m.Part(town,"4E6470",tower+Vector3.up*11.6f,new(4,3.6f,4),'c');
                m.Part(town,Gold,tower+Vector3.up*9,new(.9f,.9f,3.2f),'r');
                Stall(6.5f,4.2f,0);Stall(8,9,1);Stall(-7,4,2);
                Dress(new(0,7.5f),new(-6.5f,11.5f),new(2.6f,13),new(4.5f,-7));
                plots["trader"]=At(6.5f,2.2f);
                // The smith works in the open, beside the second house on the right.
                plots["smith"]=At(4.2f,-13.2f);
                var forge=At(5.4f,-13.2f);
                Solid(forge+Vector3.up*.5f,new(1.3f,3,1.6f));
                m.Part(town,"6B6A66",forge+Vector3.up*.45f,new(1.3f,.9f,1.6f));
                m.Part(town,"+FF8A3C",forge+Vector3.up*.95f,new(.9f,.12f,1.1f));
                m.Part(town,Steel,forge+new Vector3(-flip*1.4f,.65f,1.1f),new(.35f,.3f,.8f));
                m.Part(town,Hide,forge+new Vector3(-flip*1.4f,.28f,1.1f),new(.4f,.55f,.4f),'r');
                plots["arena"]=At(-3.6f,16.5f);
                foreach(int side in new[]{-1,1}) Pennant(At(-3.6f+side*1.6f,17.6f),side<0?banner:Gold);
            }
            else if(site.type==SiteType.Village)
            {
                // Scattered farms around a green, with a windmill.
                Home(-13,3+jitter,6,5,3.2f);Home(13,9,6,5,3.3f);
                Home(-16,-9,5,6,3,true);Home(14.5f,-7+jitter,5,6,3,true);
                Home(-8,-19,6,5,3.1f);Home(10,-19,6,4.6f,3);
                Home(3,16,8,5.5f,3.5f,true,true);
                for(int row=0;row<8;row++)
                {
                    m.Part(town,"7B5B3C",At(21,10+row*1.1f)+Vector3.up*.05f,new(8,.14f,.6f));
                    m.Part(town,"7B5B3C",At(-21,-14-row*1.1f)+Vector3.up*.05f,new(8,.14f,.6f));
                    for(int i=0;i<9;i++)
                    {
                        m.Part(town,(row+i)%2==0?"D6BF72":"8FA64B",At(17.4f+i*.9f,10+row*1.1f)+Vector3.up*.4f,new(.3f,.8f,.3f),'c');
                        m.Part(town,(row+i)%3==0?"6F8F3E":"8FA64B",At(-24.6f+i*.9f,-14-row*1.1f)+Vector3.up*.25f,new(.42f,.4f,.42f),'g');
                    }
                }
                for(int i=0;i<4;i++) m.Part(town,"D0AC52",At(-7+i*2.3f,9.5f+i%2)+Vector3.up*.6f,new(1.9f,1.7f,1.9f),'g');
                var mill=At(-17,15);
                Solid(mill+Vector3.up*3,new(4.2f,8,4.2f));
                m.Part(town,"D8C7A2",mill+Vector3.up*3,new(4.6f,6.4f,4.6f),'r');
                m.Part(town,tiles[0],mill+Vector3.up*7.4f,new(5,2.8f,5),'c');
                for(int i=0;i<4;i++)
                {
                    var sail=m.Part(town,i%2==0?Bone:"CBB28C",mill+new Vector3(0,5.6f,-2.6f)+Quaternion.Euler(0,0,24+i*90)*Vector3.up*2.1f,new(.85f,3.8f,.08f));
                    sail.localRotation=Quaternion.Euler(0,0,24+i*90);
                }
                Stall(7,-1.6f,0);
                Dress(new(0,2),new(-7,-6.5f),new(2,8),new(-3,-1.5f));
                plots["trader"]=At(7,-3.6f);
            }
            else
            {
                // A walled yard with barracks and a drill ground before the great hall.
                Cottage(0,18,14,7,6,"8C948F","4E6470",true,true);
                foreach(int side in new[]{-1,1})
                {
                    var t=At(side*10.5f,18);
                    Solid(t+Vector3.up*4,new(4,10,4));
                    m.Part(town,"7F8A88",t+Vector3.up*4.2f,new(4.4f,8.6f,4.4f),'r');
                    m.Part(town,"6B7776",t+Vector3.up*8.6f,new(5,.8f,5),'r');
                    m.Part(town,banner,t+new Vector3(0,5.6f,-2.2f),new(1.5f,3,.12f));
                    Curtain(side*20,0,1.6f,38,4.2f);
                    Curtain(side*12,-20,15,1.6f,4.2f);
                }
                Home(-14.5f,6,6,6,3.6f);Home(-14.5f,-4+jitter,6,6,3.6f);Home(14.5f,3,6,7,3.6f);
                Home(14.5f,-11,6,5,3.2f);
                for(int i=0;i<4;i++)
                {
                    var post=At(-9+i*2.1f,-14.5f);
                    m.Part(town,Hide,post+Vector3.up*.9f,new(.16f,1.8f,.16f));
                    m.Part(town,"D0AC52",post+Vector3.up*1.25f,new(.6f,.9f,.5f),'r');
                    m.Part(town,Hide,post+Vector3.up*1.35f,new(1.3f,.12f,.12f));
                }
                for(int i=0;i<3;i++)
                {
                    var rack=At(9.6f,-3+i*1.4f);
                    m.Part(town,Hide,rack+Vector3.up*.7f,new(.12f,1.4f,1.1f));
                    for(int k=0;k<3;k++) m.Part(town,Steel,rack+new Vector3(-flip*.12f,.95f,-.35f+k*.35f),new(.06f,1.4f,.08f),'b',8);
                }
                Stall(6,-8,1);
                Dress(new(4.5f,6),new(-7,1.5f),new(-2,8),new(-5,10.5f));
                plots["trader"]=At(6,-10);
            }
            m.Batch(town);
            street=new List<Bounds>(walls);
            Bake();

            void Pennant(Vector3 at,string color)
            {
                m.Part(town,Hide,at+Vector3.up*2,new(.13f,4,.13f));
                m.Part(town,color,at+new Vector3(.5f,3.3f,0),new(.95f,1.1f,.06f));
            }
            void Stall(float x,float z,int i)
            {
                var stall=At(x,z);
                Solid(stall+Vector3.up*.5f,new(3,3,1.5f));
                m.Part(town,Wood,stall+Vector3.up*.5f,new(3,1,1.4f));
                foreach(int side in new[]{-1,1}) m.Part(town,Hide,stall+new Vector3(side*1.4f,1.3f,.5f),new(.11f,2.6f,.11f));
                for(int k=0;k<4;k++) m.Part(town,k%2==0?Bone:i==1?"B8923F":banner,stall+new Vector3(-1.2f+k*.8f,2.5f,-.05f),new(.8f,.09f,2.1f),'b',14);
                for(int k=0;k<5;k++) m.Part(town,new[]{"C24436","D6BF72","738940","A56A3A","859DA5"}[(k+i)%5],stall+new Vector3(-1.1f+k*.55f,1.14f,-.1f),new(.36f,.34f,.42f),'g');
            }
            // Well, muster tent, lamps and the places where named people stand.
            void Dress(Vector2 wellAt,Vector2 tentAt,Vector2 notable,Vector2 guests)
            {
                var well=At(wellAt.x,wellAt.y);
                Solid(well+Vector3.up*.5f,new(1.7f,3,1.7f));
                m.Part(town,"8C948F",well+Vector3.up*.45f,new(1.8f,.9f,1.8f),'r');
                m.Part(town,Ink,well+Vector3.up*.91f,new(1.3f,.06f,1.3f),'r');
                foreach(int side in new[]{-1,1}) m.Part(town,Hide,well+new Vector3(side*.8f,1.3f,0),new(.14f,2.2f,.14f));
                m.Part(town,tiles[0],well+Vector3.up*2.65f,new(2.3f,.9f,2.3f),'c');
                var tent=At(tentAt.x,tentAt.y);
                Solid(tent+Vector3.up,new(3,4,2.4f));
                m.Part(town,banner,tent+Vector3.up*1.5f,new(4,3,4),'c');
                m.Part(town,Gold,tent+Vector3.up*3.1f,new(.2f,.5f,.2f),'c');
                plots["recruiter"]=tent+Vector3.back*2.6f;
                plots["notable"]=At(notable.x,notable.y);
                plots["guests"]=At(guests.x,guests.y);
                foreach(var (x,z) in new[]{(-4.2f,-8f),(4.2f,-8f),(-4.4f,5.5f),(4.4f,5.5f)})
                {
                    var lamp=At(x,z);
                    m.Part(town,Hide,lamp+Vector3.up*1.4f,new(.13f,2.8f,.13f));
                    m.Part(town,"+FFD88A",lamp+Vector3.up*2.85f,new(.36f,.46f,.36f),'g');
                    m.Part(town,banner,lamp+new Vector3(.34f,2.05f,0),new(.5f,1,.05f));
                }
            }
        }

        // Interiors: a flat floor above the terrain, four walls and a ceiling.
        public const float RoomHeight=4.3f;
        bool indoors;
        float floorLevel;
        public float Ceiling=>indoors?floorLevel+RoomHeight:float.PositiveInfinity;

        // A hall that is fought over stands high above the field, has no tables, and its ceiling is solid.
        public void ShowRoom(Room kind,string banner,float lift=0)
        {
            if(room){room.gameObject.SetActive(false);Object.Destroy(room.gameObject);room=null;}
            bool open=kind==Room.Street;
            if(town){town.gameObject.SetActive(open);solids.gameObject.SetActive(open);}
            scenery.gameObject.SetActive(open);
            indoors=false;
            walls.Clear();
            if(open){walls.AddRange(street);Bake();return;}
            floorLevel=float.NegativeInfinity;
            for(int x=-9;x<=9;x+=3) for(int z=-7;z<=7;z+=2) floorLevel=Mathf.Max(floorLevel,Point(x,z).y);
            floorLevel+=.12f+lift;
            indoors=true;
            room=Node(null,"Interior",Vector3.zero);
            var c=new Vector3(Center.x,floorLevel,Center.z);
            bool hall=kind==Room.Hall;
            string stone=hall?"8C948F":"B79B6C", beam=hall?"5B4A40":Hide;
            Transform Part(string color,float x,float y,float z,float w,float h,float d,char shape='b',float tilt=0)=>m.Part(room,color,c+new Vector3(x,y,z),new(w,h,d),shape,tilt);
            void Block(float x,float y,float z,float w,float h,float d,bool sight=true)
            {
                var go=new GameObject("Solid");
                go.transform.SetParent(blocks,false);
                go.transform.position=c+new Vector3(x,y,z);
                go.AddComponent<BoxCollider>().size=new(w,h,d);
                if(sight) walls.Add(new Bounds(go.transform.position,new(w,h,d)));
            }
            blocks=Node(null,"Interior walls",Vector3.zero);
            Block(0,-.5f,0,20,1,16,false);
            if(lift>0) Block(0,RoomHeight+.6f,0,15,1,11,false);
            for(int i=0;i<9;i++) Part(i%2==0?"7A563C":"6E4C35",-6.2f+i*1.55f,-.05f,0,1.52f,.1f,10.4f);
            foreach(int side in new[]{-1,1})
            {
                Block(side*7.3f,2.2f,0,.6f,6,11);Part(stone,side*7.3f,2.15f,0,.6f,RoomHeight,11);
                Block(0,2.2f,side*5.3f,15,6,.6f);Part(stone,0,2.15f,side*5.3f,15,RoomHeight,.6f);
                for(int k=-1;k<=1;k++) Part(beam,side*6.95f,2.15f,k*3.4f,.22f,RoomHeight,.3f);
            }
            Part(hall?"6B7776":"8A6B4E",0,RoomHeight+.1f,0,15,.2f,11);
            for(int k=-2;k<=2;k++) Part(beam,k*2.9f,RoomHeight-.18f,0,.28f,.32f,10.4f);
            Part(Ink,0,1.05f,-4.96f,1.3f,2.2f,.12f);Part(Wood,0,1,-4.92f,1.1f,2,.12f);
            // Hearth
            Block(-6.4f,1,-.2f,1.2f,2,2.6f);
            Part("6B6A66",-6.5f,1.1f,-.2f,1,2.2f,2.6f);Part("6B6A66",-6.6f,3.2f,-.2f,.7f,2.2f,1.5f);
            Part(Ink,-6.02f,.7f,-.2f,.16f,1,1.6f);Part("+FF8A3C",-5.95f,.5f,-.2f,.2f,.55f,1.1f,'g');Part("+FFD88A",-5.9f,.42f,-.2f,.2f,.3f,.6f,'g');
            void Table(float x,float z,float w)
            {
                Block(x,.5f,z,w,1,1);
                Part(Wood,x,.88f,z,w,.12f,1.1f);
                foreach(int s in new[]{-1,1}){Part(beam,x+s*(w*.5f-.2f),.42f,z,.16f,.84f,.8f);Part(beam,x,.42f,z+s*.95f,w,.1f,.32f);}
                for(int k=0;k<3;k++)
                {
                    Part(k==1?"+FFD88A":"A56A3A",x-w*.3f+k*w*.3f,1.04f,z+(k%2-.5f)*.3f,.14f,.22f,.14f,'r');
                }
            }
            if(hall)
            {
                if(lift<=0){Table(-2.2f,-.5f,3.4f);Table(2.8f,-.5f,3.4f);}
                Part("6B7776",0,.12f,4,5,.24f,1.8f);
                Part(Wood,0,1.1f,4.5f,1.2f,2.2f,.25f);Part(Wood,0,.65f,4,1.2f,.2f,.9f);Part(Gold,0,2.3f,4.5f,.5f,.4f,.3f,'c');
                Block(0,1,4.3f,1.4f,2,1);
                foreach(int s in new[]{-1,1}) for(int k=0;k<2;k++) Part(banner,s*(2.4f+k*2.4f),2.6f,4.93f,1.2f,2.4f,.08f);
            }
            else
            {
                Table(-3.2f,-.5f,2.4f);Table(.4f,-.5f,2.4f);
                Block(4.4f,.6f,1.9f,3.6f,1.2f,.8f);
                Part(Wood,4.4f,.55f,1.9f,3.6f,1.1f,.7f);Part(beam,4.4f,1.14f,1.9f,3.8f,.12f,.95f);
                for(int k=0;k<3;k++){Part("A8713A",3.2f+k*1.15f,.6f,4.5f,.95f,1.1f,.95f,'r');Part(Ink,3.2f+k*1.15f,.6f,4.5f,.98f,.12f,.98f,'r');}
                for(int k=0;k<6;k++) Part(k%2==0?"738940":"859DA5",2.9f+k*.55f,2.2f,4.88f,.2f,.42f,.2f,'r');
                Part(beam,4.3f,1.95f,4.86f,3.6f,.1f,.35f);
            }
            foreach(var (x,y,z,color,power) in new[]{(-5.2f,1.3f,-.2f,"FF9A55",9f),(0f,3.5f,1.2f,"FFD9A0",11f),(4.6f,3.2f,-1.6f,"FFD9A0",8f)})
            {
                var lamp=new GameObject("Lamp").AddComponent<Light>();
                lamp.transform.SetParent(blocks,false);
                lamp.transform.position=c+new Vector3(x,y,z);
                lamp.type=LightType.Point;lamp.range=11;lamp.intensity=power;lamp.color=Tint(color);
            }
            m.Batch(room);
            blocks.SetParent(room,true);
            Bake();
        }
        Transform blocks;

        // Remove the settlement and restore the open field.
        public void Raze()
        {
            foreach(var t in new[]{town,solids})
            {
                t.gameObject.SetActive(false);
                Object.Destroy(t.gameObject);
            }
            walls.Clear();plots.Clear();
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

        // Tournament ground: a smaller fighting circle with a rail and a seated crowd.
        void Arena(string color,float size)
        {
            bound=size;
            var stand=Node(null,"Tournament ground",Vector3.zero);
            var flags=new Heap(m);
            string[] cloth={"8A6B4E","6F7F58","9A5B4A","5E7386","B09A6A","7B5C74",color};
            for(int i=0;i<48;i++)
            {
                var turn=Quaternion.Euler(0,i*7.5f,0);
                var edge=Ground(Center+turn*Vector3.forward*(size+.8f));
                m.Part(stand,Hide,edge+Vector3.up*.6f,new(.16f,1.2f,.16f));
                var rail=m.Part(stand,i%6==0?color:Wood,edge+Vector3.up*1.05f,new(1.85f*size/12.6f,.14f,.12f));
                rail.localRotation=turn;
                for(int row=0;row<3;row++)
                {
                    if(i%12==0) continue;
                    var seat=Ground(Center+turn*Vector3.forward*(size+3.4f+row*1.5f))+Vector3.up*(.35f+row*.75f);
                    var bench=m.Part(stand,"7A563C",seat,new(2.4f+row*.2f,.7f+row*.6f,1.4f));
                    bench.localRotation=turn;
                    if((i*5+row*3)%7==0) continue;
                    var person=m.Part(stand,cloth[(i+row*2)%7],seat+Vector3.up*(.85f+row*.3f),new(.55f,1,.45f),'r');
                    person.localRotation=turn;
                    m.Part(stand,(i+row)%3==0?"A8744F":"E0B08C",seat+Vector3.up*(1.52f+row*.3f),new(.36f,.36f,.36f),'g');
                }
                if(i%12==0) Banner(flags,Ground(Center+turn*Vector3.forward*(size+2.4f)),color);
            }
            m.Batch(stand);
            flags.Raise(stand);
        }
    }
}
