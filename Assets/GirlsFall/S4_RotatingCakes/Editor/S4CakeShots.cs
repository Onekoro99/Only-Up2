using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OnlyUpPrototype;
using UnityEngine;

namespace GirlsFall.RotatingCakes.Editor
{
    // 図面・スクリーンショット・動画用コマの撮影。シーンには何も保存しない。
    public static class S4CakeShots
    {
        const string Out = S4CakeTests.Out;
        static readonly Color Ink = new Color(.10f, .03f, .14f); static readonly Dictionary<string, Color> Col = new Dictionary<string, Color> { { "A", new Color(.03f, .52f, .42f) }, { "B", new Color(.16f, .32f, .85f) }, { "C", new Color(.93f, .38f, .05f) }, { "X", new Color(.55f, .2f, .65f) } };
        public static void Render(Camera cam, string file, int w, int h, bool jpg = false)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); var was = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was; var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(file, jpg ? t.EncodeToJPG(88) : t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        }
        static Camera Make() { var g = new GameObject("S4ShotCamera") { hideFlags = HideFlags.HideAndDontSave }; var c = g.AddComponent<Camera>(); c.CopyFrom(Camera.main); c.farClipPlane = 1500; return c; }
        public static void Shot(string name, Vector3 at, Vector3 look, float fov) { var c = Make(); c.fieldOfView = fov; c.transform.position = at; c.transform.LookAt(look); Render(c, Out + name + ".png", 1600, 900); UnityEngine.Object.DestroyImmediate(c.gameObject); }

