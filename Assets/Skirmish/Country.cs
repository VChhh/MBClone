using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;
using Object = UnityEngine.Object;

namespace Briarwatch
{
    // The size and shape of the field. Battles in the open get room to manoeuvre, hills to stand on and
    // cover to go around. Before a wall lies a long stretch of open ground.
    public sealed partial class Battlefield
    {
        public const float Widest=76;
        public bool Open {get;private set;}
        public float Radius=>bound;
        // How far the first rank of each army stands from the middle.
        public float South {get;private set;}=8;
        public float North {get;private set;}=8;
        // The distance between the armies when the battle starts.
        public float Opening=>South+North;
        // Ground beyond the southern edge of a walled yard.
        float apron;
        public Vector3 Middle=>Center+Vector3.back*(apron*.5f);
        public float Span=>bound+apron*.5f;
        float Girth=>2*(Mathf.PI*bound+apron);
        public struct Hill { public Vector2 at; public float radius, height; }
        readonly List<Hill> hills=new();
        public IReadOnlyList<Hill> Hills=>hills;
        readonly List<Vector2> groves=new();
        public IReadOnlyList<Vector2> Groves=>groves;
        TerrainData shaped;

        // A point on the edge and the way out from there. The share goes once around, from the east.
        (Vector2 at,Vector2 way) Edge(float share)
        {
            float half=Mathf.PI*bound,s=Mathf.Repeat(share,1)*Girth;
            Vector2 Turn(float a)=>new(Mathf.Cos(a),Mathf.Sin(a));
            if(s<half){var way=Turn(s/bound);return (way*bound,way);}
            s-=half;
            if(s<apron) return (new(-bound,-s),Vector2.left);
            s-=apron;
            if(s<half){var way=Turn(Mathf.PI+s/bound);return (way*bound+Vector2.down*apron,way);}
            return (new(bound,-apron+s-half),Vector2.right);
        }

        // Where a soldier who has had enough leaves the field.
        public Vector3 Exit(Vector3 from,bool south)
        {
            if(!Open) return Point(0,south?-28-apron:28);
            float x=Mathf.Clamp(from.x-Center.x,-bound*.6f,bound*.6f),z=Mathf.Sqrt((bound-1)*(bound-1)-x*x);
            return Point(x,south?-z:z);
        }

        void Layout(BattlePlan plan)
        {
            int n=plan.MaxSide;
            Open=!plan.arena && plan.goal is Goal.Rout or Goal.Control or Goal.Defend;
            if(Open)
            {
                South=North=Mathf.Clamp(14+n*.5f,18,44);
                bound=Mathf.Clamp(South+32,50,Widest);
                // Whoever waits behind stakes or around a banner is already there.
                if(plan.camp || plan.goal==Goal.Defend){North=Mathf.Min(bound-24,North*1.4f);South=8;}
                else if(plan.goal==Goal.Control){South=Mathf.Min(bound-24,South*1.2f);North=8;}
            }
            else if(plan.Walled){apron=44;South=8+Mathf.Min(16,n*.16f);}
            else return;
            rng=new System.Random(plan.ground*7919+(int)plan.region*131+421);
            if(Open)
            {
                Survey(plan);
                if(hills.Count>0) Shape();
            }
            Object.Destroy(scenery.gameObject);
            Dress();
        }

        // Hills and groves, away from the middle, where the armies meet, and from water.
        float waterline;
        void Survey(BattlePlan plan)
        {
            // Positive z is ahead of the company. The road and map determine
            // the key terrain, then the normal survey fills in its surroundings.
            if(plan.vantage!=0)
            {
                float sign=plan.vantage>0?1:-1;
                float front=sign>0?North:-South;
                if(plan.region==Region.Ford)waterline=front*.5f;
                else if(plan.region==Region.Orchard)
                {
                    groves.Add(new Vector2(9,front-sign*6));
                    groves.Add(new Vector2(-12,front-sign*5));
                }
                else
                    hills.Add(new Hill{at=new Vector2(0,front),radius=18,height=plan.region==Region.Quarry?4.8f:3.2f});
            }
            if(plan.waylay)
            {
                South=15;North=5;
                groves.Add(new Vector2(-12,-21));groves.Add(new Vector2(12,-21));
            }
            float share=bound/Widest;
            int Many(int n)=>Mathf.Max(1,Mathf.RoundToInt(n*share*share));
            bool Dry(Vector2 p,float room)=>plan.region!=Region.Ford || Mathf.Abs(p.y-waterline)>room+Bank+1;
            int most=Many(plan.region switch {Region.Quarry=>5,Region.Hamlet=>3,_=>4});
            for(int i=0;i<90 && hills.Count<most;i++)
            {
                float r=Range(13,19),a=Range(0,2*Mathf.PI),d=Range(r+13,bound-r*.5f);
                var at=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*d;
                if(plan.vantage!=0 && (at-new Vector2(0,plan.vantage>0?-South:North)).magnitude<r+3)continue;
                if(!Dry(at,r) || hills.Exists(o=>(o.at-at).magnitude<(o.radius+r)*.85f)) continue;
                hills.Add(new Hill{at=at,radius=r,height=r*Range(.17f,.25f)});
            }
            most=Many(plan.region switch {Region.Quarry=>2,Region.Hamlet=>3,Region.Orchard=>3,_=>5});
            for(int i=0;i<90 && groves.Count<most;i++)
            {
                float a=Range(0,2*Mathf.PI),d=Range(23,bound-9);
                var at=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*d;
                if(!Dry(at,5) || groves.Exists(o=>(o-at).sqrMagnitude<15*15)) continue;
                groves.Add(at);
            }
        }

