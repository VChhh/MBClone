using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        public bool InStreet {get;private set;}
        public bool InLastStand=>InHall || InStreet;
        int LastSide=>InStreet?16:HallSide;
        int streetGuard;

        // Keep the actual soldiers, including their equipment and muster records.
        void ReserveStreet()
        {
            if(!Plan.Walled || !Plan.town || !Plan.street)return;
            var line=units.FindAll(u=>u.Present && u.Team!=Stormers && u.Team!=Company.Target &&
                u!=Player && u.Escort<0 && (u.Title==null || u.Service is {sworn:false}) && !u.Summoned);
            if(line.Count<12)return;
            // Posting the first infantry file to the street stripped one wing and
            // removed the highest ranks from the gate. Take a cross-section instead.
            streetGuard=Mathf.Clamp(line.Count/4,4,12);
            for(int i=0;i<streetGuard;i++)
            {
                var u=line[(2*i+1)*line.Count/(2*streetGuard)];
                if(u.Mounted)u.Mount(false);
                if(u.Ride!=null){u.Ride.Root.gameObject.SetActive(false);u.Ride=null;}
                u.StepOut();
            }
        }
    }

    public sealed partial class Battlefield
    {
        bool streetFight;
        public void EnterStreet(string banner,bool inner=false)
        {
            streetFight=true;
            floorLevel=Center.y+HallLift;
            walls.Clear();ice.Clear();stakes.Clear();
            Objective=Point(0,0);
            m.Part(null,"AB9576",Objective+Vector3.down*.17f,new(42,.32f,44));
            void Solid(string color,float x,float z,float w,float h,float d)
            {
                Vector3 p=Point(x,z)+Vector3.up*(h*.5f),size=new(w,h,d);
                var t=m.Part(null,color,p,size);
                t.gameObject.AddComponent<BoxCollider>();
                walls.Add(new Bounds(p,size));
            }
            foreach(int side in new[]{-1,1})
            {
                Solid("807665",0,side*16,20,4,1);
                m.Part(null,Wood,Point(0,side*15.4f)+Vector3.up*1.6f,new(4,3.2f,.15f));
                m.Part(null,banner,Point(0,side*15.3f)+Vector3.up*4,new(1.4f,2,.12f));
                m.Part(null,"887863",Point(7*side,0),new(4,.06f,31));
                for(int i=-3;i<=3;i++)
                {
                    float z=5*i,h=5+(i&1);
                    Solid(i%2==0?"D0B68E":"B99875",side*12,z,6,h,5);
                    m.Part(null,Wood,Point(side*8.95f,z)+Vector3.up*1.2f,new(.15f,2.4f,1.3f));
                    m.Part(null,Hide,Point(side*8.94f,z)+Vector3.up*2.9f,new(.16f,.22f,5));
                    m.Part(null,Hide,Point(side*8.94f,z+2.35f)+Vector3.up*h*.5f,new(.16f,h,.24f));
                    foreach(int j in new[]{-1,1})
                    {
                        m.Part(null,Ink,Point(side*8.94f,z+j)+Vector3.up*4,new(.14f,1,1));
                        m.Part(null,"894C39",Point(side*12,z+j*1.34f)+Vector3.up*(h+.74f),new(7,.22f,3.2f),'b',j*31);
                    }
                }
                // Two wide gaps at each line give both wings a route.
                if(!inner)Barricade(0,side*2,5,.8f,false);
                else Solid("776859",side*6,0,6,4,1.4f);
                foreach(int wing in new[]{-1,1})Barricade(wing*7.8f,side*2,2.4f,.8f,false);
            }
            if(inner)BuildInnerGate();
            Bake();
        }
    }
}
