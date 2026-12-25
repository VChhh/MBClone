using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Hour { Noon, Dawn, Dusk, Night }

    // Regional ground colors and time of day. The scene reload between battles restores the defaults.
    public sealed partial class Battlefield
    {
        static readonly string[] Meadow={
            "95A75A","A5AE60","8E9E54","AEAD63","C7A064","CEA96E","D6BF72","738940","899A47","244A45","326052","49775E"};
        static readonly string[] Dust={
            "B39A6B","BDA475","A88F62","C2AB7C","9C8768","A79273","C9B27A","8C8250","9A8E58","3F4F3F","55624A","6F7550"};
        static readonly string[] Autumn={
            "A9A04E","B8A654","9C9548","C0A858","B58F5C","BF9A68","D9A84E","9A7A34","B08A3C","6B4A2A","A85F2C","C98438"};

        static readonly string[] White={
            "E4EAEC","DCE4E8","D3DDE2","E9EEEF","C2C6C6","CDD0CE","B9B08C","8F9C86","98A48C","5F7F80","7F9C9A","A4B8B6"};

        public void SetClimate(Region region,Hour hour,bool snow=false,Season season=Season.Summer)
        {
            // Snow lies all winter, whether or not more of it is falling.
            var palette=snow || season==Season.Winter?White:region==Region.Quarry?Dust:region==Region.Orchard || season==Season.Autumn?Autumn:null;
            if(palette!=null)
            {
                var swap=new Dictionary<Material,Material>();
                for(int i=0;i<Meadow.Length;i++) swap[m.Paint(Meadow[i])]=m.Paint(palette[i]);
                foreach(var r in scenery.GetComponentsInChildren<Renderer>())
                    if(swap.TryGetValue(r.sharedMaterial,out var paint)) r.sharedMaterial=paint;
            }
            if(hour==Hour.Noon) return;
            if(hour==Hour.Night){Nightfall();return;}
            bool dawn=hour==Hour.Dawn;
            foreach(var sun in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if(sun.type!=LightType.Directional) continue;
                sun.transform.rotation=Quaternion.Euler(dawn?20:16,dawn?-62:58,0);
                sun.color=Models.Tint(dawn?"FFE3BD":"FFBE85");
                sun.intensity=dawn?1.25f:1.35f;
            }
            RenderSettings.fogColor=Models.Tint(dawn?"D9CFC4":"D9AE93");
            RenderSettings.ambientSkyColor=Models.Tint(dawn?"9FB2C9":"9C90B4");
            RenderSettings.ambientEquatorColor=Models.Tint(dawn?"B8ADA4":"B08C84");
            RenderSettings.ambientGroundColor=Models.Tint("5A5148");
        }

        void Nightfall()
        {
            foreach(var sun in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if(sun.type!=LightType.Directional) continue;
                sun.transform.rotation=Quaternion.Euler(38,-40,0);
                sun.color=Models.Tint("9DB6E8");
                sun.intensity=.55f;
            }
            RenderSettings.fogColor=Models.Tint("1C2A3E");
            RenderSettings.ambientSkyColor=Models.Tint("3E5377");
            RenderSettings.ambientEquatorColor=Models.Tint("33425C");
            RenderSettings.ambientGroundColor=Models.Tint("1D2430");
            for(int i=0;i<4;i++)
            {
                var at=Point(i%2==0?-7:7,i<2?1-South:North);
                m.Part(null,Models.Hide,at+Vector3.up*.8f,new(.11f,1.6f,.11f),'r');
                m.Part(null,"+FFB347",at+Vector3.up*1.75f,new(.24f,.36f,.24f),'g');
                var fire=Models.Node(null,"Torch",at+Vector3.up*2.1f).gameObject.AddComponent<Light>();
                fire.type=LightType.Point;fire.range=15;fire.intensity=14;fire.color=Models.Tint("FFB060");
            }
        }

        // Weather changes how fast people move here. Its effect on shots is in Projectiles and Skirmish.Sight.
        Weather weather;
        float? river;
        const float Bank=2.4f, Bridge=2.6f;
        // Two more bridges stand far out where there is room for them.
        float Ferry=>Open?bound*.44f:1000;
        bool Bridged(float x)=>Mathf.Min(Mathf.Abs(x),Mathf.Abs(Mathf.Abs(x)-Ferry))<=Bridge;
        public bool Wading(Vector3 p)=>river.HasValue && Mathf.Abs(p.z-Center.z-river.Value)<Bank && !Bridged(p.x-Center.x);
        public float Footing(Vector3 p)=>indoors?1:(weather==Weather.Snow?.9f:1)*(Wading(p)?.6f:Rubble(p)?.7f:1);

        void Flood(float z)
        {
            river=z;
            int far=Mathf.RoundToInt((bound+18)/2.6f);
            for(int i=-far;i<=far;i++)
            {
                m.Part(null,i%2==0?"4F93A8":"568FA0",Point(i*2.6f,z)+Vector3.up*.03f,new(2.62f,.09f,2*Bank));
                foreach(int side in new[]{-1,1}) if(i%3==0 && Mathf.Abs(i)>1)
                    m.Part(null,"7E877F",Point(i*2.6f,z+side*(Bank+.1f))+Vector3.up*.1f,new(.9f,.4f,.7f),'g',0,i*31);
            }
            foreach(float x in Open?new[]{0,-Ferry,Ferry}:new[]{0f})
                for(int i=-3;i<=3;i++) m.Part(null,i%2==0?Models.Wood:"8A5533",Point(x,z+i*.8f)+Vector3.up*.1f,new(2*Bridge,.12f,.76f));
        }

        Transform fall;
        public void SetWeather(Weather value,Hour hour,Camera view)
        {
            weather=value;
            if(hour==Hour.Night || value!=Weather.Clear) view.clearFlags=CameraClearFlags.SolidColor;
            if(hour==Hour.Night) view.backgroundColor=Models.Tint("131D2C");
            // The air of a large field has to let the other army show.
            if(value==Weather.Clear){if(Open) RenderSettings.fogDensity*=.5f;return;}
            bool rain=value==Weather.Rain, night=hour==Hour.Night;
            RenderSettings.fogDensity=value==Weather.Fog?.062f:Open?.014f:.024f;
            RenderSettings.fogColor=Models.Tint(night?"222E3C":value==Weather.Fog?"BCC5C6":rain?"8E9DA6":"CBD5DB");
            view.backgroundColor=RenderSettings.fogColor;
            foreach(var sun in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(sun.type==LightType.Directional && !night) sun.intensity*=value==Weather.Snow?.8f:.55f;
            if(value==Weather.Fog) return;
            fall=Models.Node(null,rain?"Rain":"Snow",Center+Vector3.up*9);
            fall.rotation=Quaternion.Euler(90,0,0);
            var drops=fall.gameObject.AddComponent<ParticleSystem>();
            var main=drops.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSpeed=rain?21:2.4f;main.startLifetime=rain?.7f:5.5f;main.startSize=rain?.016f:.075f;main.maxParticles=2400;
            var emission=drops.emission;emission.rateOverTime=rain?1300:420;
            var shape=drops.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new(34,34,1);
            var draw=drops.GetComponent<ParticleSystemRenderer>();
            draw.sharedMaterial=m.Paint(rain?"+B9CBD6":"+F4F8FA");
            // Drops right in front of the camera would otherwise cover half the screen.
            draw.maxParticleSize=rain?.05f:.012f;
            if(rain){draw.renderMode=ParticleSystemRenderMode.Stretch;draw.lengthScale=16;}
            drops.Simulate(rain?1:6);
            drops.Play();
        }
        public void CarrySky(Vector3 eye){if(fall) fall.position=eye+Vector3.up*9;}
    }
}
