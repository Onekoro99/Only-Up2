using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.Workshop.Editor
{
    // B2お菓子工房だけを組み立てる。検証用シーン以外では動かない。
    public static partial class WorkshopBuild
    {
        public const string Folder = "Assets/GirlsFall/S1_B2_Workshop";
        public const string ScenePath = Folder + "/Scenes/CandyKingdom_S1_B2_Workshop_Test.unity";
        public const string MeshPath = Folder + "/Meshes/WorkshopMeshes.asset";
        const string SourceScene = "Assets/GirlsFall/S1_B2_CakeAtrium/Scenes/CandyKingdom_S1_B2_CakeAtrium_Test.unity";
        const string RootName = "S1_B2_Workshop";
        static Transform root, solid, visual;

        public static string CreateScene()
        {
            if (File.Exists(ScenePath)) return "exists";
            if (SceneManager.GetActiveScene().isDirty) return "save first";
            AssetDatabase.CopyAsset(SourceScene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
            return SceneManager.GetActiveScene().path;
        }

        static void CheckScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath)
                throw new System.Exception("検証用シーンを開き、再生を止めてから実行してください。");
        }

        // 旧通路と旧ケーキ塔を、当たり判定ごと取り除く（最初の1回だけ）。
        public static string RemoveOld()
        {
            CheckScene();
            var log = new List<string>(); var remove = new HashSet<GameObject>();
            var area = new Bounds(); area.SetMinMax(new Vector3(-276f, 10f, -282f), new Vector3(-212f, 43f, -222f));
            var tower = GameObject.Find("MysteryTower_Exploration_V2").transform;
            var skin = GameObject.Find("S1_CentralHall_SweetSkin").transform;
            string[] names = { "J1 inspection gallery", "M5 cool-down eave", "Recessed cream eave", "Narrow opposite awning (1)" };
            foreach (var t in tower.GetComponentsInChildren<Transform>(true))
            {
                bool off = !t.gameObject.activeSelf && t.parent.gameObject.activeInHierarchy;
                var c = t.GetComponent<Collider>();
                if (off && Touches(t, area)) remove.Add(t.gameObject);
                else if (c && t.gameObject.activeInHierarchy && area.Contains(c.bounds.center) && (names.Contains(t.name) || (t.name == "Wafer landing" && c.bounds.center.x < -230f) || (t.name.StartsWith("Descending eave") && c.bounds.center.x < -213f)))
                    remove.Add(t.gameObject);
            }
            var boxes = remove.Select(g => g.GetComponent<Renderer>()).Where(r => r && r.gameObject.activeInHierarchy).Select(r => r.bounds).ToList();
            foreach (Transform t in skin.GetComponentsInChildren<Transform>(true))
            {
                if (t == skin) continue; var r = t.GetComponent<Renderer>();
                if (!t.gameObject.activeSelf && Touches(t, area)) remove.Add(t.gameObject);
                else if (r && t.gameObject.activeInHierarchy && !t.name.Contains("Roof") && !t.name.Contains("WallIcing") && boxes.Any(b => (b.center - r.bounds.center).magnitude < .25f)) remove.Add(t.gameObject);
                else if (r && t.name == "Hall_WallIcingBand" && r.bounds.max.x < -266f && r.bounds.min.y > 34f && r.bounds.min.z > -243f) remove.Add(t.gameObject);
            }
            foreach (var g in remove)
            {
                if (!g) continue; log.Add((g.activeSelf ? "使用中 " : "無効済 ") + g.name);
                if (PrefabUtility.IsPartOfPrefabInstance(g) && !PrefabUtility.IsOutermostPrefabInstanceRoot(g)) g.SetActive(false); else Object.DestroyImmediate(g);
            }
            // 直した外の坂だけは引き継ぐ。
            var old = GameObject.Find("S1_B2_CakeAtrium");
            if (old)
            {
                var keep = new GameObject("S1_B2_WestApproach"); EditorUtility.CopySerialized(old.GetComponent("GrayboxStageSurface"), keep.AddComponent(old.GetComponent("GrayboxStageSurface").GetType()));
                foreach (var t in old.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("WestApproach")).ToList()) t.SetParent(keep.transform, true);
                log.Add("旧ルート一式 " + old.GetComponentsInChildren<Collider>(true).Length + "個の当たり判定"); Object.DestroyImmediate(old);
            }
            File.WriteAllLines("Captures/S1_B2_Workshop/removed.txt", log);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return "removed " + log.Count;
        }
        // B3の道にある、ずれて重なった板を取り除く（最初の1回だけ）。
        public static string RemoveB3Boards()
        {
            var tower = GameObject.Find("MysteryTower_Exploration_V2").transform.Find("Route geometry");
            return RemoveBoards(new[] { "Hidden_Maintenance/Icing backed service passage", "Hidden_Maintenance/Shaft maintenance shelves", "High_Difficulty/High awning folds to WE", "M5_To_Cooling_To_Upper_Window/Upper roof crossbeam", "M5_To_Cooling_To_Upper_Window/Descending eave and wafer crossbeam" }.Select(p => tower.Find(p)));
        }
        // B3の室内階段の、角度が違って重なった板を取り除く（最初の1回だけ）。
        public static string RemoveB3Stairs()
        {
            var b3 = GameObject.Find("MysteryTower_Exploration_V2").transform.Find("B3_Cooling_Workshop");
            return RemoveBoards(new[] { "Cooling chamber interior stairs", "North roof lip", "Cooling receiving bay" }.Select(p => b3.Find(p)));
        }
        // バルコニーと東の受け皿をつなぐ、斜めに重なった板を取り除く（最初の1回だけ）。
        public static string RemoveEastBoards()
        {
            var tower = GameObject.Find("MysteryTower_Exploration_V2").transform;
            return RemoveBoards(new[] { "Route geometry/Retained_receiver_reconnection/R1 receiver return", "Route geometry/Retained_receiver_reconnection/Receiver west end extension", "B3_Cooling_Workshop/R1 north balcony" }.Select(p => tower.Find(p)));
        }
        static string RemoveBoards(IEnumerable<Transform> groups)
        {
            CheckScene(); var log = new List<string>(); var bounds = new List<Bounds>();
            foreach (var g in groups.ToArray())
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) { bounds.Add(c.bounds); log.Add("B3の板 " + c.name); Object.DestroyImmediate(c.gameObject); }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.name.StartsWith("ExistingRoof_IcingTop") && !r.name.StartsWith("Hall_Upper roof crossbeam") && !r.name.StartsWith("Hall_Descending")) continue;
                if (!bounds.Any(b => Mathf.Abs(b.max.y - r.bounds.max.y) < .05f && Mathf.Abs(b.center.x - r.bounds.center.x) < .1f && Mathf.Abs(b.center.z - r.bounds.center.z) < .1f)) continue;
                log.Add("板の飾り " + r.name); if (PrefabUtility.IsPartOfPrefabInstance(r.gameObject)) r.enabled = false; else Object.DestroyImmediate(r.gameObject);
            }
            File.AppendAllLines("Captures/S1_B2_Workshop/removed.txt", log); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); return "removed " + log.Count;
        }
        static bool Touches(Transform t, Bounds area)
        {
            var c = t.GetComponentsInChildren<Renderer>(true); return c.Any(r => area.Contains(r.transform.position));
        }

        public static string Build()
        {
            CheckScene();
            var before = GameObject.Find(RootName); if (before) Object.DestroyImmediate(before);
            if (File.Exists(MeshPath)) AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(new Mesh { name = "WorkshopMeshes" }, MeshPath);
            Materials();
            root = new GameObject(RootName).transform;
            var source = GameObject.Find("S1_B2_WestApproach").GetComponent("GrayboxStageSurface");
            EditorUtility.CopySerialized(source, root.gameObject.AddComponent(source.GetType()));
            solid = Group("01_Collision", root); visual = Group("02_Visual", root);
            var pads = Group("Footholds", solid);
            foreach (var p in WorkshopPlan.Pads) { PadCollider(p, pads); PadSkin(p); }
            foreach (var w in WorkshopPlan.Slopes)
            {
                var d = w.b - w.a; var q = Quaternion.LookRotation(d); var mid = (w.a + w.b) / 2; var up = q * Vector3.up; float len = d.magnitude;
                Solid(w.id, mid - up * w.th / 2, new Vector3(w.width, w.th, len), pads, q);
                new Skin().Box(mid - up * .14f, new Vector3(w.width, .28f, len), "Wafer", .01f, q).Box(mid - up * .38f, new Vector3(w.width - .14f, .22f, len), "Chocolate", .01f, q).Emit(w.id, visual);
            }
            Walls(); Structure(); Props(); Gimmicks();
            // 開発用の文字は壁を透けて見えるので、工房の周りだけ表示を止める。
            var near = new Bounds(new Vector3(-243f, 35f, -254f), new Vector3(110f, 90f, 110f));
            foreach (var text in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)) { var r = text.GetComponent<Renderer>(); if (r.enabled && near.Contains(r.bounds.center)) { r.enabled = false; Debug.Log("文字を非表示: " + text.name); } }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            int tris = visual.GetComponentsInChildren<MeshFilter>().Sum(f => { int n = 0; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) n += (int)f.sharedMesh.GetIndexCount(i) / 3; return n; });
            return "pads=" + WorkshopPlan.Pads.Count + " colliders=" + root.GetComponentsInChildren<Collider>().Length + " renderers=" + root.GetComponentsInChildren<Renderer>().Length + " tris=" + tris;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
        }
        static BoxCollider Solid(string name, Vector3 center, Vector3 size, Transform parent = null, Quaternion? q = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent ? parent : solid, false); g.transform.position = center; g.transform.rotation = q ?? Quaternion.identity;
            var c = g.AddComponent<BoxCollider>(); c.size = size; return c;
        }
        static void SolidDisc(string name, Vector3 top, float r, float th, Transform parent = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent ? parent : solid, false);
            g.transform.position = top - Vector3.up * th / 2f; g.transform.localScale = new Vector3(r, th, r);
            var m = g.AddComponent<MeshCollider>(); m.sharedMesh = DiscMesh(); m.convex = true;
        }
        static Mesh DiscMesh()
        {
            string path = Folder + "/Meshes/DiscCollider32.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m) return m;
            var v = new List<Vector3>(); var t = new List<int>(); const int n = 32;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v.Add(new Vector3(Mathf.Cos(a), -.5f, Mathf.Sin(a))); v.Add(new Vector3(Mathf.Cos(a), .5f, Mathf.Sin(a))); }
            v.Add(new Vector3(0, -.5f, 0)); v.Add(new Vector3(0, .5f, 0));
            for (int i = 0; i < n; i++) { int a = i * 2, b = (i + 1) % n * 2; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b, n * 2, a, b, n * 2 + 1, b + 1, a + 1 }); }
            m = new Mesh { name = "DiscCollider32" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); AssetDatabase.CreateAsset(m, path); return m;
        }
        static void PadCollider(Pad p, Transform parent)
        {
            if (p.Disc) SolidDisc(p.id, p.Center, p.r, p.th, parent);
            else Solid(p.id, p.Center - Vector3.up * p.th / 2f, new Vector3(p.x1 - p.x0, p.th, p.z1 - p.z0), parent);
        }

        // 壁を窓の形に組み直す。外形・位置・厚みは元の壁と同じ。
        static void Walls()
        {
            var g = Group("Walls", solid); var tower = GameObject.Find("MysteryTower_Exploration_V2").transform;
            foreach (var t in tower.GetComponentsInChildren<Transform>(true))
            {
                bool west = t.name == "Right pier" && t.position.x < -265f && Mathf.Abs(t.position.z + 247.2f) < .5f;
                if (west || t.name == "North yard service door first pier" || t.name == "North yard service door header") t.gameObject.SetActive(false);
            }
            Wall(g, "West_South", -266.25f, -265.75f, 0, 35, -265.4f, -239.7f);
            Wall(g, "West_BelowWindowB", -266.25f, -265.75f, 0, 32.2f, -239.7f, -235.7f);
            Wall(g, "West_North", -266.25f, -265.75f, 0, 35, -235.7f, -229f);
            Wall(g, "North_West", -266f, -260f, 0, 43, -229.25f, -228.75f);
            Wall(g, "North_BelowWindowA_1", -260f, -258.6f, 0, 28.5f, -229.25f, -228.75f);
            Wall(g, "North_BelowWindowA_2", -258.6f, -256f, 4.3f, 28.5f, -229.25f, -228.75f);
            Wall(g, "North_AboveWindowA", -260f, -256f, 33f, 43, -229.25f, -228.75f);
            Wall(g, "North_BesideWindowA", -256f, -253.4f, 4.3f, 43, -229.25f, -228.75f);
            var s = new Skin();
            Frame(s, new Vector3(-258f, 28.5f, -229f), 4f, 4.5f, false); Frame(s, new Vector3(-266f, 32.2f, -237.7f), 4f, 2.8f, true);
            s.Model(Kit3 + "StripedAwning.prefab", new Vector3(-258f, 33.3f, -228.7f), Quaternion.Euler(0, 180, 0), null, 1.7f);
            s.Model(Kit3 + "StripedAwning.prefab", new Vector3(-266.3f, 35.2f, -237.7f), Quaternion.Euler(0, 90, 0), null, 1.6f);
            s.Emit("WindowFrames", visual);
        }
        static void Wall(Transform g, string name, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var c = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); var size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            Solid(name, c, size, g);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name; go.transform.SetParent(visual, false); go.transform.position = c;
            // 隣の壁と模様がつながるよう、世界座標で模様を貼る。
            var m = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh); var v = m.vertices; var n = m.normals; var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = Vector3.Scale(v[i], size); var w = v[i] + c;
                uv[i] = (Mathf.Abs(n[i].x) > .5f ? new Vector2(w.z, w.y) : Mathf.Abs(n[i].y) > .5f ? new Vector2(w.x, w.z) : new Vector2(w.x, w.y)) * .35f;
            }
            m.vertices = v; m.uv = uv; m.RecalculateBounds(); m.name = "Wall_" + name; AssetDatabase.AddObjectToAsset(m, MeshPath);
            go.GetComponent<MeshFilter>().sharedMesh = m; go.GetComponent<MeshRenderer>().sharedMaterial = Skin.Mat("Wafer");
        }
        static void Frame(Skin s, Vector3 sill, float width, float height, bool west)
        {
            var side = west ? Vector3.forward : Vector3.right;
            System.Func<float, float, float, Vector3> size = (w, h, d) => west ? new Vector3(d, h, w) : new Vector3(w, h, d);
            foreach (float k in new[] { -1f, 1f }) s.Box(sill + side * k * (width / 2 + .12f) + Vector3.up * height / 2, size(.3f, height + .1f, .8f), "Cream", .1f);
            s.Box(sill + Vector3.up * (height + .14f), size(width + .8f, .34f, .85f), "Cream", .12f);
        }
    }
}
