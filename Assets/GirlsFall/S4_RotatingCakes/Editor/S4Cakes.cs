using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GirlsFall.CandyAreaGraybox;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.RotatingCakes.Editor
{
    [Serializable] public class CakeNode { public string id, kind, flavor; public float x, y, z, radius, angle, thickness, period, phase, yaw; public int dir; public Vector3 Top { get { return new Vector3(x, y, z); } } }
    [Serializable] public class CakeLink { public string a, b, route; public bool dash; }
    [Serializable] public class CakeLayout { public CakeNode[] nodes; public CakeLink[] links; public CakeNode Get(string id) { return nodes.First(n => n.id == id); } }

    // S4回転ケーキ群の組み立て。検証シーン以外では動かない。
    public static class S4Cakes
    {
        public const string Root = "Assets/GirlsFall/S4_RotatingCakes/", ScenePath = Root + "Scenes/CandyKingdom_S4_RotatingCakes_Test.unity", Group = "S4_RotatingCakes", Old = "S4_A2_Playable_Static", LinkGroup = "S4_S5_Link";
        public const float Thick = 1.3f, RestLong = 6f, RestShort = 5f, MallowTurn = 135f;
        static readonly string[] Replaced = { "SAFE_00_01", "SAFE_00_02", "SAFE_00_03", "SAFE_00_04", "SAFE_00_05", "SAFE_00_06", "SAFE_01_01", "SAFE_01_02", "SAFE_01_03", "SAFE_01_04", "SAFE_01_05", "SAFE_01_06", "Sign_S4 | MACARON ISLANDS" };
        public static CakeLayout Layout() { return JsonUtility.FromJson<CakeLayout>(File.ReadAllText(Root + "Design/Layout.json")); }

        public static string ModelName(CakeNode n) { return n.kind == "round" ? "Macaron" : n.kind == "slice" ? "Slice_" + n.flavor + "_" + n.angle.ToString("0.#").Replace('.', '_') : n.kind == "end" ? "Wafer_End" : "Wafer_Rest_" + n.id; }
        // Blenderの部品を取り込む設定。全部品で材質1つ・512pxのテクスチャ1枚を共有する。
        public static string Import()
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(Root + "Textures/S4_CakeAtlas.png"); ti.maxTextureSize = 512; ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.SaveAndReimport();
            string mp = Root + "Materials/S4_Cake.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/S4_CakeAtlas.png")); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", .28f); mat.SetFloat("_Metallic", 0); mat.enableInstancing = true; EditorUtility.SetDirty(mat); int n = 0;
            foreach (var path in Directory.GetFiles(Root + "Models", "*.fbx")) { var im = (ModelImporter)AssetImporter.GetAtPath(path.Replace('\\', '/')); im.importAnimation = false; im.isReadable = true; im.animationType = ModelImporterAnimationType.None; im.importCameras = im.importLights = false; im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "S4_Cake"), mat); im.SaveAndReimport(); n++; }
            AssetDatabase.SaveAssets(); return "部品 " + n;
        }
        [MenuItem("Tools/Girls Fall/S4 Rotating Cakes/制作用/設計データから組み直す", false, 100)]
        static void BuildMenu() { if (EditorUtility.DisplayDialog("設計データから組み直す", "Inspectorで調整した回転床の値は、設計データの値に戻ります。残したい場合は、先に「Inspectorの調整を設計データへ保存」を実行してください。", "組み直す", "やめる")) Debug.Log("[S4 Cakes] " + Build()); }
        [MenuItem("Tools/Girls Fall/S4 Rotating Cakes/制作用/Inspectorの調整を設計データへ保存", false, 101)]
        static void KeepMenu() { Debug.Log("[S4 Cakes] " + Keep()); }
        [MenuItem("Tools/Girls Fall/S4 Rotating Cakes/制作用/干渉を調べる", false, 102)]
        static void OverlapMenu() { Debug.Log("[S4 Cakes] " + Overlaps(120)); }
        // Sceneで調整した位置・回転・形を設計データへ書き戻す。検証と組み直しは設計データを使う。
        public static string Keep()
        {
            if (EditorApplication.isPlaying) return "再生中は保存できません。停止してから実行してください。"; var root = GameObject.Find(Group); if (!root) return "回転床が見つかりません"; var L = Layout(); int n = 0;
            foreach (var f in root.GetComponentsInChildren<RotatingCakeFloor>()) { var q = L.nodes.FirstOrDefault(k => "S4_" + k.id == f.FloorId); if (q == null) continue; var p = f.transform.position; q.x = p.x; q.y = p.y; q.z = p.z; q.radius = f.Radius; q.angle = f.SliceAngle; q.thickness = f.Thickness; q.period = f.Period; q.phase = f.StartAngle; q.dir = f.Sign; n++; }
            File.WriteAllText(Root + "Design/Layout.json", JsonUtility.ToJson(L, true)); AssetDatabase.Refresh(); return "設計データへ保存 " + n + "床";
        }
        // 全部の床を時間をかけて回し、床同士と周囲の物へのめり込みを調べる。終わると元の向きへ戻す。
        public static string Overlaps(float seconds)
        {
            var field = UnityEngine.Object.FindFirstObjectByType<RotatingCakeField>(); var floors = field.GetComponentsInChildren<RotatingCakeFloor>(); var cols = field.GetComponentsInChildren<Collider>(); double was = EditorApplication.isPlaying ? field.Clock : field.StartClock; var found = new Dictionary<string, float>();
            var near = cols.Select(c => { var f = c.GetComponent<RotatingCakeFloor>(); var b = c.bounds; if (f) b = new Bounds(c.transform.position + Vector3.down * f.Thickness / 2, new Vector3(f.Radius * 2, f.Thickness, f.Radius * 2)); return Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(o => !cols.Contains(o) && !(o is CharacterController)).ToArray(); }).ToArray();
            try
            {
                for (float t = 0; t < seconds; t += .1f)
                {
                    foreach (var f in floors) f.Apply(t); Physics.SyncTransforms();
                    for (int i = 0; i < cols.Length; i++) foreach (var o in cols.Skip(i + 1).Concat(near[i])) { var m = o as MeshCollider; if (m && !m.convex) { found[cols[i].name + "×" + o.name + "（範囲が重なる・目視確認）"] = 0; continue; } Vector3 d; float e; if (cols[i].bounds.Intersects(o.bounds) && Physics.ComputePenetration(cols[i], cols[i].transform.position, cols[i].transform.rotation, o, o.transform.position, o.transform.rotation, out d, out e) && e > .01f) { string key = cols[i].name + "×" + o.name; float old; found.TryGetValue(key, out old); found[key] = Mathf.Max(old, e); } }
                }
            }
            finally { foreach (var f in floors) f.Apply(was); Physics.SyncTransforms(); }
            return "干渉 " + (found.Count == 0 ? "なし" : string.Join("、", found.Select(q => q.Key + " " + q.Value.ToString("F2") + "m").ToArray()));
        }
        public static string Build()
        {
            var scene = SceneManager.GetActiveScene(); if (EditorApplication.isPlaying || scene.path != ScenePath) throw new Exception("S4回転ケーキの検証シーンを編集モードで開いてください");
            foreach (var name in new[] { Group, LinkGroup }) { var was = scene.GetRootGameObjects().FirstOrDefault(r => r.name == name); if (was) UnityEngine.Object.DestroyImmediate(was); }
            var L = Layout(); var old = GameObject.Find(Old).transform; foreach (var s in Replaced) old.Find(s).gameObject.SetActive(false);
            MoveMallows(old, L.Get("E").Top);
            var root = new GameObject(Group); root.AddComponent<GrayboxStageSurface>().stage = 4; var field = root.AddComponent<RotatingCakeField>();
            foreach (var n in L.nodes)
            {
                bool turning = n.kind == "slice" || n.kind == "round"; var g = new GameObject((n.kind == "round" ? "00_" : n.kind == "slice" ? n.id[0] == 'A' ? "10_安定_" : n.id[0] == 'B' ? "20_標準_" : "30_高難度_" : n.kind == "rest" ? "40_休憩床_" : "50_終点_") + n.id);
                g.transform.SetParent(root.transform, false); g.transform.position = n.Top; var v = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + ModelName(n) + ".fbx")); v.name = "Visual"; v.transform.SetParent(g.transform, false);
                if (!turning) { g.transform.rotation = Quaternion.Euler(0, n.yaw, 0); var c = g.AddComponent<BoxCollider>(); c.center = Vector3.down * Thick / 2; c.size = new Vector3(RestShort, Thick, RestLong); foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true; continue; }
                g.AddComponent<MeshCollider>().convex = true; var b = g.AddComponent<Rigidbody>(); b.isKinematic = true; b.useGravity = false; var f = g.AddComponent<RotatingCakeFloor>(); var so = new SerializedObject(f); var mf = v.GetComponentInChildren<MeshFilter>(); var size = mf.sharedMesh.bounds;
                so.FindProperty("floorId").stringValue = "S4_" + n.id; so.FindProperty("period").floatValue = n.period; so.FindProperty("direction").intValue = n.dir; so.FindProperty("startAngle").floatValue = n.phase; so.FindProperty("radius").floatValue = n.radius; so.FindProperty("sliceAngle").floatValue = Mathf.Min(120, n.angle); so.FindProperty("thickness").floatValue = n.thickness; so.FindProperty("fullCircle").boolValue = n.kind == "round";
                so.FindProperty("visual").objectReferenceValue = mf; so.FindProperty("sourceMesh").objectReferenceValue = mf.sharedMesh; so.FindProperty("sourceRadius").floatValue = n.kind == "round" ? 4.2f : 3.9f; so.FindProperty("sourceAngle").floatValue = n.angle; so.FindProperty("sourceThickness").floatValue = Thick; so.ApplyModifiedPropertiesWithoutUndo(); f.RebuildShape(); f.Apply(0);
            }
            string link = BuildLink(old); Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            return Stats(root) + " / " + link;
        }
        // 寄り道のマシュマロ群を、終点の島を中心に回して回転床の範囲から離す。設計値から毎回計算し直す。
        static void MoveMallows(Transform old, Vector3 center)
        {
            var plan = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Assets/GirlsFall/S4_A2_Graybox_20261227/Plan.json"));
            foreach (var n in plan["nodes"].Where(n => ((string)n["id"]).StartsWith("MALLOW_")))
            {
                var t = old.Find((string)n["id"]); var p = new Vector3((float)n["top"][0], (float)n["top"][1], (float)n["top"][2]); var q = center + Quaternion.Euler(0, MallowTurn, 0) * (p - new Vector3(111, p.y, -135)); t.position = new Vector3(q.x, t.position.y, q.z);
            }
        }
        // S4の合流地点から、現在のS5入口（90,305,-15）まで。既存のグミPrefabと既存マカロンのメッシュだけを使う。
        static string BuildLink(Transform old)
        {
            var root = new GameObject(LinkGroup); root.AddComponent<GrayboxStageSurface>().stage = 4; var src = old.Find("SAFE_06_14"); var mesh = src.GetComponent<MeshFilter>().sharedMesh; int count = 0;
            Action<string, Vector3, float, int> disc = (name, p, w, color) => { var g = new GameObject(name); g.transform.SetParent(root.transform, false); g.transform.position = p; g.transform.localScale = new Vector3(w, 1, w); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/S4_A2_Graybox_20261227/Materials/Macaron_" + color + ".mat"); g.AddComponent<MeshCollider>().sharedMesh = mesh; g.isStatic = true; count++; };
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/GummyBouncePrototype_20261129/Prefabs/GummyBear_Rainbow.prefab"); float[] xs = { 94, 95.5f, 94, 92, 91, 91.5f }; Vector3 at = new Vector3(94, 274, -76); float first = 4.1f;
            for (int i = 0; i < 5; i++)
            {
                var gum = new Vector3(xs[i], at.y + (i == 0 ? 0 : .6f), at.z + (i == 0 ? first : 3.6f)); var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab); g.transform.SetParent(root.transform, false); g.name = "LINK_GUMMY_" + (i + 1); g.transform.position = gum; Physics.SyncTransforms();
                var top = g.GetComponentsInChildren<Collider>().OrderByDescending(c => c.bounds.max.y).First().bounds; g.transform.position += gum - new Vector3(top.center.x, top.max.y, top.center.z);
                at = new Vector3(xs[i + 1], gum.y + 5f, gum.z + 3.5f); disc("LINK_CATCH_" + (i + 1), at, 3.2f, i % 4);
            }
            var end = new Vector3(90, 305, -16f); int steps = Mathf.CeilToInt((end.z - at.z) / 4.4f); for (int i = 1; i < steps; i++) disc("LINK_STEP_" + i, Vector3.Lerp(at, end, (float)i / steps) + Vector3.right * Mathf.Sin(i * 1.6f) * .8f, i % 2 == 0 ? 3.4f : 3f, i % 4);
            return "S5接続 グミ5・受け皿と足場" + count;
        }
        public static string Stats(GameObject g)
        {
            var r = g.GetComponentsInChildren<Renderer>(); long tri = g.GetComponentsInChildren<MeshFilter>().Sum(f => (long)f.sharedMesh.triangles.Length / 3);
            return "回転床 " + g.GetComponentsInChildren<RotatingCakeFloor>().Length + " / 表示物 " + r.Length + " / 三角形 " + tri + " / 当たり判定 " + g.GetComponentsInChildren<Collider>().Length + " / 材質 " + r.SelectMany(q => q.sharedMaterials).Distinct().Count();
        }
    }
}
