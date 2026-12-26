using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static Briarwatch.Models;

namespace Briarwatch
{
    // The local clearing is nearly flat. Project routes onto its heightfield at movement time.
    public sealed partial class Battlefield
    {
        readonly List<Bounds> walls = new();
        NavMeshData data;
        NavMeshDataInstance nav;
        GameObject gate;
        Bounds gateBounds;
        Transform standard;
        public int GateHP { get; private set; }
        public int GateFull { get; private set; }=GateMax;
        public Vector3 Objective { get; private set; }
        public Vector3 Door => Point(0,3);
        public bool Blocked(Vector3 a,Vector3 b,float margin=.12f)
        {
            var ray=new Ray(a,b-a);
            foreach(var entry in walls)
            {
                var bounds=entry;
                bounds.Expand(new Vector3(margin*2,0,margin*2));
                if (bounds.IntersectRay(ray,out float distance) && distance<Vector3.Distance(a,b)) return true;
            }
            return false;
        }

        public void Prepare(BattlePlan plan)
        {
            Layout(plan);
            SetClimate(plan.region,plan.hour,plan.weather==Weather.Snow,plan.season);
            Objective=Point(0,plan.Walled ? 13 : plan.goal==Goal.Defend ? -10 : 0);
            if(plan.camp) Entrench();
            if(plan.arena) Arena(BattlePlan.Color(plan.allied),plan.lists==Lists.Mounted?18.6f:12.6f);
            void Wall(float x,float z,float width,float depth,float height,bool door=false,string paint=null)
            {
                var center=Point(x,z)+Vector3.up*height*.5f;
                var size=new Vector3(width,height,depth);
                var t=m.Part(null,door ? Wood : paint ?? (plan.town ? "9C8C70" : plan.Walled ? "637581":"757F76"),center,size);
                t.gameObject.AddComponent<BoxCollider>();
                t.gameObject.layer=LayerMask.NameToLayer("Default");
                t.name=door ? "Oak gate" : "Rampart";
                walls.Add(new Bounds(center,size));
                if (door)
                {
                    gate=t.gameObject;gateBounds=walls[walls.Count-1];
                    GateHP=GateFull=Mathf.RoundToInt(GateMax*plan.gate);
                    for (int i=-1;i<=1;i++)
                        m.Part(t,Ink,new(0,i*.35f,0),new(1.01f,.046f,1.1f));
                }
                else if(plan.Walled)
                    for (float dx=-width*.5f+.6f;dx<width*.5f;dx+=1.8f)
                        m.Part(null,Steel,center+new Vector3(dx,height*.5f,0),new(.95f,1.2f,depth));
            }
            void House(float x,float z)
            {
                Wall(x,z,4.6f,4,2.6f,paint:"B79C78");
                var roof=Point(x,z)+Vector3.up*2.6f;
                for(int side=-1;side<=1;side+=2) m.Part(null,side<0?"7A4A33":"8A5539",roof+new Vector3(0,.7f,side*1.15f),new(5.2f,.16f,2.9f),'b',side*32);
                m.Part(null,Wood,Point(x,z)+new Vector3(0,.95f,-2.02f),new(.95f,1.9f,.08f));
                foreach(float dx in new[]{-1.5f,1.5f}) m.Part(null,plan.hour==Hour.Night?"+FFC766":Ink,Point(x,z)+new Vector3(dx,1.5f,-2.02f),new(.6f,.6f,.08f));
            }
            void Fruit(float x,float z,int k)
            {
                Wall(x,z,.85f,.85f,3.1f);
                m.Part(null,k%2==0?"747F32":"C77A35",Point(x,z)+Vector3.up*4,new(4.3f,3.8f,4.3f),'g');
            }
            if(Open) Furnish(plan,(x,z,width,depth,height,paint)=>Wall(x,z,width,depth,height,paint:paint),House,Fruit);
            if (plan.region==Region.Quarry)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Wall(i*8,-2,5,3,2.25f);
                    Wall(i*15,6,3,6,3);
                    Wall(i*14,-9,3,4,1.5f);
                }
            }
            if (plan.region==Region.Ford) Flood(plan.Walled?-7:waterline);
            if (plan.region==Region.Hamlet)
                foreach(var (x,z) in plan.town?new[]{(-15f,-9f),(17f,-10f),(-19f,14f),(19f,14f),(-11f,21f),(11f,21f)}:plan.Walled?new[]{(-15f,-9f),(17f,-10f)}:new[]{(-9f,3f),(9f,-3f),(-17f,-6f),(17f,6f),(-15f,12f),(15f,-13f)})
                    House(x,z);
            if (plan.region==Region.Orchard)
            {
                for(int i=-2;i<=2;i++) for(int j=-2;j<=2;j++)
                {
                    if(i==0 || j==1) continue;
                    Fruit(6*i+Mathf.Sign(i)*4,j*6,i+j);
                }
            }
            if (plan.Walled)
            {
                Wall(-16.5f,3,27,1.8f,4);
                // The old stretch stands between the two sound parts of the right wall.
                float near=BreachX-BreachWidth*.5f,far=BreachX+BreachWidth*.5f;
                Wall((3+near)*.5f,3,near-3,1.8f,4);
                Wall((far+30)*.5f,3,30-far,1.8f,4);
                OldStretch(plan);
                Wall(-4,3,2.1f,3,6);
                Wall(4,3,2.1f,3,6);
                RaiseLadders();
                Wall(0,3,6,1.15f,3.2f,true);
            }
            if(plan.goal is Goal.Siege or Goal.Hold or Goal.Defend or Goal.Control)
            {
                standard=Node(null,"Capture standard",Objective);
                m.Part(standard,Hide,new(0,2,0),new(.13f,4,.13f),'r');
                m.Part(standard,Gold,new(.73f,3.25f,0),new(1.4f,1,.1f));
                for(int i=0;i<32;i++)
                {
                    var rot=Quaternion.Euler(0,i*11.25f,0);
                    var p=Ground(Objective+rot*Vector3.forward*4);
                    m.Part(null,"+FFD984",p+Vector3.up*.038f,new(.53f,.065f,.09f)).rotation=rot;
                }
            }
            if(plan.caravan!=null)ParkWagons(plan);
            if(plan.rows!=null)SetRows(plan.rows);
            if(walls.Count!=0) Bake();
        }

        void Bake()
        {
            DisposeRoutes();
            var inputs=new List<NavMeshBuildSource>();
            void Box(Vector3 p,Vector3 scale,int area) => inputs.Add(new NavMeshBuildSource {
                shape=NavMeshBuildSourceShape.Box, size=scale,
                transform=Matrix4x4.Translate(p), area=area
            });
            float level=indoors || streetFight?floorLevel:Center.y;
            float wide=2*bound+2,deep=wide+apron;
            var middle=new Vector3(Center.x,level,Center.z-apron*.5f);
            Box(middle+Vector3.down*.5f,new(wide,1,deep),0);
            foreach(var wall in walls)
                Box(new Vector3(wall.center.x,level+1,wall.center.z),new Vector3(wall.size.x,4,wall.size.z)+(standingRows && wall.size.y<1?new Vector3(2.8f,0,2.4f):Vector3.zero),1);
            var settings=NavMesh.GetSettingsByIndex(0);
            // Open country has no narrow doors, so a coarser mesh is good enough there.
            if(Open){settings.overrideVoxelSize=true;settings.voxelSize=.3f;}
            data=NavMeshBuilder.BuildNavMeshData(settings,inputs,new Bounds(middle,new Vector3(wide+2,16,deep+2)),Vector3.zero,Quaternion.identity);
            if(data) nav=NavMesh.AddNavMeshData(data);
        }

        public void DisposeRoutes()
        {
            if(nav.valid) nav.Remove();
            if(data) Object.Destroy(data);
        }

        public void Batter(int power)
        {
            if (GateHP<=0) return;
            GateHP=Mathf.Max(0,GateHP-power);
            if(GateHP>0) return;
            gate.SetActive(false);
            walls.Remove(gateBounds);
            Bake();
        }

        public Vector3 NextCorner(Vector3 start,Vector3 end,NavMeshPath path)
        {
            if (!nav.valid || !Blocked(start+Vector3.up*.5f,end+Vector3.up*.5f,.6f)) return end;
            // The mesh is flat. Hills only exist in the ground below it.
            Vector3 Flat(Vector3 p){if(Open) p.y=Center.y;return p;}
            if(!NavMesh.SamplePosition(Flat(start),out var a,3,NavMesh.AllAreas) ||
               !NavMesh.SamplePosition(Flat(end),out var b,4,NavMesh.AllAreas)) return end;
            if(!NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)) return end;
            var points=path.corners;
            for(int i=1;i<points.Length;i++)
                if(Vector3.ProjectOnPlane(points[i]-start,Vector3.up).sqrMagnitude>.18f)
                    return Ground(points[i]);
            return end;
        }
    }
}
