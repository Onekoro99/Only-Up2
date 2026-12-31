using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.S3Pipes.Editor
{
    // 設計図の作図。全体の設計モデルを一時的に組み、撮影後に消す。シーンには残さない。
    public static class S3Drawings
    {
        public const string Out = "Captures/S3CandyPipes/"; const int Layer = 31;
        static readonly Color Ink = new Color(.30f, .13f, .36f), Normal = new Color(.05f, .45f, .95f), Hard = new Color(1f, .45f, 0f), Dead = new Color(.42f, .42f, .46f);
        static readonly Vector3 Center = new Vector3(0, 180, -95); static readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); static Font font; static Material lineMat; static Transform notes;

        static void Text(string s, Vector3 p, Quaternion q, float size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var g = new GameObject("t"); g.transform.SetParent(notes, false); g.transform.SetPositionAndRotation(p, q); g.layer = Layer; var t = g.AddComponent<TextMesh>(); t.font = font; t.fontSize = 90; t.characterSize = size * .12f; t.anchor = a; t.color = c; t.text = s; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material;
        }
        static void Line(Vector3[] p, Color c, float w)
        {
            var g = new GameObject("l"); g.transform.SetParent(notes, false); g.layer = Layer; var r = g.AddComponent<LineRenderer>(); r.sharedMaterial = lineMat; r.startColor = r.endColor = c; r.widthMultiplier = w; r.numCornerVertices = 3; r.numCapVertices = 3; r.positionCount = p.Length; r.SetPositions(p);
        }
        static void Shoot(string name, Vector3 dir, Vector3 look, float ortho, int w, int h)
        {
            var go = new GameObject("DrawCamera") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > .99f ? Vector3.forward : Vector3.up); go.transform.position = look - dir.normalized * 400; cam.orthographic = true; cam.orthographicSize = ortho; cam.farClipPlane = 900; cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.975f, .96f, .985f);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old; File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG()); cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(go);
        }
        static void Clear() { for (int i = notes.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(notes.GetChild(i).gameObject); }
        static Color Of(string k) { return k == "H" ? Hard : k == "X" ? Dead : Normal; }
        static void Routes(PipeLayout L, Func<PipePath, bool> want, float w, Vector3 toward) { foreach (var q in L.paths.Where(want).OrderBy(q => q.k == "N" ? 1 : 0)) Line(q.p.Select(p => p.At + Vector3.up * .6f - toward * 120).ToArray(), Of(q.k), w); }

        public static string All()
        {
            var L = S3Pipes.Layout(); font = Font.CreateDynamicFontFromOSFont("Meiryo", 90); lineMat = new Material(Shader.Find("Hidden/Internal-Colored")); lineMat.SetInt("_ZTest", 8); lineMat.SetInt("_ZWrite", 0); lineMat.renderQueue = 2990;
            bool fog = RenderSettings.fog; var holder = new GameObject("DrawingHolder") { hideFlags = HideFlags.HideAndDontSave }; var root = S3Pipes.Assemble(3, holder.transform, "Design"); notes = new GameObject("Notes").transform; notes.SetParent(holder.transform, false);
            string stats = S3Pipes.Stats(root);
            try
            {
                RenderSettings.fog = false; foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layer; Directory.CreateDirectory(Out);
                Vector3 entry = L.nodes.First(n => n.n.SequenceEqual(new[] { 0, 0, 0 })).At, exit = L.nodes.First(n => n.n.SequenceEqual(new[] { 8, 5, 18 })).At;
                Action<Vector3, float> ends = (dir, s) => { var q = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > .99f ? Vector3.forward : Vector3.up); var up = q * Vector3.up; Text("入口（S2から）", entry + up * -11 * s + q * Vector3.right * 9 - dir * 150, q, 4 * s, Ink); Text("出口（S4へ）", exit + up * 8 * s - q * Vector3.right * 9 - dir * 150, q, 4 * s, Ink); };
                // 全体立体図・正面・側面・平面
                var iso = new Vector3(1, -.72f, -1).normalized; var iso2 = new Vector3(.75f, -.55f, 1).normalized; ends(iso2, 1); Shoot("Design_1_全体立体図", iso2, Center, 88, 1800, 1350); Clear();
                foreach (var v in new[] { new { n = "Design_2_正面図", d = Vector3.forward }, new { n = "Design_3_側面図", d = Vector3.right } })
                {
                    var q = Quaternion.LookRotation(v.d); var right = q * Vector3.right; float half = v.d == Vector3.forward ? 88 : 73; var c0 = Vector3.Project(Center, right);
                    for (int y = 135; y <= 225; y += 15) { Line(new[] { c0 - right * half + Vector3.up * y + v.d * 200, c0 + right * half + Vector3.up * y + v.d * 200 }, new Color(.72f, .62f, .78f), .25f); Text(y + "m", c0 - right * (half + 7) + Vector3.up * y, q, 4, Ink); }
                    ends(v.d, 1); Shoot(v.n, v.d, new Vector3(Center.x, 180, Center.z) - right * 5, 64, 1800, 1100); Clear();
                }
                ends(Vector3.down, 1); Shoot("Design_4_平面図", Vector3.down, Center, 78, 1800, 1350);
                Clear(); ends(iso2, 1); Routes(L, p => true, 1.1f, iso2); Text("青：通常ルート　　橙：高難度ルート　　灰：行き止まり", Center + Quaternion.LookRotation(iso2) * new Vector3(0, -82, 0) - iso2 * 150, Quaternion.LookRotation(iso2), 4.5f, Ink); Shoot("Design_5_ルート立体図", iso2, Center, 88, 1800, 1350); Clear();
                // 高度帯ごと：左に立体、右にルートの平面
                string[] title = { "135〜155m 導入", "155〜175m 立体交差", "175〜200m 迷宮", "200〜225m 最終" };
                for (int b = 0; b < 4; b++)
                {
                    foreach (Transform t in root.transform) t.gameObject.SetActive(t.name.StartsWith("Band" + (b + 1)));
                    var down = Quaternion.LookRotation(Vector3.down, Vector3.forward); Routes(L, p => p.band == b, 1.0f, Vector3.down);
                    var seen = new HashSet<string>(); foreach (var p in L.paths.Where(p => p.band == b)) foreach (var n in new[] { p.a, p.b }) seen.Add(string.Join(",", n.Select(i => i.ToString()).ToArray()));
                    foreach (var g in L.nodes.Where(n => seen.Contains(string.Join(",", n.n.Select(i => i.ToString()).ToArray()))).GroupBy(n => n.n[0] * 10 + n.n[1])) { var at = g.First().At; at.y = 380; Text(string.Join(" / ", g.Select(n => n.y.ToString("0")).OrderBy(s => s).ToArray()), at + new Vector3(2.4f, 0, 4.7f), down, 3.2f, Ink, TextAnchor.MiddleLeft); }
                    Text(title[b] + "　数字は高さ（m）", new Vector3(0, 380, -8), down, 5, Ink); Text("青：通常　橙：高難度　灰：行き止まり", new Vector3(0, 380, -179), down, 4.2f, Ink); Shoot("Band_" + (b + 1) + "_ルート平面", Vector3.down, Center, 95, 1800, 1700); Clear();
                    Shoot("Band_" + (b + 1) + "_立体", iso2, new Vector3(0, new[] { 145f, 165, 188, 212 }[b], -95), 70, 1800, 1150);
                }
            }
            finally { RenderSettings.fog = fog; UnityEngine.Object.DestroyImmediate(holder); UnityEngine.Object.DestroyImmediate(lineMat); }
            return "設計全体: " + stats;
        }
    }
}