        // The hills become part of a copy of the terrain, so that feet, arrows and the drawn ground agree.
        void Shape()
        {
            shaped=Object.Instantiate(terrain.terrainData);
            var size=shaped.size;
            int most=shaped.heightmapResolution;
            float step=size.x/(most-1);
            var corner=Center-terrain.transform.position-new Vector3(bound+20,0,bound+20);
            int x0=Mathf.Clamp(Mathf.FloorToInt(corner.x/step),0,most-1),z0=Mathf.Clamp(Mathf.FloorToInt(corner.z/step),0,most-1);
            int wide=Mathf.Min(most-Mathf.Max(x0,z0),Mathf.CeilToInt((bound+20)*2/step));
            var heights=shaped.GetHeights(x0,z0,wide,wide);
            for(int j=0;j<wide;j++) for(int i=0;i<wide;i++)
            {
                var p=new Vector2((x0+i)*step,(z0+j)*step)-new Vector2(Center.x-terrain.transform.position.x,Center.z-terrain.transform.position.z);
                float rise=0;
                foreach(var h in hills) rise=Mathf.Max(rise,Swell(h,p));
                if(rise>0) heights[j,i]+=rise/size.y;
            }
            shaped.SetHeights(x0,z0,heights);
            terrain.terrainData=shaped;
            terrain.GetComponent<TerrainCollider>().terrainData=shaped;
        }
        static float Swell(Hill h,Vector2 p)
        {
            float d=(p-h.at).magnitude/h.radius;
            return d>=1?0:h.height*(.5f+.5f*Mathf.Cos(d*Mathf.PI));
        }

        // The best hilltop near an army that does not lie much closer to the enemy.
        public bool HighGround(Vector3 from,Vector3 ahead,float reach,out Vector3 top)
        {
            top=from;
            float best=1.2f;
            foreach(var h in hills)
            {
                var at=Point(h.at.x,h.at.y);
                var way=Vector3.ProjectOnPlane(at-from,Vector3.up);
                float gain=at.y-from.y-way.magnitude*.05f;
                if(way.magnitude>reach || Vector3.Dot(way,ahead)>reach*.6f || gain<=best) continue;
                best=gain;top=at;
            }
            return best>1.2f;
        }

        // What each region adds beyond its middle: groves everywhere, and rocks, farms or rows of trees.
        void Furnish(BattlePlan plan,Action<float,float,float,float,float,string> wall,Action<float,float> house,Action<float,float,int> fruit)
        {
            foreach(var g in groves)
                for(int i=0;i<6;i++)
                {
                    float a=i*1.05f+g.x,d=i==0?0:Range(2.4f,4.6f),x=g.x+Mathf.Cos(a)*d,z=g.y+Mathf.Sin(a)*d,h=Range(5,8);
                    wall(x,z,.6f,.6f,2.6f,"643D2C");
                    for(int j=0;j<3;j++)
                        m.Part(null,j==0?"244A45":j==1?"326052":"49775E",Point(x,z)+Vector3.up*h*(.42f+j*.2f),new(h*(.5f-j*.1f),h*.45f,h*(.5f-j*.1f)),'c');
                }
            void Around(int n,float near,Action<float,float> put)
            {
                for(int i=0;i<n;i++)
                {
                    float a=(i+Range(.15f,.85f))*2*Mathf.PI/n,d=Range(near,bound-8);
                    if(!groves.Exists(g=>(g-new Vector2(Mathf.Cos(a),Mathf.Sin(a))*d).sqrMagnitude<70)) put(Mathf.Cos(a)*d,Mathf.Sin(a)*d);
                }
            }
            if(plan.region==Region.Quarry) Around(9,24,(x,z)=>wall(x,z,Range(2.5f,6),Range(2.5f,5),Range(1.5f,3.2f),null));
            if(plan.region==Region.Hamlet) Around(6,27,house);
            if(plan.region==Region.Orchard)
                foreach(int side in new[]{-1,1}) for(int i=0;i<3;i++) for(int j=-1;j<=1;j++)
                    if(bound>58 || i<2) fruit(side*(27+i*6),side*8+j*6,i+j+1);
        }

        public void Dispose()
        {
            DisposeRoutes();
            if(shaped) Object.Destroy(shaped);
        }
    }
}
