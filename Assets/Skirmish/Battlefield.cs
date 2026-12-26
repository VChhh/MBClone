using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Battlefield
    {
        readonly Terrain terrain;
        readonly Models m;
        Transform scenery;
        System.Random rng = new(421);
        public Vector3 Center { get; }
        // Walled yards, duels and towns. Battles in the open get more room. See Country.cs.
        public const float Yard = 29;
        float bound = Yard;
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());

        public Battlefield(Terrain terrain, Models models)
        {
            this.terrain = terrain;
            m = models;
            Center = FindClearing();
            // Only the runtime instance is affected. Use its actual heightfield for collision.
            terrain.drawHeightmap = false;
            terrain.drawTreesAndFoliage = false;
            Dress();
        }

        // Ground, mountains, a tree line, a fence and grass around whatever shape the field has.
        void Dress()
        {
            scenery = Node(null, "The pass", Vector3.zero);
            Floor();
            var heap = new Heap(m);
            float grown = bound / Yard;
            for (int i = 0; i < 108; i++)
            {
                var (edge, way) = Edge(Range(0,1));
                float h = Range(10, 32) * Mathf.Sqrt(grown), wide = Mathf.Sqrt(grown);
                var at = edge + way * Range(20, 56);
                Vector3 p = Center + new Vector3(at.x, h*.5f-5, at.y);
                heap.Part(i % 2 == 0 ? "536777" : "657681", p, new(29*wide,h,26*wide),'c',Range(-9,9));
                if (h > 24)
                    heap.Part("D1DBD3", p + Vector3.up * (h*.365f), new(8.5f*wide,h*.28f,7.6f*wide),'c');
            }
            int trees = Mathf.RoundToInt(290 * Mathf.Lerp(1, Girth / (2*Mathf.PI*Yard), .7f));
            for (int i = 0; i < trees; i++)
            {
                var (edge, way) = Edge(Range(0,1));
                var at = edge + way * Range(3, 28);
                Vector3 p = Point(at.x, at.y);
                float h = Range(3, 11);
                if (i % 4 == 0)
                {
                    heap.Part("727B76", p, new(h*.52f,h*.55f,h*.54f),'g',Range(-25,25));
                    continue;
                }
                heap.Part(Hide, p + Vector3.up*h*.19f, new(.42f,.52f*h,.42f),'r');
                for (int j = 0; j < 3; j++)
                {
                    string green = j == 0 ? "244A45" : j == 1 ? "326052" : "49775E";
                    heap.Part(green, p + Vector3.up*h*(.4f+j*.21f), new(h*(.6f-j*.12f),h*.53f,h*(.6f-j*.12f)),'c');
                }
            }
            int posts = Mathf.RoundToInt(Girth / 3.8f / 6) * 6;
            for (int i = 0; i < posts; i++)
            {
                var (edge, way) = Edge((float)i / posts);
                var at = edge + way * 1.4f;
                Vector3 p = Point(at.x, at.y);
                if (i % 6 == 0) Banner(heap, p, at.y > 0 ? Raider : Guard);
                heap.Part(Wood, p + Vector3.up*.8f, new(4.2f,.13f,.13f),'b',Quaternion.LookRotation(new Vector3(way.x,0,way.y)));
                heap.Part(Hide, p+Vector3.up*.59f,new(.22f,1.4f,.22f),'r');
            }
            float wild = bound + 4;
            int grass = Mathf.Min(3200, Mathf.RoundToInt(1250 * grown * (1 + apron/(2*bound))));
            for (int i = 0; i < grass; i++)
            {
                float x = Range(-wild,wild), z = Range(-wild-apron,wild);
                if (Mathf.Abs(x - Path(z)) < 2.4f) continue;
                float s = Range(.08f,.34f);
                var p = Point(x,z);
                heap.Part(i % 3 == 0 ? "D6BF72" : "738940", p + Vector3.up*s*.4f, new(.17f,s,.13f),'c',0,Range(-35,35));
                heap.Part("899A47", p + new Vector3(.08f,s*.31f,0), new(.13f,s*.8f,.1f),'c',0,-22);
            }
            heap.Raise(scenery);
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
            int step = bound > Yard ? 2 : 1, side = Mathf.CeilToInt((bound+26)/step), south = Mathf.CeilToInt((bound+26+apron)/step), row = 2*side+1;
            for (int j = -south; j <= side; j++)
            for (int k = -side; k <= side; k++)
            {
                float x = k*step, z = j*step;
                vertices.Add(Point(x,z));
                if (k == -side || j == -south) continue;
                int i = vertices.Count - 1;
                float noise = Mathf.PerlinNoise((x+365)*.22f,(z+365)*.22f) + Range(-.1f,.1f);
                bool path = Mathf.Abs(x - .5f*step - Path(z)) < 1.4f + noise;
                int c = path ? noise < .5f ? 4 : 5 : Mathf.Clamp((int)(noise * 4),0,3);
                faces[c].AddRange(new[] {i-row-1,i-1,i,i-row-1,i,i-row});
            }
            for (int i = 0; i < colors.Length; i++)
            {
                var tile = Node(scenery, "Sward", Vector3.zero);
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh = m.Mesh(vertices, faces[i]);
                tile.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m.Paint(colors[i]);
            }
        }

        static void Banner(Heap heap, Vector3 p, string color)
        {
            heap.Part(Hide, p+Vector3.up*2.9f,new(.15f,5.8f,.15f),'r');
            heap.Part(Gold, p+Vector3.up*6,new(.3f,.51f,.3f),'c');
            heap.Part(Gold, p+Vector3.up*5.48f,new(1.7f,.09f,.1f));
            heap.Part(color, p+Vector3.up*4.3f,new(1.4f,2.32f,.16f));
            heap.Part(Gold, p+Vector3.up*3.2f,new(1.41f,.1f,.17f));
            heap.Part(Bone, p+Vector3.up*4.4f,new(.61f,.61f,.18f),'b',0,45);
        }

        public Vector3 Point(float x, float z) => Ground(Center + new Vector3(x,0,z));
        public Vector3 Ground(Vector3 p)
        {
            if (indoors || streetFight) { p.y = floorLevel; return p; }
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
            var d = p - Center;
            d.y = 0;
            if(streetFight)return Point(Mathf.Clamp(d.x,-8.6f,8.6f),Mathf.Clamp(d.z,-14.6f,14.6f));
            // South of a wall the field goes on in a straight line.
            var axis = new Vector3(0, 0, Mathf.Clamp(d.z, -apron, 0));
            return Ground(Center + axis + Vector3.ClampMagnitude(d - axis, bound));
        }
    }
}
