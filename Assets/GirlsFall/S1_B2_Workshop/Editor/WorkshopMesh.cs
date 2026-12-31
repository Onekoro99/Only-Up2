using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.Workshop.Editor
{
    // 部品を集めて、1つの足場につき1つのメッシュへまとめる。
    public sealed class Skin
    {
        const float Uv = .35f; // 既存の壁と同じ模様の密度（1mあたり）
        readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
        readonly List<Mesh> temporary = new List<Mesh>();

        public static Material Mat(string key)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/S1_SweetArchitecture/Materials/GF_" + key + ".mat");
            if (!m) m = AssetDatabase.LoadAssetAtPath<Material>(WorkshopBuild.Folder + "/Materials/WS_" + key + ".mat");
            if (!m) throw new System.Exception("Material missing: " + key);
            return m;
        }
        void Add(Mesh mesh, int sub, Matrix4x4 matrix, Material mat)
        {
            List<CombineInstance> list;
            if (!parts.TryGetValue(mat, out list)) parts[mat] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = matrix });
        }
        public Skin Box(Vector3 center, Vector3 size, string mat, float bevel = .05f, Quaternion? q = null)
        {
            var m = RoundedBox(size, bevel); temporary.Add(m);
            Add(m, 0, Matrix4x4.TRS(center, q ?? Quaternion.identity, Vector3.one), Mat(mat));
            return this;
        }
        // 断面(半径,高さ)を回して作る形。
        public Skin Lathe(Vector3 basePoint, Vector2[] profile, string mat, int sides = 32, Quaternion? q = null)
        {
            var m = LatheMesh(profile, sides); temporary.Add(m);
            Add(m, 0, Matrix4x4.TRS(basePoint, q ?? Quaternion.identity, Vector3.one), Mat(mat));
            return this;
        }
        public Skin Disc(Vector3 topCenter, float r, float th, string mat, float bevel = .08f, int sides = 32)
        {
            bevel = Mathf.Min(bevel, th * .45f);
            return Lathe(topCenter - Vector3.up * th, new[] { new Vector2(0, 0), new Vector2(r - bevel, 0), new Vector2(r, bevel), new Vector2(r, th - bevel), new Vector2(r - bevel, th), new Vector2(0, th) }, mat, sides);
        }
        public Skin Rod(Vector3 a, Vector3 b, float r, string mat, int sides = 8)
        {
            float h = Vector3.Distance(a, b);
            return Lathe(a, new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, h), new Vector2(0, h) }, mat, sides, Quaternion.FromToRotation(Vector3.up, (b - a).normalized));
        }
        // 既存のPrefabや制作したモデルを取り込む。sizeを渡すと外形をその寸法へ合わせる。
        public Skin Model(string path, Vector3 position, Quaternion rotation, Vector3? size = null, float scale = 1f, string only = null)
        {
            string child = null; int hash = path.IndexOf('#'); if (hash >= 0) { child = path.Substring(hash + 1); path = path.Substring(0, hash); }
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset && child != null) { var t = asset.transform.Find(child); asset = t ? t.gameObject : null; }
            if (!asset) throw new System.Exception("Model missing: " + path + "#" + child);
            var inverse = child != null ? Matrix4x4.identity : asset.transform.worldToLocalMatrix;
            var s = Vector3.one * scale; var pivot = Vector3.zero;
            if (size.HasValue)
            {
                var b = new Bounds(); bool first = true;
                foreach (var f in asset.GetComponentsInChildren<MeshFilter>())
                {
                    var mb = f.sharedMesh.bounds; var mm = inverse * f.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                    {
                        var c = mm.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                        if (first) { b = new Bounds(c, Vector3.zero); first = false; } else b.Encapsulate(c);
                    }
                }
                s = new Vector3(size.Value.x / b.size.x, size.Value.y / b.size.y, size.Value.z / b.size.z);
                pivot = new Vector3(b.center.x, b.min.y, b.center.z);
            }
            var world = Matrix4x4.TRS(position, rotation, s) * Matrix4x4.Translate(-pivot) * inverse;
            foreach (var f in asset.GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); if (!r) continue;
                for (int i = 0; i < f.sharedMesh.subMeshCount; i++)
                    Add(f.sharedMesh, i, world * f.transform.localToWorldMatrix, Pick(only, r.sharedMaterials[Mathf.Min(i, r.sharedMaterials.Length - 1)]));
            }
            return this;
        }
        static Material Pick(string only, Material m)
        {
            if (only != null) return Mat(only);
            return m.name.StartsWith("K_") ? Mat(m.name.Substring(2)) : m;
        }
        public GameObject Emit(string name, Transform parent)
        {
            if (parts.Count == 0) return null;
            var mats = new List<Material>(); var subs = new List<CombineInstance>();
            foreach (var pair in parts)
            {
                var one = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                one.CombineMeshes(pair.Value.ToArray(), true, true); temporary.Add(one);
                mats.Add(pair.Key); subs.Add(new CombineInstance { mesh = one, transform = Matrix4x4.identity });
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(subs.ToArray(), false, false); mesh.RecalculateBounds();
            // 原点を部品の中心へ寄せる。
            var origin = mesh.bounds.center; var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i] -= origin;
            mesh.vertices = v; mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            AssetDatabase.AddObjectToAsset(mesh, WorkshopBuild.MeshPath);
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
            foreach (var t in temporary) Object.DestroyImmediate(t);
            temporary.Clear(); parts.Clear();
            return go;
        }

        static Mesh RoundedBox(Vector3 size, float r)
        {
            var h = size / 2f; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .95f);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int axis = 0; axis < 3; axis++) for (int sign = -1; sign <= 1; sign += 2)
            {
                int a = (axis + 1) % 3, b = (axis + 2) % 3;
                var ga = Lines(h[a], r); var gb = Lines(h[b], r); int start = v.Count;
                for (int j = 0; j < gb.Length; j++) for (int i = 0; i < ga.Length; i++)
                {
                    var p = Vector3.zero; p[axis] = h[axis] * sign; p[a] = ga[i]; p[b] = gb[j];
                    var inner = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                    var normal = (p - inner).normalized;
                    v.Add(inner + normal * r); n.Add(normal);
                    float u = p[a], w = p[b]; if (axis == 0) { u = p.z; w = p.y; } else if (axis == 1) { u = p.x; w = p.z; }
                    uv.Add(new Vector2(u, w) * Uv);
                }
                for (int j = 0; j < gb.Length - 1; j++) for (int i = 0; i < ga.Length - 1; i++)
                {
                    int q = start + j * ga.Length + i, w = ga.Length;
                    if (sign > 0) t.AddRange(new[] { q, q + 1, q + w, q + 1, q + w + 1, q + w });
                    else t.AddRange(new[] { q, q + w, q + 1, q + 1, q + w, q + w + 1 });
                }
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); return mesh;
        }
        static float[] Lines(float h, float r) { return new[] { -h, -h + r, h - r, h }; }

        static Mesh LatheMesh(Vector2[] p, int sides)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < p.Length - 1; k++)
            {
                var d = (p[k + 1] - p[k]).normalized; if (d.sqrMagnitude < .1f) continue;
                int s = v.Count; bool flat = Mathf.Abs(d.y) < .3f;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    for (int e = 0; e < 2; e++)
                    {
                        var q = p[k + e]; v.Add(o * q.x + Vector3.up * q.y); n.Add(o * d.y - Vector3.up * d.x);
                        uv.Add(flat ? new Vector2(o.x * q.x, o.z * q.x) * Uv : new Vector2(a * Mathf.Max(p[k].x, p[k + 1].x), q.y) * Uv);
                    }
                }
                for (int i = 0; i < sides; i++) { int q = s + i * 2; t.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 }); }
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); return mesh;
        }
    }
}
