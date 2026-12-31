using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GirlsFall.MapLayout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.MapLayout.Editor
{
    // S5・S6の配置改修シーンを、改修前のシーンの複製から作り直す。S1〜S4と元のシーンには書き込まない。
    // S5・S6は6区間（通路＋分岐）で、形・高さ・段の間隔を保ったまま始点を軸に水平回転する。S5-3の長い通路だけは曲がり方もS3側へ寄せる。
    public static class S5S6Layout
    {
        public const string Source = "Assets/GirlsFall/S4_RotatingCakes/Scenes/CandyKingdom_S4_RotatingCakes_Test.unity";
        public const string ScenePath = "Assets/GirlsFall/S5S6_Layout/Scenes/CandyKingdom_S5S6_Layout_Test.unity";
        const string MeshFolder = "Assets/GirlsFall/S5S6_Layout/Meshes/";
        public static readonly Vector3[] Joint = { new Vector3(90, 305, -15), new Vector3(80, 336.7f, 60), new Vector3(320, 368, 240), new Vector3(-20, 400, 230), new Vector3(-225, 426.7f, 190), new Vector3(-200, 453.3f, 365), new Vector3(-120, 480, 330) };
        public static readonly float[] Yaw = { 184.4f, -183.95f, 145.53f, -5.37f, -55f, -538.64f };
        const float Bend = 140f, BendFrom = .05f, BendTo = .95f; // S5-3の通路を弦の北側へ寄せる最大距離（m）と、曲げる範囲（通路の割合）
        static readonly float[] Mid = { 86, 12, 0, 281, 211, 1, 160, 338, 2, 170, 344, 2, 26, 231, 2, -188, 197, 3, -205, 328, 4, -154, 345, 5 };

        public static Vector3[] NewJoint()
        {
            var p = new Vector3[7]; p[0] = Joint[0];
            for (int i = 0; i < 6; i++) { Vector3 d = Quaternion.Euler(0, Yaw[i], 0) * Flat(Joint[i + 1] - Joint[i]); p[i + 1] = new Vector3(p[i].x + d.x, Joint[i + 1].y, p[i].z + d.z); }
            return p;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (6 * x - 15) + 10); }

        struct Pose { public Vector3 before, after; public float yaw; public Vector3 Move(Vector3 p) { return after + Quaternion.Euler(0, yaw, 0) * (p - before); } }

        static int Segment(Transform t)
        {
            var m = Regex.Match(t.name, "S([56])_Fork([123])"); if (m.Success) return (int.Parse(m.Groups[1].Value) - 5) * 3 + int.Parse(m.Groups[2].Value) - 1;
            if (t.name == "Recovery_To_S5" || t.name == "FallReceiver_S5") return 2;
            if (t.name.StartsWith("Castle") || t.name == "Area1_Goal") return 5;
            for (int i = 0; i < 7; i++) if (Vector3.Distance(Flat(t.position), Flat(Joint[i])) < 1) return Mathf.Max(0, i - 1);
            for (int i = 0; i < Mid.Length; i += 3) if (Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(Mid[i], Mid[i + 1])) < 3) return (int)Mid[i + 2];
            throw new Exception("所属する区間が分からない: " + t.name + t.position);
        }

        static int Scenery(Vector3 p) { return p.z < 70 ? 0 : p.x > 0 ? 1 : p.y > 440 && p.x > -120 ? 5 : 4; }

        static Vector3[] Centers(Vector3[] v) { var c = new Vector3[v.Length / 4]; for (int i = 0; i < c.Length; i++) c[i] = (v[i * 4] + v[i * 4 + 1]) / 2; return c; }
        static float Heading(Vector3[] c, int i) { Vector3 d = c[Mathf.Min(c.Length - 1, i + 1)] - c[Mathf.Max(0, i - 1)]; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        // 通路の断面（4頂点）ごとに、曲げる前後の位置と向きの対応を返す。
        static Pose[] Bent(Vector3[] rigid, Vector3[] bent)
        {
            var p = new Pose[rigid.Length]; for (int i = 0; i < p.Length; i++) p[i] = new Pose { before = rigid[i], after = bent[i], yaw = Mathf.DeltaAngle(Heading(rigid, i), Heading(bent, i)) }; return p;
        }

        static void Reshape(Transform ledge, Pose[] pose, string name)
        {
            var source = ledge.GetComponent<MeshFilter>().sharedMesh; var mesh = UnityEngine.Object.Instantiate(source); mesh.name = name; var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = ledge.InverseTransformPoint(pose[Mathf.Min(pose.Length - 1, i / 4)].Move(ledge.TransformPoint(v[i])));
            mesh.vertices = v; mesh.RecalculateNormals(); mesh.RecalculateBounds(); string path = MeshFolder + name + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
            ledge.GetComponent<MeshFilter>().sharedMesh = mesh; ledge.GetComponent<MeshCollider>().sharedMesh = mesh;
        }

        [MenuItem("Tools/Girls Fall/S5・S6 Layout/90 - 検証シーンを作り直す", false, 90)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("再生中は作り直せません");
            if (SceneManager.GetActiveScene().isDirty) throw new Exception("保存していない変更があるシーンが開いています");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("複製できません"); }
            var scene = EditorSceneManager.OpenScene(Source); if (!EditorSceneManager.SaveScene(scene, ScenePath, true)) throw new Exception("複製できません");
            scene = EditorSceneManager.OpenScene(ScenePath);
            Transform world = GameObject.Find("CandyKingdom_Area01_Graybox").transform, art = GameObject.Find("ART_EXPANSION_AllSixStages").transform, deco = world.Find("CandyWorld_SolidDecoration");
            Transform s5 = world.Find("Stage_5_天空のケーキ山脈"), s6 = world.Find("Stage_6_天空のお菓子城");
            var place = NewJoint(); var anchors = new List<MapLayoutMigration.Anchor>();
            Action<Transform, Pose> move = (t, p) => t.SetPositionAndRotation(p.Move(t.position), Quaternion.Euler(0, p.yaw, 0) * t.rotation);
            Func<int, Pose> turn = i => new Pose { before = Joint[i], after = new Vector3(place[i].x, Joint[i].y, place[i].z), yaw = Yaw[i] };

            // 1. 区間ごとの水平回転
            var items = new List<Transform>(); items.AddRange(s5.Cast<Transform>()); items.AddRange(s6.Cast<Transform>()); items.Add(world.Find("Castle_Courtyard_Access")); items.Add(world.Find("Area1_Goal"));
            items.AddRange(deco.Cast<Transform>().Where(t => t.name.StartsWith("SweetRest_S5") || t.name.StartsWith("SweetRest_S6")));
            var before = new Dictionary<Transform, Matrix4x4>(); var leaves = items.SelectMany(t => t.GetComponentsInChildren<Collider>()).Select(c => c.transform).Distinct().ToArray(); foreach (var t in leaves) before[t] = t.localToWorldMatrix;
            foreach (var pair in items.Select(t => new { t, i = Segment(t) }).ToArray()) move(pair.t, turn(pair.i));
            foreach (var root in new[] { "S5_WhippedCakePeaks/Scenery_OutsidePlayableRoute", "S6_RoyalConfectionery/Scenery_OutsidePlayableRoute", "Goal_Backdrop_OriginalGoalUnchanged" })
                foreach (var t in art.Find(root).Cast<Transform>().Where(t => t.name != "FondantMeadowPatch").ToArray())
                { int k = root.StartsWith("Goal") ? 5 : Scenery(t.position); move(t, turn(k)); if (k == 0) t.position += new Vector3(60, 0, -42); } // 1つ目の浮き島は、S4の足場と重ならない空きへずらす。

            // 2. S5-3の長い通路をS3側へ寄せる。両端のつなぎ目と分岐は動かさない。
            Transform safe = s5.Find("S5_Fork3_SAFE"), ledge = safe.Find("Continuous_Roof_Ledge_Bridge"); var rigid = Centers(ledge.GetComponent<MeshFilter>().sharedMesh.vertices.Select(ledge.TransformPoint).ToArray());
            var length = new float[rigid.Length]; for (int i = 1; i < rigid.Length; i++) length[i] = length[i - 1] + Flat(rigid[i] - rigid[i - 1]).magnitude;
            Vector3 chord = Flat(place[3] - place[2]).normalized, normal = new Vector3(-chord.z, 0, chord.x); float half = .5f * (BendTo - BendFrom);
            var bent = rigid.Select((c, i) => { float u = length[i] / length[length.Length - 1]; return c + normal * Bend * Ease((u - BendFrom) / half) * Ease((BendTo - u) / half); }).ToArray(); var section = Bent(rigid, bent);
            Func<Vector3, int> nearest = p => Enumerable.Range(0, rigid.Length).OrderBy(i => Flat(rigid[i] - p).sqrMagnitude).First();
            var masses = safe.Cast<Transform>().Where(t => t.name.StartsWith("Mountain_Cliff_Mass")).ToArray(); var massPose = masses.Select(t => section[nearest(t.position)]).ToArray(); var massAt = masses.Select(t => t.position).ToArray(); var middle = massPose[1];
            foreach (Transform t in safe) { if (!Regex.IsMatch(t.name, "^(Mountain_Cliff_Mass|Roof_Return_Ramp|Cream_Section_Identifier)")) continue; int k = Enumerable.Range(0, 3).OrderBy(i => Flat(massAt[i] - t.position).sqrMagnitude).First(); move(t, massPose[k]); }
            Reshape(ledge, section, "S5_Fork3_SAFE_Bent");
            // 中央の休憩所と、復帰路の入口は通路の中央と一緒に動かす。
            Transform recovery = s5.Find("Recovery_To_S5"), path = recovery.Find("Continuous_Roof_Ledge_Bridge"); move(deco.Cast<Transform>().First(t => t.name.StartsWith("SweetRest_S5_Fork3")), middle);
            var oldMid = new[] { new Vector3(160, 377, 338), new Vector3(170, 378, 344) }.Select(turn(2).Move).ToArray();
            foreach (var t in s5.Cast<Transform>().Where(t => t.name.StartsWith("Junction") && oldMid.Any(o => Flat(o - t.position).magnitude < 3)).ToArray()) move(t, middle);
            foreach (Transform t in recovery) if (t != path) move(t, middle);
            var from = Centers(path.GetComponent<MeshFilter>().sharedMesh.vertices.Select(path.TransformPoint).ToArray()); Reshape(path, Bent(from, from.Select((c, i) => Vector3.Lerp(c, middle.Move(c), Ease(i / (from.Length - 1f)))).ToArray()), "Recovery_To_S5_Bent");

            // S6-1の分岐は左右を反転し、通常ルートの弧をS6-2の通路の真下から外す。段差・間隔・足場の数は同じ。
            Vector3 mid = turn(3).Move(new Vector3(-188, 0, 197)), side = Vector3.Cross(Vector3.up, Flat(place[4] - mid)).normalized;
            foreach (var name in new[] { "S6_Fork1_SAFE", "S6_Fork1_RISK" }) foreach (Transform t in s6.Find(name))
            {
                if (Regex.IsMatch(t.name, "^(Continuous|Mountain_Cliff_Mass|Roof_Return_Ramp|Cream_Section_Identifier)")) continue;
                Vector3 p = t.position; t.SetPositionAndRotation(p - 2 * Vector3.Dot(Flat(p - mid), side) * side, Quaternion.LookRotation(Vector3.Reflect(t.forward, side), Vector3.Reflect(t.up, side)));
            }

            // 3. 旧配置のセーブを読み替える対応表
            foreach (var t in leaves)
            {
                var filter = t.GetComponent<MeshFilter>(); if (t.name.StartsWith("Continuous") && filter) continue; Vector3 a = before[t].MultiplyPoint3x4(Vector3.zero), f = before[t].MultiplyVector(Vector3.forward), g = t.forward;
                if (a.sqrMagnitude < 1) continue; anchors.Add(new MapLayoutMigration.Anchor { before = a, after = t.position, yaw = Mathf.DeltaAngle(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg) });
            }
            var origin = EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive); SceneManager.SetActiveScene(scene); var oldWorld = origin.GetRootGameObjects().First(g => g.name == "CandyKingdom_Area01_Graybox").transform;
            foreach (var stage in new[] { s5, s6 }) foreach (Transform group in stage)
            {
                var now = group.Find("Continuous_Roof_Ledge_Bridge"); if (!now) continue; var was = oldWorld.Find(stage.name + "/" + group.name + "/Continuous_Roof_Ledge_Bridge");
                var a = Centers(was.GetComponent<MeshFilter>().sharedMesh.vertices.Select(was.TransformPoint).ToArray()); var b = Centers(now.GetComponent<MeshFilter>().sharedMesh.vertices.Select(now.TransformPoint).ToArray());
                for (int i = 0; i < a.Length; i++) anchors.Add(new MapLayoutMigration.Anchor { before = a[i], after = b[i], yaw = Mathf.DeltaAngle(Heading(a, i), Heading(b, i)) });
            }
            // 近くにある動かない足場（S4と接続足場）も載せ、そこに立っているセーブを動かさない。
            var moved = anchors.ToArray(); foreach (var g in scene.GetRootGameObjects().Where(g => g.name.StartsWith("S4_"))) foreach (var c in g.GetComponentsInChildren<Collider>())
            { Vector3 p = new Vector3(c.bounds.center.x, c.bounds.max.y, c.bounds.center.z); if (moved.Any(m => Flat(m.before - p).magnitude < 24 && Mathf.Abs(m.before.y - p.y) < 14)) anchors.Add(new MapLayoutMigration.Anchor { before = p, after = p }); }
            EditorSceneManager.CloseScene(origin, true); SceneManager.SetActiveScene(scene);
            var map = world.GetComponent<MapLayoutMigration>(); if (!map) map = world.gameObject.AddComponent<MapLayoutMigration>(); map.Anchors = anchors.ToArray();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
    }
}
