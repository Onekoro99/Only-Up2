using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GirlsFall.Cannon.Editor
{
    // 資料用の撮影。シーンは変えない。
    public static class CannonShots
    {
        public const string Out = "Captures/CandyCannon/";
        public static void Render(string path, Vector3 pos, Vector3 look, float ortho, int w, int h, float fov, Color? background, bool lamp, Vector3[] line = null, float width = .5f)
        {
            var made = new List<Object>(); var go = new GameObject("ShotCamera") { hideFlags = HideFlags.HideAndDontSave }; made.Add(go); var cam = go.AddComponent<Camera>(); var main = Camera.main;
            cam.clearFlags = background.HasValue ? CameraClearFlags.SolidColor : main.clearFlags; cam.backgroundColor = background ?? main.backgroundColor;
            var d = look - pos; go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .99f ? Vector3.forward : Vector3.up); cam.orthographic = ortho > 0; cam.orthographicSize = Mathf.Max(1, ortho); cam.fieldOfView = fov; cam.nearClipPlane = .1f; cam.farClipPlane = 900;
            if (lamp) { var l = new GameObject("ShotLight") { hideFlags = HideFlags.HideAndDontSave }; made.Add(l); var li = l.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .5f; l.transform.rotation = Quaternion.LookRotation(d.normalized + Vector3.down * .5f); }
            if (line != null)
            {
                var o = new GameObject("ShotLine") { hideFlags = HideFlags.HideAndDontSave }; made.Add(o); var r = o.AddComponent<LineRenderer>(); var m = new Material(Shader.Find("Hidden/Internal-Colored")); m.SetInt("_ZTest", 8); m.SetInt("_ZWrite", 0); m.renderQueue = 4000; made.Add(m);
                r.sharedMaterial = m; r.startColor = new Color(0, .8f, 1); r.endColor = new Color(1, .15f, .5f); r.widthMultiplier = width; r.positionCount = line.Length; r.SetPositions(line);
            }
            var labels = Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Select(t => t.GetComponent<Renderer>()).Where(r => r && r.enabled).ToArray(); foreach (var r in labels) r.forceRenderingOff = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); if (!background.HasValue || background.Value.a > 0) { var px = tex.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i].a = 255; tex.SetPixels32(px); }
            tex.Apply(); RenderTexture.active = old; Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); foreach (var r in labels) r.forceRenderingOff = false; foreach (var o in made) Object.DestroyImmediate(o);
        }
        public static void Shot(string name, Vector3 pos, Vector3 look, float ortho = 0, Vector3[] line = null, float width = .5f) { Render(Out + name + ".png", pos, look, ortho, 1600, 900, 55, null, false, line, width); }
    }
}
