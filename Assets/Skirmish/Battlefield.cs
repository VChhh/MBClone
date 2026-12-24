using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Battlefield
    {
        readonly Terrain terrain;
        readonly Models m;
        readonly Transform scenery;
        readonly System.Random rng = new(421);
        public Vector3 Center { get; }
        public const float Radius = 29;
        float bound = Radius;
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());

        public Battlefield(Terrain terrain, Models models)
        {
            this.terrain = terrain;
            m = models;
            Center = FindClearing();
            // Only the runtime instance is affected. Use its actual heightfield for collision.
            terrain.drawHeightmap = false;
            terrain.drawTreesAndFoliage = false;
            scenery = Node(null, "The pass", Vector3.zero);
            Floor();
            for (int i = 0; i < 108; i++)
            {
                float angle = Range(0, Mathf.PI * 2);
                float r = Range(49, 85);
                float h = Range(10, 32);
                Vector3 p = Center + new Vector3(Mathf.Cos(angle)*r, h*.5f-5, Mathf.Sin(angle)*r);
                m.Part(scenery, i % 2 == 0 ? "536777" : "657681", p, new(29,h,26),'c',Range(-9,9));
                if (h > 24)
                    m.Part(scenery, "D1DBD3", p + Vector3.up * (h*.365f), new(8.5f,h*.28f,7.6f),'c');
            }
            for (int i = 0; i < 290; i++)
            {
                float angle = Range(0, Mathf.PI * 2);
                float r = Range(32, 57);
                Vector3 p = Point(Mathf.Sin(angle)*r, Mathf.Cos(angle)*r);
                float h = Range(3, 11);
                if (i % 4 == 0)
                {
                    m.Part(scenery, "727B76", p, new(h*.52f,h*.55f,h*.54f),'g',Range(-25,25));
                    continue;
                }
                m.Part(scenery, Hide, p + Vector3.up*h*.19f, new(.42f,.52f*h,.42f),'r');
                for (int j = 0; j < 3; j++)
                {
                    string green = j == 0 ? "244A45" : j == 1 ? "326052" : "49775E";
                    m.Part(scenery, green, p + Vector3.up*h*(.4f+j*.21f), new(h*(.6f-j*.12f),h*.53f,h*(.6f-j*.12f)),'c');
                }
            }
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24;
                Vector3 p = Point(Mathf.Sin(a)*30.4f, Mathf.Cos(a)*30.4f);
                string team = Mathf.Cos(a) > 0 ? Raider : Guard;
                if (i % 6 == 0) Banner(p, team);
                var rail = m.Part(scenery, Wood, p + Vector3.up*.8f, new(4.2f,.13f,.13f));
                rail.rotation = Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                m.Part(scenery, Hide, p+Vector3.up*.59f,new(.22f,1.4f,.22f),'r');
            }
            for (int i = 0; i < 1250; i++)
            {
                float x = Range(-33,33), z = Range(-33,33);
                if (Mathf.Abs(x - Path(z)) < 2.4f) continue;
                float s = Range(.08f,.34f);
                var p = Point(x,z);
                m.Part(scenery, i % 3 == 0 ? "D6BF72" : "738940", p + Vector3.up*s*.4f, new(.17f,s,.13f),'c',0,Range(-35,35));
                m.Part(scenery, "899A47", p + new Vector3(.08f,s*.31f,0), new(.13f,s*.8f,.1f),'c',0,-22);
            }
            m.Batch(scenery);
        }

        Vector3 FindClearing()
        {
            var size = terrain.terrainData.size;
            var origin = terrain.transform.position;
            float best = float.PositiveInfinity;
            Vector3 chosen = origin + size*.5f;
            for (int a = 2; a <= 8; a++)
            for (int b = 2; b <= 8; b++)
            {
                var p = origin + new Vector3(size.x*a*.1f,0,size.z*b*.1f);
                float h = terrain.SampleHeight(p);
                float spread = 0;
                for (int x = -30; x <= 30; x += 6)
                for (int z = -30; z <= 30; z += 6)
                    spread = Mathf.Max(spread, Mathf.Abs(terrain.SampleHeight(p + new Vector3(x,0,z)) - h));
                if (spread >= best) continue;
                best = spread;
                chosen = p;
            }
            return Ground(chosen);
        }

        static float Path(float z) => 2.8f * Mathf.Sin(z * .17f);

        void Floor()
        {
            var vertices = new List<Vector3>();
            var colors = new[] { "95A75A", "A5AE60", "8E9E54", "AEAD63", "C7A064", "CEA96E" };
            List<int>[] faces = System.Array.ConvertAll(colors, _ => new List<int>());
            for (int z = -55; z <= 55; z++)
            for (int x = -55; x <= 55; x++)
            {
                vertices.Add(Point(x,z));
                if (x == -55 || z == -55) continue;
                int i = vertices.Count - 1;
                float noise = Mathf.PerlinNoise((x+65)*.22f,(z+65)*.22f) + Range(-.1f,.1f);
                bool path = Mathf.Abs(x - .5f - Path(z)) < 1.4f + noise;
                int c = path ? noise < .5f ? 4 : 5 : Mathf.Clamp((int)(noise * 4),0,3);
                faces[c].AddRange(new[] {i-112,i-1,i,i-112,i,i-111});
            }
            for (int i = 0; i < colors.Length; i++)
            {
                var tile = Node(scenery, "Sward", Vector3.zero);
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh = m.Mesh(vertices, faces[i]);
                tile.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m.Paint(colors[i]);
            }
        }

        void Banner(Vector3 p, string color)
        {
            m.Part(scenery, Hide, p+Vector3.up*2.9f,new(.15f,5.8f,.15f),'r');
            m.Part(scenery, Gold, p+Vector3.up*6,new(.3f,.51f,.3f),'c');
            m.Part(scenery, Gold, p+Vector3.up*5.48f,new(1.7f,.09f,.1f));
            m.Part(scenery, color, p+Vector3.up*4.3f,new(1.4f,2.32f,.16f));
            m.Part(scenery, Gold, p+Vector3.up*3.2f,new(1.41f,.1f,.17f));
            m.Part(scenery, Bone, p+Vector3.up*4.4f,new(.61f,.61f,.18f),'b',0,45);
        }

        public Vector3 Point(float x, float z) => Ground(Center + new Vector3(x,0,z));
        public Vector3 Ground(Vector3 p)
        {
            if (indoors) { p.y = floorLevel; return p; }
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        public float SpeedFactor(Vector3 position,Vector3 motion)
        {
            var next=Ground(position+motion.normalized);
            return Mathf.Clamp(1-(next.y-position.y)*.95f,.46f,1.12f);
        }

        public Vector3 Clamp(Vector3 p)
        {
            Vector3 d = p - Center;
            d.y = 0;
            return Ground(Center + Vector3.ClampMagnitude(d, bound));
        }
    }
}
