using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Briarwatch
{
    // Scene-owned geometry and materials. All procedural resources die with the battle.
    public sealed class Models : IDisposable
    {
        public const string Ink = "20343D", Steel = "859DA5", Gold = "FFBE54", Bone = "EDE1BF",
            Guard = "168C95", Raider = "C24436", Hide = "643D2C", Wood = "9C6139";
        readonly Dictionary<string, Material> materials = new();
        readonly List<Object> assets = new();
        readonly Shader lit, unlit;
        readonly Mesh box, round, cone, gem;

        public Models(Shader lit, Shader unlit)
        {
            this.lit = lit;
            this.unlit = unlit;
            box = Prism(4, 1, .707107f);
            round = Prism(10, .92f);
            cone = Prism(8, .03f);
            gem = Prism(7, .44f);
        }

        public static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        public Material Paint(string hex)
        {
            if (materials.TryGetValue(hex, out var material)) return material;
            bool bright = hex[0] == '+';
            material = new Material(bright ? unlit : lit) { name = hex, color = Tint(hex.TrimStart('+')) };
            if (!bright) material.SetFloat("_Smoothness", .12f);
            materials[hex] = material;
            assets.Add(material);
            return material;
        }

        Mesh Prism(int sides, float top, float radius = .5f)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 Ring(int i)
            {
                float a = (i + .5f) * (2 * Mathf.PI / sides);
                return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius;
            }
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
            Vector3 up = Vector3.up * .5f;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i), b = Ring(i + 1);
                Vector3 c = a * top + up, d = b * top + up;
                Face(a - up, b - up, c);
                Face(b - up, d, c);
                Face(up, c, d);
                Face(-up, b - up, a - up);
            }
            return Mesh(vertices, triangles);
        }

        public Mesh Mesh(List<Vector3> vertices, List<int> indices)
        {
            var mesh = new Mesh { name = "Briarwatch geometry", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            assets.Add(mesh);
            return mesh;
        }

        public static Transform Node(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        public Transform Part(Transform parent, string color, Vector3 at, Vector3 size,
            char shape = 'b', float tilt = 0, float roll = 0)
        {
            var t = Node(parent, color, at);
            t.localScale = size;
            t.localRotation = Quaternion.Euler(tilt, 0, roll);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = Form(shape);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return t;
        }

        // Bake non-animated parts by color, in local space, to keep the tree line inexpensive.
        public void Batch(Transform root)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var key = filter.GetComponent<Renderer>().sharedMaterial;
                if (!groups.TryGetValue(key, out var batch)) groups[key] = batch = new();
                batch.Add(new CombineInstance {
                    mesh = filter.sharedMesh, transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix
                });
            }
            foreach (Transform child in root)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
            foreach (var pair in groups)
            {
                var mesh = new Mesh { name = "Scenery", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray());
                assets.Add(mesh);
                var go = Node(root, pair.Key.name, Vector3.zero).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
            }
        }

        Mesh Form(char shape) => shape switch { 'r' => round, 'g' => gem, 'c' => cone, _ => box };
        // Scenery that never moves, collected by color without an object for every part.
        public sealed class Heap
        {
            readonly Models m;
            readonly Dictionary<Material, List<CombineInstance>> groups = new();
            public Heap(Models m) => this.m = m;
            public void Part(string color, Vector3 at, Vector3 size, char shape = 'b', float tilt = 0, float roll = 0) =>
                Part(color, at, size, shape, Quaternion.Euler(tilt,0,roll));
            public void Part(string color, Vector3 at, Vector3 size, char shape, Quaternion turn)
            {
                var paint = m.Paint(color);
                if (!groups.TryGetValue(paint, out var list)) groups[paint] = list = new();
                list.Add(new CombineInstance { mesh = m.Form(shape), transform = Matrix4x4.TRS(at,turn,size) });
            }
            public void Raise(Transform root)
            {
                foreach (var pair in groups)
                {
                    var mesh = new Mesh { name = "Scenery", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(pair.Value.ToArray());
                    m.assets.Add(mesh);
                    var go = Node(root, pair.Key.name, Vector3.zero).gameObject;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
                }
                groups.Clear();
            }
        }

        public void Dispose()
        {
            foreach (var asset in assets) Object.Destroy(asset);
            assets.Clear();
        }
    }
}
