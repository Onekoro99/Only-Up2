using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GirlsFall.CandyAreaGraybox;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.Cannon.Editor
{
    // S2終盤だけの改修。大砲の検証シーン以外では動かない。
    public static class CannonStage
    {
        public const string ScenePath = "Assets/GirlsFall/CandyCannon/Scenes/CandyKingdom_CandyCannon_Test.unity", Group = "S2_Cannon_Finale";
        const string Kit = "Assets/GirlsFall/ChocolateBridgePilot_20261206/", Stage2 = "CandyKingdom_Area01_Graybox/Stage_2_クッキーの大渓谷";
        public static readonly Vector3 Finish = new Vector3(-333.5f, 77.985f, -42f), Platform = new Vector3(-333.5f, 81f, -1f), Arrival = new Vector3(-92.2f, 134.99f, -30f), Landing = new Vector3(-93f, 135f, -30f);
        const float From = -35.2f, To = -8.8f, Half = 1.8f;
        static float Height(float z) { float t = Mathf.InverseLerp(From + 1f, To - 1f, z); return Mathf.Lerp(78f, 81.01f, t * t * (3f - 2f * t)) - .45f * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2f); }
        static Vector3 Deck(float z, float side = 0f, float up = 0f) { return new Vector3(Finish.x + side, Height(z) + up, z); }

        static Scene Check() { var s = SceneManager.GetActiveScene(); if (EditorApplication.isPlaying || s.path != ScenePath) throw new Exception("大砲の検証シーンを編集モードで開いてください"); return s; }

        // 使わなくなった旧ルートを外す。ほかから参照されている物があれば中止する。
        public static string RemoveOldRoute()
        {
            Check(); var stage = GameObject.Find(Stage2).transform; var remove = new List<GameObject>();
            foreach (var n in new[] { "S2_Fork2_SAFE", "S2_Fork2_RISK", "S2_Fork3_SAFE", "S2_Fork3_RISK", "Rebuilt_Separated_Connections" }) { var t = stage.Find(n); if (t) remove.Add(t.gameObject); }
            foreach (Transform t in stage) if (t.name == "Junction_S2" && t.position.y > 80f) remove.Add(t.gameObject);
            foreach (Transform t in GameObject.Find("CandyKingdom_Area01_Graybox").transform.Find("EditorOnlyLabels")) if (t.name.Contains("S2_Fork2") || t.name.Contains("S2_Fork3")) remove.Add(t.gameObject);
            var set = new HashSet<UnityEngine.Object>(remove.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).SelectMany(t => t.GetComponents<Component>().Cast<UnityEngine.Object>().Concat(new UnityEngine.Object[] { t.gameObject })));
            var refs = new List<string>();
            foreach (var m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!m || set.Contains(m)) continue; var it = new SerializedObject(m).GetIterator();
                while (it.NextVisible(true)) if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue && set.Contains(it.objectReferenceValue)) refs.Add(m.name + "." + it.propertyPath);
            }
            if (refs.Count > 0) return "参照あり、中止: " + string.Join(", ", refs);
            Directory.CreateDirectory(CannonShots.Out); File.WriteAllLines(CannonShots.Out + "RemovedObjects.csv", new[] { "path,x,y,z,colliders,renderers" }.Concat(remove.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => AnimationUtility.CalculateTransformPath(t, null) + "," + t.position.x.ToString("F1") + "," + t.position.y.ToString("F1") + "," + t.position.z.ToString("F1") + "," + t.GetComponents<Collider>().Length + "," + t.GetComponents<Renderer>().Length)));
            int count = set.OfType<GameObject>().Count(), colliders = set.OfType<Collider>().Count(); foreach (var g in remove) UnityEngine.Object.DestroyImmediate(g);
            return "外したまとまり " + remove.Count + " / オブジェクト " + count + " / 当たり判定 " + colliders;
        }

        static void Land(Transform parent, string model, Vector3 at, int stage)
        {
            var g = CannonAssets.Place(model, parent, at); g.AddComponent<GrayboxStageSurface>().stage = stage; g.AddComponent<MeshCollider>().sharedMesh = g.GetComponentInChildren<MeshFilter>().sharedMesh;
            CannonAssets.Place(model + "_Trim", parent, at); foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }
        static readonly List<GameObject> parts = new List<GameObject>();
        static void Part(string name, Vector3 p, Quaternion q, Vector3 s, string material = null)
        {
            var g = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "Prefabs/" + name + ".prefab")); g.transform.SetPositionAndRotation(p, q); g.transform.localScale = s;
            if (material != null) { var m = AssetDatabase.LoadAssetAtPath<Material>(Kit + "Materials/" + material + ".mat"); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray(); } parts.Add(g);
        }
        static void Rope(Vector3 a, Vector3 b, float thick) { Part("BraidedRope", a, Quaternion.LookRotation(b - a), new Vector3(thick, thick, (b - a).magnitude)); }

        static void Bridge(Transform parent)
        {
            // 歩く面は1枚のなめらかな当たり判定にする。
            var v = new List<Vector3>(); var tr = new List<int>(); int n = 40;
            for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(From, To, i / (float)n); v.Add(Deck(z, -Half)); v.Add(Deck(z, Half)); v.Add(Deck(z, -Half, -.5f)); v.Add(Deck(z, Half, -.5f)); }
            Action<int, int, int, int> quad = (a, b, c, d) => tr.AddRange(new[] { a, b, c, a, c, d });
            for (int i = 0; i < n; i++) { int a = i * 4, b = a + 4; quad(a, b, b + 1, a + 1); quad(a + 2, a + 3, b + 3, b + 2); quad(a, a + 2, b + 2, b); quad(a + 1, b + 1, b + 3, a + 3); }
            var walk = new Mesh { name = "ShortBridge_Walk" }; walk.SetVertices(v); walk.SetTriangles(tr, 0); walk.RecalculateNormals(); walk.RecalculateBounds(); walk = Store(walk);
            var deck = new GameObject("ShortBridge_WalkCollider"); deck.transform.SetParent(parent, false); deck.AddComponent<MeshCollider>().sharedMesh = walk; deck.AddComponent<GrayboxStageSurface>().stage = 2;

            float length = To - From; int slabs = Mathf.RoundToInt(length / 1.2f); float step = length / slabs;
            for (int i = 0; i < slabs; i++) { float z = From + step * (i + .5f); var d = Deck(z + .3f) - Deck(z - .3f); Part("DeckSlab", Deck(z, 0, .005f), Quaternion.LookRotation(d), new Vector3(1f, .6f, step / .985f * d.magnitude / .6f), i % 5 == 2 ? "CB_Dark" : i % 5 == 4 ? "CB_Cream" : null); }
            float[] major = { -33.2f, -22f, -10.8f };
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (Half + .42f);
                foreach (var z in major) { Part("MajorPost", Deck(z, x, -.05f), Quaternion.identity, Vector3.one); Part("ConnectionShoe", Deck(z, x, -.05f), Quaternion.identity, Vector3.one * 1.5f); Part("CandyLantern", Deck(z, x - side * .1f, 2.7f) + Vector3.forward * .55f, Quaternion.identity, Vector3.one); }
                for (int m = 0; m < 2; m++) for (int k = 0; k < 4; k++)
                {
                    float a = Mathf.Lerp(major[m], major[m + 1], k / 4f), b = Mathf.Lerp(major[m], major[m + 1], (k + 1) / 4f); Func<float, float> dip = t => 3.45f - 1.35f * Mathf.Sin(Mathf.PI * t);
                    Rope(Deck(a, x, dip(k / 4f)), Deck(b, x, dip((k + 1) / 4f)), 1.1f); Rope(Deck(a, x, 1.05f), Deck(b, x, 1.05f), .7f); if (k > 0) Part("MinorPost", Deck(a, x, -.03f), Quaternion.identity, Vector3.one);
                }
            }
            foreach (var z in new[] { major[0], major[2] })
            {   // 入口と出口の門
                Part("DeckSlab", Deck(z, 0, 4.35f), Quaternion.identity, new Vector3(5.2f / 3.62f, .8f, .8f)); Part("HeartCandy", Deck(z, 0, 4.85f), Quaternion.identity, Vector3.one * 1.3f);
                foreach (int s in new[] { -1, 1 }) Part("WhippedCream", Deck(z, s * 1.25f, 4.33f), Quaternion.identity, Vector3.one * .8f);
            }
            // 材質ごとに1つへまとめる。
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var g in parts) { var mesh = g.GetComponent<MeshFilter>().sharedMesh; var ms = g.GetComponent<MeshRenderer>().sharedMaterials; for (int i = 0; i < mesh.subMeshCount; i++) { if (!groups.ContainsKey(ms[i])) groups[ms[i]] = new List<CombineInstance>(); groups[ms[i]].Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = g.transform.localToWorldMatrix }); } }
            foreach (var pair in groups)
            {
                var mesh = new Mesh { name = "ShortBridge_" + pair.Key.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(pair.Value.ToArray(), true, true); mesh = Store(mesh);
                var g = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = pair.Key; g.isStatic = true;
            }
            foreach (var g in parts) UnityEngine.Object.DestroyImmediate(g); parts.Clear();
        }
        static Mesh Store(Mesh m) { Directory.CreateDirectory(CannonAssets.Root + "Generated"); string p = CannonAssets.Root + "Generated/" + m.name + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }

        public static string Build()
        {
            var scene = Check(); var stage = GameObject.Find(Stage2).transform; var old = stage.Find(Group); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(Group).transform; root.SetParent(stage, false); if (root.position != Vector3.zero || root.lossyScale != Vector3.one) throw new Exception("親の位置が原点ではありません");
            Land(root, "Mesa_Finish", Finish, 2); Land(root, "Mesa_Cannon", Platform, 2); Land(root, "Island_Arrival", Arrival, 3); Bridge(root);
            // 島から正規入口（ENTRY）までの渡り板。入口から出る3本の道には重ねない。
            var pass = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "Prefabs/DeckSlab.prefab")); pass.name = "Arrival_To_Entry"; pass.transform.SetParent(root, false); pass.transform.position = new Vector3(-83.8f, 135f, -30f); pass.transform.rotation = Quaternion.Euler(0, 90, 0); pass.transform.localScale = new Vector3(1.9f / 3.62f, .6f, 5.4f / .985f);
            pass.AddComponent<BoxCollider>(); pass.AddComponent<GrayboxStageSurface>().stage = 3;
            var ring = CannonAssets.Place("Candy_Ring", root, Platform + Vector3.up * .22f); ring.transform.localRotation = Quaternion.Euler(0, 180, 0) * ring.transform.localRotation; ring.AddComponent<MeshCollider>().sharedMesh = ring.GetComponentInChildren<MeshFilter>().sharedMesh; ring.AddComponent<GrayboxStageSurface>().stage = 2;
            var target = new GameObject("Cannon_LandingPoint").transform; target.SetParent(root, false); target.position = Landing;
            var c = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CannonAssets.Root + "Prefabs/FixedCandyCannon.prefab")); c.name = "S2_FixedCandyCannon"; c.transform.SetParent(root, false); c.transform.position = Platform + new Vector3(.5f, 0, 1f);
            c.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Landing - c.transform.position, Vector3.up)); var f = c.GetComponent<FixedCandyCannon>(); f.Target = target; f.AlignBarrel();
            // 星形クッキーの飾り。歩く道の外側に置く。
            Action<Vector3, float, float> star = (p, yaw, s) => { var g = CannonAssets.Place("Star_Cookie", root, p); g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-68, 0, 0) * g.transform.localRotation; g.transform.localScale *= s; var col = g.AddComponent<MeshCollider>(); col.sharedMesh = g.GetComponentInChildren<MeshFilter>().sharedMesh; col.convex = true; };
            star(Finish + new Vector3(-6.2f, .75f, 1.5f), 100, 1.1f); star(Finish + new Vector3(-4.8f, .6f, -4.2f), 50, .85f); star(Finish + new Vector3(3.6f, .55f, 5.4f), 215, .8f); star(Arrival + new Vector3(-4.6f, .65f, 3.4f), 125, .9f); star(Arrival + new Vector3(-4.8f, .5f, -3.2f), 60, .7f);
            EditorSceneManager.MarkSceneDirty(scene); Physics.SyncTransforms(); return "ok";
        }
        // 飛翔の軌道が何にも当たらずに着地点へ届くかを調べる。
        public static string Clearance()
        {
            var f = UnityEngine.Object.FindFirstObjectByType<FixedCandyCannon>(); float time; var v = f.Solve(out time); var list = new List<Vector3>(); RaycastHit hit; var player = UnityEngine.Object.FindFirstObjectByType<OnlyUpPrototype.PrototypePlayerMotor>().transform;
            bool any = CannonTrajectory.Trace(list, f.Muzzle.position, v, f.Flight.Gravity, time + 1f, f.transform, player, out hit); var end = list[list.Count - 1];
            return "発射口 " + f.Muzzle.position.ToString("F1") + " 速さ " + v.magnitude.ToString("F1") + "m/s 時間 " + time.ToString("F2") + "秒 最高点 " + list.Max(p => p.y).ToString("F1") + "m / 最初に当たる物 " + (any ? hit.collider.name + " 着地点とのずれ " + Vector3.Distance(end, f.Target.position).ToString("F2") + "m" : "なし");
        }
    }
}
