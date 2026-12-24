using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Hour { Noon, Dawn, Dusk }

    // Regional ground colors and time of day. The scene reload between battles restores the defaults.
    public sealed partial class Battlefield
    {
        static readonly string[] Meadow={
            "95A75A","A5AE60","8E9E54","AEAD63","C7A064","CEA96E","D6BF72","738940","899A47","244A45","326052","49775E"};
        static readonly string[] Dust={
            "B39A6B","BDA475","A88F62","C2AB7C","9C8768","A79273","C9B27A","8C8250","9A8E58","3F4F3F","55624A","6F7550"};
        static readonly string[] Autumn={
            "A9A04E","B8A654","9C9548","C0A858","B58F5C","BF9A68","D9A84E","9A7A34","B08A3C","6B4A2A","A85F2C","C98438"};

        public void SetClimate(Region region,Hour hour)
        {
            var palette=region switch {Region.Quarry=>Dust,Region.Orchard=>Autumn,_=>null};
            if(palette!=null)
            {
                var swap=new Dictionary<Material,Material>();
                for(int i=0;i<Meadow.Length;i++) swap[m.Paint(Meadow[i])]=m.Paint(palette[i]);
                foreach(var r in scenery.GetComponentsInChildren<Renderer>())
                    if(swap.TryGetValue(r.sharedMaterial,out var paint)) r.sharedMaterial=paint;
            }
            if(hour==Hour.Noon) return;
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
    }
}
