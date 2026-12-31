using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GirlsFall.Workshop.Editor
{
    // 開発資料用の撮影。断面はカメラの手前側で切り、シーンの壁や屋根は変えない。
    public static class WorkshopShots
    {
        const string Out = "Captures/S1_B2_Workshop/";
        public static void Shot(string file, Vector3 pos, Vector3 look, float ortho, float near, string[] trails = null, int w = 1600, int h = 1000, float fov = 50f)
        {
            var made = new List<Object>(); var go = new GameObject("ShotCamera") { hideFlags = HideFlags.HideAndDontSave }; made.Add(go);
            var cam = go.AddComponent<Camera>(); var main = Camera.main; cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor;
            go.transform.position = pos; var d = look - pos; go.transform.rotation = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .99f ? Vector3.forward : Vector3.up);
            cam.orthographic = ortho > 0; cam.orthographicSize = Mathf.Max(1, ortho); cam.fieldOfView = fov; cam.nearClipPlane = near; cam.farClipPlane = 600;
            var lamp = new GameObject("ShotLight") { hideFlags = HideFlags.HideAndDontSave }; made.Add(lamp);
            if (near > 5f) { var l = lamp.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = .9f; l.shadows = LightShadows.None; lamp.transform.rotation = Quaternion.LookRotation(d.normalized + Vector3.down * .35f); }
            if (trails != null) foreach (var t in trails)
            {
                var p = File.ReadAllLines(Out + "trail_" + t + ".csv").Select(s => s.Split(',')).Select(a => new Vector3(float.Parse(a[0]), float.Parse(a[1]) + .5f, float.Parse(a[2]))).ToArray();
                var o = new GameObject("ShotLine") { hideFlags = HideFlags.HideAndDontSave }; made.Add(o); var r = o.AddComponent<LineRenderer>();
                var m = new Material(Shader.Find("Hidden/Internal-Colored")); m.SetInt("_ZTest", 8); m.SetInt("_ZWrite", 0); m.renderQueue = 4000; made.Add(m);
                var c = t == "normal" ? new Color(0f, .85f, 1f) : t == "oven" ? new Color(.25f, 1f, .3f) : new Color(1f, .4f, 0f);
                r.sharedMaterial = m; r.startColor = r.endColor = c; r.widthMultiplier = .32f; r.positionCount = p.Length; r.SetPositions(p); r.numCornerVertices = 2;
            }
            // 開発用の文字は撮影中だけ隠し、撮影後に戻す。
            var labels = Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Select(t => t.GetComponent<Renderer>()).Where(r => r && r.enabled).ToArray();
            foreach (var r in labels) r.forceRenderingOff = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Out + file + ".png", tex.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            foreach (var r in labels) r.forceRenderingOff = false;
            foreach (var o in made) Object.DestroyImmediate(o);
        }
        // prefixは"Before"か"After"。同じ位置から撮るので比べられる。
        public static string Set(string prefix, bool routes)
        {
            var c = new Vector3(-242.5f, 28f, -254.5f); var all = routes ? new[] { "normal", "oven", "hard" } : null;
            Shot(prefix + "_1_Overview", new Vector3(-300, 66, -322), c, 0, .3f);
            Shot(prefix + "_2_Front_West", new Vector3(-345, 27, -254.5f), new Vector3(-242, 27, -254.5f), 29, 60f);
            Shot(prefix + "_3_Side_North", new Vector3(-242.5f, 27, -190), new Vector3(-242.5f, 27, -254), 29, 25f);
            Shot(prefix + "_4_Back_East", new Vector3(-150, 27, -254.5f), new Vector3(-242, 27, -254.5f), 29, 64.5f);
            Shot(prefix + "_5_Top", new Vector3(-242.5f, 150, -254.5f), new Vector3(-242.5f, 0, -254.5f), 34, .3f);
            Shot(prefix + "_6_Section_South", new Vector3(-242.5f, 27, -320), new Vector3(-242.5f, 27, -254), 29, 40.6f);
            Shot(prefix + "_7_Section_East", new Vector3(-180, 27, -254.5f), new Vector3(-242, 27, -254.5f), 29, 39.6f);
            Shot(prefix + "_8_Plan", new Vector3(-242.5f, 150, -254.5f), new Vector3(-242.5f, 0, -254.5f), 30, 107.9f);
            if (all != null)
            {
                Shot("Route_1_Section_South", new Vector3(-242.5f, 31, -320), new Vector3(-242.5f, 31, -254), 16, 40.6f, all, 1600, 860);
                Shot("Route_2_Section_East", new Vector3(-180, 31, -254.5f), new Vector3(-242, 31, -254.5f), 16, 39.6f, all, 1600, 860);
                Shot("Route_3_Plan", new Vector3(-232.5f, 150, -249f), new Vector3(-232.5f, 0, -249f), 36, 107.9f, all, 1600, 1100);
            }
            return "ok";
        }
    }
}