        // 実際のシーンを真上と横から撮り、高さと接続を書き込む。
        public static string Drawings()
        {
            var L = S4Cakes.Layout(); var font = Font.CreateDynamicFontFromOSFont("Meiryo", 90); var mat = new Material(Shader.Find("Hidden/Internal-Colored")); mat.SetInt("_ZTest", 8); mat.SetInt("_ZWrite", 0); mat.renderQueue = 2990; var root = new GameObject("S4DrawingNotes") { hideFlags = HideFlags.HideAndDontSave }; bool fog = RenderSettings.fog; var cam = Make(); const int layer = 31;
            Action<Vector3[], Color, float> line = (p, c, w) => { var g = new GameObject("l") { layer = layer }; g.transform.SetParent(root.transform); var r = g.AddComponent<LineRenderer>(); r.sharedMaterial = mat; r.startColor = r.endColor = c; r.widthMultiplier = w; r.positionCount = p.Length; r.SetPositions(p); };
            Action<string, Vector3, float, Color> text = (s, p, size, c) => { var g = new GameObject("t") { layer = layer }; g.transform.SetParent(root.transform); g.transform.SetPositionAndRotation(p, cam.transform.rotation); var t = g.AddComponent<TextMesh>(); t.font = font; t.fontSize = 90; t.characterSize = size * .12f; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = c; t.text = s; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = 20; for (int i = 0; i < 8; i++) { var o = UnityEngine.Object.Instantiate(g, root.transform); o.transform.position = p + cam.transform.rotation * (Quaternion.Euler(0, 0, i * 45) * Vector3.right * size * .09f) + cam.transform.forward * .1f; o.GetComponent<TextMesh>().color = Color.white; o.GetComponent<MeshRenderer>().sortingOrder = 19; } };
            try
            {
                RenderSettings.fog = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.985f, .97f, .985f); cam.orthographic = true;
                var others = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.scene.IsValid() && r.transform.root.name != S4Cakes.Group && !r.transform.IsChildOf(root.transform)).ToArray();
                foreach (bool top in new[] { true, false })
                {
                    Vector3 dir = top ? Vector3.down : new Vector3(-.68f, 0, .73f).normalized, mid = top ? new Vector3(108, 229, -156) : new Vector3(106, 229.5f, -155); cam.transform.rotation = Quaternion.LookRotation(dir, top ? Vector3.forward : Vector3.up); cam.transform.position = mid - dir * 200; cam.orthographicSize = top ? 30 : 12; cam.nearClipPlane = 1; Vector3 lift = -dir * 60, up = cam.transform.up, right = cam.transform.right;
                    foreach (var r in others) r.enabled = r.transform.root.name == S4Cakes.Old && top;
                    foreach (var k in L.links) { Vector3 a = L.Get(k.a).Top + lift, b = L.Get(k.b).Top + lift, d = (b - a).normalized; Color c = Col[k.route]; float s = top ? 1.7f : .5f; Vector3 p = a + d * s, q = b - d * s; if (k.route == "X") { for (int i = 0; i < 7; i++) line(new[] { Vector3.Lerp(p, q, i / 7f), Vector3.Lerp(p, q, (i + .55f) / 7f) }, c, top ? .22f : .13f); } else line(new[] { p, q }, c, top ? .28f : .16f); Vector3 n = Vector3.Cross(d, dir) * (top ? .7f : .35f); line(new[] { q - d * (top ? 1.2f : .6f) + n, q, q - d * (top ? 1.2f : .6f) - n }, c, top ? .28f : .16f); }
                    foreach (var n in L.nodes)
                    {
                        if (top && n.period > 0) line(Enumerable.Range(0, 49).Select(i => n.Top + lift * .9f + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.forward * n.radius).ToArray(), new Color(.45f, .35f, .5f, .55f), .08f);
                        string label = (n.id == "M" ? "円形" : n.id == "E" ? "S4回転区間の終点" : n.kind == "rest" ? "休憩 " + n.id : n.id) + "\n" + n.y.ToString("F1") + "m"; if (top && n.period > 0) label += (n.kind == "round" ? " 円" : " 1/" + 360 / n.angle) + "\n" + n.period + "秒" + (n.dir > 0 ? "↻" : "↺"); if (!top) label = n.kind == "round" ? "円形" : n.kind == "end" ? "終点" : n.id; text(label, n.Top + lift * 1.1f + up * (top ? 0 : n.id[0] == 'B' || n.id[0] == 'R' ? -1.7f : n.id[0] == 'C' ? 1.5f : .9f), top ? 1.05f : .62f, Ink);
                    }
                    if (top) text("S3出口 →", new Vector3(79.5f, 290, -162), 1.3f, Ink); else for (int y = 224; y <= 234; y += 2) { Vector3 c0 = new Vector3(mid.x, y, mid.z) + lift * .5f; line(new[] { c0 - right * 24, c0 + right * 26 }, new Color(.7f, .6f, .75f, .6f), .04f); text(y + "m", c0 - right * 25.4f, .8f, Ink); }
                    text(top ? "真上図　緑：安定　青：標準　橙：高難度　紫の点線：切替　円：回る範囲（床はない）" : "側面図　南東から見た図　緑：安定　青：標準　橙：高難度　紫：切替", mid + lift + up * (top ? -28f : 7f), top ? 1.25f : .8f, Ink); Render(cam, Out + (top ? "Drawing_1_真上図" : "Drawing_2_側面図") + ".png", top ? 1800 : 2200, top ? 1500 : 900); foreach (Transform t in root.transform.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject); foreach (var r in others) r.enabled = true;
                }
            }
            finally { RenderSettings.fog = fog; UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEngine.Object.DestroyImmediate(mat); }
            return "図面2枚";
        }
        // 本物のゲームカメラの画。候補の床がいくつ画面に入り、遮られずに見えるかも数える。
        public static string GameViews()
        {
            string s = ""; var L = S4Cakes.Layout(); var orbit = UnityEngine.Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); var cam = orbit.GetComponent<Camera>(); var motor = UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>(); var field = UnityEngine.Object.FindFirstObjectByType<RotatingCakeField>(); field.SetClock(9);
            foreach (var v in new[] { new[] { "M", "C1", "分岐_導入マカロン" }, new[] { "R1", "B4", "休憩床R1" }, new[] { "R2", "E", "休憩床R2" }, new[] { "B2", "R1", "標準ルートB2" }, new[] { "C2", "R2", "高難度C2" } })
            {
                var n = L.Get(v[0]); Vector3 to = L.Get(v[1]).Top - n.Top; Vector3 at = S4CakeTestsNearest(n, field); S4CakePlay.View(at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0); Render(cam, Out + "Game_" + v[2] + ".png", 1600, 900); int seen = 0; foreach (var q in L.nodes.Where(q => q.id != n.id)) { var c = field.transform.Cast<Transform>().First(t => t.name.EndsWith("_" + q.id)).GetComponent<Collider>(); Vector3 p = c.bounds.center, w = cam.WorldToViewportPoint(p); RaycastHit h; if (w.z > 0 && w.x > 0 && w.x < 1 && w.y > 0 && w.y < 1 && w.z < 32 && Physics.Linecast(cam.transform.position, p, out h) && h.collider == c) seen++; }
                s += v[2] + ": 32m以内に見える床 " + seen + " / カメラ距離 " + Vector3.Distance(cam.transform.position, motor.transform.position + Vector3.up * 1.2f).ToString("F1") + "m\n";
            }
            return s;
        }
        static Vector3 S4CakeTestsNearest(CakeNode n, RotatingCakeField field) { if (n.kind != "slice") return n.Top; return field.transform.Cast<Transform>().First(t => t.name.EndsWith("_" + n.id)).TransformPoint(0, 0, 2.6f); }
        // 全部の床の上で8方向にカメラを向け、近づきすぎと遮りを数える。
        public static string Cam()
        {
            var L = S4Cakes.Layout(); var orbit = UnityEngine.Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); var motor = UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>(); var field = UnityEngine.Object.FindFirstObjectByType<RotatingCakeField>(); int all = 0, near = 0, hidden = 0; float min = 99; var where = new HashSet<string>();
            for (int k = 0; k < 4; k++) { field.SetClock(k * 3.3); foreach (var n in L.nodes) for (int y = 0; y < 360; y += 45) { S4CakePlay.View(S4CakeTestsNearest(n, field), y, 0); float d = Vector3.Distance(orbit.transform.position, motor.transform.position + Vector3.up * 1.2f); all++; min = Mathf.Min(min, d); if (d < 1.5f) { near++; where.Add(n.id); } if (orbit.IsPlayerHidden) hidden++; } }
            return "カメラ " + all + "通り: 1.5m未満 " + near + " / 自機が消える " + hidden + " / 最短 " + min.ToString("F1") + "m " + string.Join(",", where.ToArray());
        }
        // 自動走破を後ろから追うカメラで撮り、動画用のコマに書き出す。
        public static string Film(string folder, string path, double clock)
        {
            Directory.CreateDirectory(folder); foreach (var f in Directory.GetFiles(folder, "f_*.jpg")) File.Delete(f); var cam = Make(); cam.fieldOfView = 58; Vector3 pos = Vector3.zero, look = Vector3.zero; int step = 0, n = 0; bool first = true; Vector3 end = S4Cakes.Layout().Get("E").Top;
            S4CakeTests.OnStep = () => { var m = S4CakeTests.motor.transform; m.GetComponent<Animator>().Update(S4CakeTests.dt); Vector3 fwd = end - m.position; fwd.y = 0; if (fwd.magnitude < 4) fwd = new Vector3(.7f, 0, .7f); Vector3 p = m.position - fwd.normalized * 6.5f + Vector3.up * 4.2f, l = m.position + Vector3.up * 1 + fwd.normalized * 1.5f; pos = first ? p : Vector3.Lerp(pos, p, .05f); look = first ? l : Vector3.Lerp(look, l, .12f); first = false; if (step++ % 3 != 0) return; cam.transform.position = pos; cam.transform.LookAt(look); Render(cam, folder + "/f_" + (++n).ToString("0000") + ".jpg", 960, 540, true); };
            try { string r = S4CakeTests.Route("撮影", path, clock, 1 / 60f); return r + " コマ" + n; } finally { S4CakeTests.OnStep = null; UnityEngine.Object.DestroyImmediate(cam.gameObject); }
        }
    }
}
