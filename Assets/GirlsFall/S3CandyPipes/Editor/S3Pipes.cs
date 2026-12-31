using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GirlsFall.CandyAreaGraybox;
using GirlsFall.Cannon.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.S3Pipes.Editor
{
    [Serializable] public class PipePiece { public string m, o; public float[] p, f, u, s; public int b, w, pl; }
    [Serializable] public class PipePoint { public float x, y, z; public string t; public Vector3 At { get { return new Vector3(x, y, z); } } }
    [Serializable] public class PipePath { public int[] a, b; public string t, k; public int band; public PipePoint[] p; public string Name { get { return string.Join(",", a.Select(i => i.ToString()).ToArray()) + "→" + string.Join(",", b.Select(i => i.ToString()).ToArray()); } } }
    [Serializable] public class PipeNode { public int[] n; public string kind; public float x, y, z; public Vector3 At { get { return new Vector3(x, y, z); } } }
    [Serializable] public class PipeLayout { public PipePiece[] pieces; public PipePath[] paths; public PipeNode[] nodes; }

    // S3キャンディ立体迷宮の部品作成と配置。S3の検証シーン以外では動かない。
    public static class S3Pipes
    {
        public const string Root = "Assets/GirlsFall/S3CandyPipes/", ScenePath = Root + "Scenes/CandyKingdom_S3CandyPipes_Test.unity", Group = "S3_CandyPipes", Stage3 = "Stage_3_チョコレート山脈";
        static readonly string[] Shared = { "CN_Cream", "CN_Pink", "CN_White", "CN_Choco", "CN_Dark", "CN_Cookie", "CN_Wafer", "CN_Gold", "CN_Cherry" };
        public static PipeLayout Layout() { return JsonUtility.FromJson<PipeLayout>(File.ReadAllText(Root + "Design/Layout.json")); }
        static GameObject Model(string n) { return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + n + ".fbx"); }
        static Mesh MeshOf(string n) { return Model(n).GetComponentInChildren<MeshFilter>().sharedMesh; }
        static Scene Check() { var s = SceneManager.GetActiveScene(); if (EditorApplication.isPlaying || s.path != ScenePath) throw new Exception("S3の検証シーンを編集モードで開いてください"); return s; }

        public static string Assets()
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(Root + "Textures/S3_CandyStripe.png"); ti.maxTextureSize = 512; ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.SaveAndReimport();
            Directory.CreateDirectory(Root + "Materials"); Directory.CreateDirectory(Root + "Prefabs"); string mp = Root + "Materials/S3_CandyPipe.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "S3_CandyPipe" }; AssetDatabase.CreateAsset(mat, mp); }
            mat.enableInstancing = true; mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/S3_CandyStripe.png")); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", .5f); mat.SetFloat("_Metallic", 0); EditorUtility.SetDirty(mat);
            var names = new List<string>();
            foreach (var path in Directory.GetFiles(Root + "Models", "*.fbx"))
            {
                var im = (ModelImporter)AssetImporter.GetAtPath(path.Replace('\\', '/')); im.importAnimation = false; im.animationType = ModelImporterAnimationType.None; im.importCameras = im.importLights = false; im.isReadable = true;
                im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "S3_Pipe"), mat); foreach (var n in Shared) im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), CannonAssets.Mat(n)); im.SaveAndReimport(); names.Add(Path.GetFileNameWithoutExtension(path));
            }
            foreach (var n in names.Where(n => !n.StartsWith("Col_"))) Prefab(n); AssetDatabase.SaveAssets(); return "部品 " + names.Count;
        }
        // 見た目と当たり判定を1つのPrefabにする。
        static void Prefab(string n)
        {
            var g = new GameObject(n); var v = (GameObject)PrefabUtility.InstantiatePrefab(Model(n)); v.name = "Visual"; v.transform.SetParent(g.transform, false);
            Action<string, Vector3, Quaternion, Vector3> col = (mesh, p, q, s) => { var c = new GameObject("Collider"); c.transform.SetParent(g.transform, false); c.transform.localPosition = p; c.transform.localRotation = q; c.transform.localScale = s; var mc = c.AddComponent<MeshCollider>(); mc.sharedMesh = MeshOf(mesh); mc.convex = !mesh.StartsWith("Col_J") && !mesh.StartsWith("Col_Cl") && mesh.StartsWith("Col_"); };
            var up = Quaternion.Euler(-90, 0, 0);
            if (n.StartsWith("Walk_")) col("Col_Walk", Vector3.zero, Quaternion.identity, new Vector3(1, 1, int.Parse(n.Substring(5))));
            else if (n.StartsWith("Round_")) col("Col_Round", Vector3.zero, Quaternion.identity, new Vector3(1, 1, int.Parse(n.Substring(6))));
            else if (n == "WalkBend" || n.StartsWith("RoundBend") || n.StartsWith("Ramp") || n.StartsWith("Hump")) col(n, Vector3.zero, Quaternion.identity, Vector3.one);
            else if (n == "Stair_Climb") col("Col_Climb", Vector3.zero, Quaternion.identity, Vector3.one);
            else if (n == "Stair_Jump") col("Col_Jump", Vector3.zero, Quaternion.identity, Vector3.one);
            else if (n == "Cookie") col("Col_Round", Vector3.down * .9f, up, new Vector3(2.6f, 2.6f, .9f));
            else if (n == "StepCookie") col("Col_Round", Vector3.down * .6f, up, new Vector3(1, 1, .6f));
            else if (n == "Hub") col("Col_Round", Vector3.down * 2.3f, up, new Vector3(1.92f, 1.92f, 2.3f));
            else if (n == "Base") col("Col_Round", Vector3.down * 2.4f, up, new Vector3(2.3f, 2.3f, 2.4f));
            else if (n == "Platform_6" || n == "Platform_9") { float w = n == "Platform_6" ? 6 : 9; var b = g.AddComponent<BoxCollider>(); b.center = Vector3.down * .6f; b.size = new Vector3(w, 1.2f, w); }
            PrefabUtility.SaveAsPrefabAsset(g, Root + "Prefabs/" + n + ".prefab"); UnityEngine.Object.DestroyImmediate(g);
        }

        // 大砲の検証シーンを写して、旧迷宮だけを外す。元のシーンは変えない。
        public static string MakeScene()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) return "未保存の変更があるため中止"; if (File.Exists(ScenePath)) return "作成済み";
            Directory.CreateDirectory(Root + "Scenes"); AssetDatabase.Refresh(); if (!AssetDatabase.CopyAsset(CannonStage.ScenePath, ScenePath)) return "コピー失敗"; var scene = EditorSceneManager.OpenScene(ScenePath);
            var old = GameObject.Find("CandyKingdom_Area01_Graybox").transform.Find(Stage3 + "/S3_CandyLabyrinth_V2"); int n = old.GetComponentsInChildren<Transform>(true).Length, c = old.GetComponentsInChildren<Collider>(true).Length;
            Directory.CreateDirectory("Captures/S3CandyPipes"); File.WriteAllLines("Captures/S3CandyPipes/RemovedObjects.csv", new[] { "path,colliders,renderers" }.Concat(old.GetComponentsInChildren<Transform>(true).Select(t => AnimationUtility.CalculateTransformPath(t, null) + "," + t.GetComponents<Collider>().Length + "," + t.GetComponents<Renderer>().Length)));
            UnityEngine.Object.DestroyImmediate(old.gameObject); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return "外した旧迷宮: オブジェクト " + n + " / 当たり判定 " + c;
        }

        // 高度帯maxBandまでを組み立てる（0=135〜155m、3=全体）。
        public static GameObject Assemble(int maxBand, Transform parent, string name)
        {
            var L = Layout(); var root = new GameObject(name); root.transform.SetParent(parent, false); var bands = new Dictionary<int, Transform>(); string[] titles = { "Band1_135-155m_導入", "Band2_155-175m_立体交差", "Band3_175-200m_迷宮", "Band4_200-225m_最終" };
            var prefabs = new Dictionary<string, GameObject>(); var groups = new Dictionary<string, Transform>();
            foreach (var q in L.pieces)
            {
                if (q.b > maxBand || (q.pl == 1 && maxBand > 0) || (q.pl == 2 && maxBand == 0)) continue;
                if (!bands.ContainsKey(q.b)) { var b = new GameObject(titles[q.b]).transform; b.SetParent(root.transform, false); bands[q.b] = b; }
                string key = q.b + q.o; if (!groups.ContainsKey(key)) { var h = new GameObject(q.o.Replace("(", "").Replace(")", "").Replace("'", "").Replace(" ", "")).transform; h.SetParent(bands[q.b], false); groups[key] = h; }
                if (!prefabs.ContainsKey(q.m)) prefabs[q.m] = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + q.m + ".prefab"); if (!prefabs[q.m]) throw new Exception("部品がない " + q.m);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[q.m]); var t = g.transform; t.SetParent(groups[key], false); t.position = new Vector3(q.p[0], q.p[1], q.p[2]); t.rotation = Quaternion.LookRotation(new Vector3(q.f[0], q.f[1], q.f[2]), new Vector3(q.u[0], q.u[1], q.u[2])); t.localScale = new Vector3(q.s[0], q.s[1], q.s[2]);
            }
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true; root.AddComponent<GrayboxStageSurface>().stage = 3; Physics.SyncTransforms(); return root;
        }
        public static string BuildPilot() { return Build(0); }
        public static string BuildAll() { return Build(3); }
        static string Build(int maxBand)
        {
            var scene = Check(); var stage = GameObject.Find("CandyKingdom_Area01_Graybox").transform.Find(Stage3); var old = stage.Find(Group); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var g = Assemble(maxBand, stage, Group); ColumnView(g); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return Stats(g);
        }
        // 柱・アーチ・飾りの杖を専用レイヤーに移し、カメラの壁から外して、間に入った時だけ半透明にする。
        public const string ColumnLayer = "S3Column";
        public static bool IsColumn(string group) { return group.Contains("col") || group.Contains("arch") || group.Contains("cane"); }
        static int Layer()
        {
            int n = LayerMask.NameToLayer(ColumnLayer); if (n >= 0) return n; var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var list = tags.FindProperty("layers");
            for (int i = 8; i < 32; i++) if (string.IsNullOrEmpty(list.GetArrayElementAtIndex(i).stringValue)) { list.GetArrayElementAtIndex(i).stringValue = ColumnLayer; tags.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); return i; }
            throw new Exception("空いているレイヤーがない");
        }
        static Material ClearOf(Material m)
        {
            string folder = Root + "Materials/Clear"; Directory.CreateDirectory(folder); string path = folder + "/" + m.name + "_Clear.mat"; var c = AssetDatabase.LoadAssetAtPath<Material>(path); if (!c) { c = new Material(m); AssetDatabase.CreateAsset(c, path); } else c.CopyPropertiesFromMaterial(m);
            c.name = m.name + "_Clear"; c.SetFloat("_Surface", 1); c.SetFloat("_Blend", 0); c.SetFloat("_SrcBlend", 5); c.SetFloat("_DstBlend", 10); c.SetFloat("_SrcBlendAlpha", 1); c.SetFloat("_DstBlendAlpha", 10); c.SetFloat("_ZWrite", 1); c.SetFloat("_ZWriteControl", 1);
            c.SetOverrideTag("RenderType", "Transparent"); c.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); c.renderQueue = 3000; EditorUtility.SetDirty(c); return c;
        }
        static void ColumnView(GameObject g)
        {
            int layer = Layer(); var parts = g.GetComponentsInChildren<Collider>().Where(c => IsColumn(c.transform.parent.parent.name) && c.transform.parent.name.StartsWith("Round")).ToArray(); foreach (var c in parts) c.gameObject.layer = layer;
            var mats = parts.Select(c => c.transform.parent.parent).Distinct().SelectMany(t => t.GetComponentsInChildren<Renderer>()).SelectMany(r => r.sharedMaterials).Distinct().ToArray(); var clear = mats.Select(m => ClearOf(m)).ToArray(); AssetDatabase.SaveAssets();
            var orbit = UnityEngine.Object.FindFirstObjectByType<OnlyUpPrototype.ThirdPersonOrbitCamera>(); var so = new SerializedObject(orbit); var mask = so.FindProperty("collisionMask"); mask.intValue &= ~(1 << layer); so.ApplyModifiedPropertiesWithoutUndo();
            var fade = g.GetComponent<CandyColumnFade>(); if (!fade) fade = g.AddComponent<CandyColumnFade>(); var f = new SerializedObject(fade); f.FindProperty("orbit").objectReferenceValue = orbit; f.FindProperty("player").objectReferenceValue = so.FindProperty("target").objectReferenceValue; f.FindProperty("columnLayers").intValue = 1 << layer;
            foreach (var set in new[] { new { n = "normalMaterials", m = mats }, new { n = "clearMaterials", m = clear } }) { var list = f.FindProperty(set.n); list.arraySize = set.m.Length; for (int i = 0; i < set.m.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = set.m[i]; }
            f.ApplyModifiedPropertiesWithoutUndo();
        }
        // 組み立て済みの迷宮に、柱のカメラ対策だけを加える。
        public static string AddColumnView()
        {
            var scene = Check(); var g = GameObject.Find(Group); ColumnView(g); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); int layer = Layer();
            return "レイヤー " + layer + " / 対象の当たり判定 " + g.GetComponentsInChildren<Collider>().Count(c => c.gameObject.layer == layer) + "\n" + Stats(g);
        }
        // 迷宮の当たり判定と、ほかのステージの当たり判定が重なっている所を並べる。
        public static string Overlaps()
        {
            Physics.SyncTransforms(); var root = GameObject.Find(Group).transform; var found = new SortedDictionary<string, float>();
            foreach (var c in root.GetComponentsInChildren<Collider>()) foreach (var o in Physics.OverlapBox(c.bounds.center, c.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (o.transform.IsChildOf(root)) continue; Vector3 d; float depth = 0; bool hit; var mc = o as MeshCollider; var mine = c as MeshCollider;
                if ((mc && !mc.convex) && (mine && !mine.convex)) hit = true; else hit = Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, o, o.transform.position, o.transform.rotation, out d, out depth);
                if (hit) { string k = c.transform.parent.parent.name + "/" + c.transform.parent.name + " × " + AnimationUtility.CalculateTransformPath(o.transform, null); float was; found.TryGetValue(k, out was); found[k] = Mathf.Max(was, depth); }
            }
            return "他ステージとの重なり " + found.Count + "\n" + string.Join("\n", found.Select(f => "  " + f.Key + " 深さ " + f.Value.ToString("F2")).ToArray());
        }
        public static string Stats(GameObject g)
        {
            long tri = 0; foreach (var f in g.GetComponentsInChildren<MeshFilter>()) tri += f.sharedMesh.triangles.Length / 3; var r = g.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var q in r) b.Encapsulate(q.bounds);
            return "表示物 " + r.Length + " / 三角形 " + tri + " / 当たり判定 " + g.GetComponentsInChildren<Collider>().Length + " / 材質 " + r.SelectMany(q => q.sharedMaterials).Distinct().Count() + " / 範囲 " + b.min.ToString("F0") + "〜" + b.max.ToString("F0");
        }
    }
}
