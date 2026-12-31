using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GirlsFall.CandyAreaGraybox;
using GirlsFall.RotatingCakes;
using GirlsFall.RotatingCakes.Editor;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.MapLayout.Editor
{
    // 再生中に呼ぶ検証。本物のプレイヤーの移動・重力・当たり判定を決まった刻みで進める。シーンは変更しない。
    public static partial class S5S6Tests
    {
        public const string Out = "Captures/S5S6_Layout_Result/";
        static PrototypePlayerMotor motor { get { return S4CakeTests.motor; } } static RotatingCakeField field { get { return S4CakeTests.field; } }
        static readonly string[] Seg = { "S5_Fork1", "S5_Fork2", "S5_Fork3", "S6_Fork1", "S6_Fork2", "S6_Fork3" };
        static readonly Dictionary<Transform, string> names = new Dictionary<Transform, string>();
        static bool Own(Collider c) { return c.transform.IsChildOf(motor.transform); }

        public static string Group(Transform t)
        {
            string s; if (names.TryGetValue(t, out s)) return s; string p = t.name; for (var q = t.parent; q; q = q.parent) p = q.name + "/" + p; var m = Regex.Match(p, "SweetRest_S([1-6])");
            if (p.Contains("LowestCandyGround")) s = "地上"; else if (m.Success) s = "S" + m.Groups[1].Value; else if (p.Contains("SolidDecoration")) s = "飾り"; else if (p.Contains("Castle") || p.Contains("Stage_6")) s = "S6"; else if (p.Contains("Stage_5")) s = "S5";
            else if (p.Contains("Stage_2") || p.StartsWith("Marsh")) s = "S2"; else if (p.Contains("Stage_3")) s = "S3"; else if (p.StartsWith("S4_RotatingCakes")) s = "S4回転床"; else if (p.StartsWith("S4_")) s = "S4"; else s = "S1"; names[t] = s; return s;
        }
        static Transform Under() { foreach (var x in Physics.SphereCastAll(motor.transform.position + Vector3.up * .6f, .24f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) if (!Own(x.collider)) return x.collider.transform; return null; }

        public static void Prepare()
        {
            names.Clear(); S4CakeTests.Begin(1 / 60f); S4CakeTests.likes.enabled = false; var a = motor.GetComponent<GroundAutoReturn>(); if (a) a.enabled = false; var s = motor.GetComponent<AutoSaveController>(); if (s) s.enabled = false;
        }

        // 出発点：分岐の足場は2枚に1か所、長い通路は等間隔に20か所。改修前後で同じ足場を使う。
        static List<KeyValuePair<int, Vector3>> Starts()
        {
            var r = new List<KeyValuePair<int, Vector3>>(); var world = GameObject.Find("CandyKingdom_Area01_Graybox").transform;
            for (int si = 0; si < 6; si++) foreach (Transform g in world.Find(si < 3 ? "Stage_5_天空のケーキ山脈" : "Stage_6_天空のお菓子城")) if (g.name.StartsWith(Seg[si]))
            {
                var shelves = g.Cast<Transform>().Where(t => t.name.Contains("CakeShelf_") || t.name.Contains("WindowLedge_")).ToArray(); for (int i = 0; i < shelves.Length; i += 2) r.Add(new KeyValuePair<int, Vector3>(si, shelves[i].position + Vector3.up * shelves[i].lossyScale.y / 2));
                var ledge = g.Find("Continuous_Roof_Ledge_Bridge"); if (!ledge) continue; var v = ledge.GetComponent<MeshFilter>().sharedMesh.vertices; int n = v.Length / 4; for (int i = 0; i < 20; i++) { int k = (int)((i + .5f) * n / 20) * 4; r.Add(new KeyValuePair<int, Vector3>(si, ledge.TransformPoint((v[k] + v[k + 1]) / 2))); }
            }
            return r;
        }

        static bool Leave(Vector3 p, Vector3 dir, bool dash)
        {
            motor.Teleport(p + Vector3.up * .08f, Quaternion.identity); int air = 0; for (int i = 0; i < 110; i++) { S4CakeTests.Step(dir, false, dash); air = motor.IsGrounded ? 0 : air + 1; if (air > 9 && motor.VerticalSpeed < -3.3f) return true; } return false;
        }

        struct Aim { public string group; public Vector3 point; }
        // 設計上の着地候補：歩きの空中移動で届く範囲（余裕2割）にある、周囲0.6mが平らな足場。ステージごとに最も高いもの。
        static List<Aim> Candidates(Vector3 p0, float v0, double clock)
        {
            var all = new List<Aim>(); field.SetClock(clock + 5.2f); Physics.SyncTransforms();
            for (float x = -24; x <= 24; x += 2) for (float z = -24; z <= 24; z += 2)
            {
                float r = Mathf.Sqrt(x * x + z * z); RaycastHit h; if (r > 24 || !Physics.Raycast(p0 + new Vector3(x, -6, z), Vector3.down, out h, 480, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < .8f || h.point.y < 3) continue;
                float dy = p0.y - h.point.y; if (r > 3.5f * Mathf.Sqrt(dy / 10) * .8f) continue; string g = Group(h.collider.transform); if (g == "地上" || g == "飾り" || g == "S4回転床") continue;
                bool flat = true; for (int e = 0; e < 4 && flat; e++) { RaycastHit q; flat = Physics.Raycast(h.point + Quaternion.Euler(0, e * 90, 0) * Vector3.forward * .6f + Vector3.up * 1.5f, Vector3.down, out q, 2.2f, ~0, QueryTriggerInteraction.Ignore); } if (flat) all.Add(new Aim { group = g, point = h.point });
            }
            field.SetClock(clock); Physics.SyncTransforms(); return all.GroupBy(a => a.group).Select(g => g.OrderByDescending(a => a.point.y).First()).OrderByDescending(a => a.point.y).Take(3).ToList();
        }

        static Vector3 Steer(Vector3 target) { Vector3 d = target - motor.transform.position; d.y = 0; Vector3 v = motor.HorizontalVelocity, want = d - v * v.magnitude / 21f; return want.magnitude > .12f ? want : Vector3.zero; }

        // 着地して約0.4秒静止するまで進める。
        static Transform Fall(Func<Vector3> input, bool dash, out int still)
        {
            still = 0; for (int i = 0; i < 640; i++) { S4CakeTests.Step(still > 0 ? Vector3.zero : input(), false, dash && still == 0); if (motor.IsGrounded) { if (++still > 25) return Under(); } else still = 0; } return null;
        }

        // mode 0=操作なし 1=外へ歩く 2=ダッシュで飛び出してそのまま進む 3=候補を狙う
        static void One(int si, Vector3 p, int a, int pi, StringBuilder log)
        {
            double clock = pi * 1.37 + a * .6; Vector3 dir = Quaternion.Euler(0, a * 90 + pi * 31, 0) * Vector3.forward; field.SetClock(clock); if (!Leave(p, dir, false)) return;
            Vector3 p0 = motor.transform.position, h0 = motor.HorizontalVelocity; float v0 = motor.VerticalSpeed; double ck = field.Clock; var aims = Candidates(p0, v0, ck);
            Action<int, string, Vector3, Func<Vector3>, bool> run = (mode, plan, at, input, dash) =>
            {
                field.SetClock(ck); motor.RestoreRuntimeState(p0, Quaternion.identity, h0, v0, false); int still; var on = Fall(input, dash, out still); Vector3 e = motor.transform.position;
                log.Append(si + "\t" + pi + "\t" + a + "\t" + mode + "\t" + plan + "\t" + (on ? Group(on) : "静止せず") + "\t" + (on ? on.name : "-") + "\t" + p0.ToString("F1") + "\t" + e.ToString("F2") + "\n");
            };
            run(0, "-", p0, () => Vector3.zero, false); run(1, "-", p0, () => dir, false); foreach (var t in aims) { var q = t; run(3, q.group, q.point, () => Steer(q.point), false); } if (aims.Count == 0) log.Append(si + "\t" + pi + "\t" + a + "\t3\tなし\t-\t-\t" + p0.ToString("F1") + "\t-\n");
            field.SetClock(clock); if (!Leave(p, dir, true)) return; Vector3 d0 = motor.transform.position; int rest; var hit = Fall(() => dir, true, out rest); log.Append(si + "\t" + pi + "\t" + a + "\t2\t-\t" + (hit ? Group(hit) : "静止せず") + "\t" + (hit ? hit.name : "-") + "\t" + d0.ToString("F1") + "\t" + motor.transform.position.ToString("F2") + "\n");
        }

        // 重い計算を1フレーム0.25秒ずつに分け、エディターを止めずに進める。
        public static void Work<T>(string key, IEnumerable<T> source, Action<T> each, Action done)
        {
            var q = new Queue<T>(source); int total = q.Count; SessionState.SetString(key, "0/" + total); EditorApplication.CallbackFunction u = null;
            u = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= u; return; } var sw = System.Diagnostics.Stopwatch.StartNew();
                try { while (q.Count > 0 && sw.ElapsedMilliseconds < 250) each(q.Dequeue()); if (q.Count == 0) { EditorApplication.update -= u; done(); SessionState.SetString(key, "done " + total); return; } }
                catch (Exception e) { EditorApplication.update -= u; SessionState.SetString(key, "ERR " + e); return; }
                SessionState.SetString(key, (total - q.Count) + "/" + total);
            };
            EditorApplication.update += u;
        }

        public static string Falls(string name)
        {
            Prepare(); Directory.CreateDirectory(Out); var s = Starts(); var log = new StringBuilder(); string file = Out + "falls_" + name + ".tsv"; File.Delete(file); var jobs = new List<int[]>(); for (int i = 0; i < s.Count; i++) for (int a = 0; a < 4; a++) jobs.Add(new[] { i, a });
            Work("S5S6.Test", jobs, j => One(s[j[0]].Key, s[j[0]].Value, j[1], j[0], log), () => File.WriteAllText(file, log.ToString())); return "出発点" + s.Count + " 件数" + jobs.Count;
        }

        // 回転床を狙う落下。着地する時刻の床の位置を先に求め、その場所へ空中移動する。2秒乗り続けられるかまで見る。
        public static string Cakes()
        {
            Prepare(); Directory.CreateDirectory(Out); var s = Starts(); var log = new StringBuilder(); string file = Out + "falls_回転床.tsv"; File.Delete(file); var floors = field.GetComponentsInChildren<RotatingCakeFloor>(); var jobs = new List<int[]>();
            for (int i = 0; i < s.Count; i++) { Vector3 p = s[i].Value; if (floors.Any(f => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(f.GetComponent<Collider>().bounds.center.x, f.GetComponent<Collider>().bounds.center.z)) < 24)) for (int a = 0; a < 12; a++) jobs.Add(new[] { i, a }); }
            Work("S5S6.Test", jobs, j =>
            {
                int pi = j[0], a = j[1]; double clock = pi * 1.37 + a * 1.13; Vector3 dir = Quaternion.Euler(0, a * 90 + pi * 31, 0) * Vector3.forward; field.SetClock(clock); if (!Leave(s[pi].Value, dir, false)) return;
                Vector3 p0 = motor.transform.position, h0 = motor.HorizontalVelocity; float v0 = motor.VerticalSpeed; double ck = field.Clock; float dy = p0.y - 230, t = (v0 + Mathf.Sqrt(v0 * v0 + 40 * dy)) / 20; field.SetClock(ck + t); Physics.SyncTransforms(); var hits = new List<RaycastHit>();
                for (float x = -20; x <= 20; x += 1) for (float z = -20; z <= 20; z += 1) { RaycastHit h; if (x * x + z * z > Mathf.Pow(3.5f * t * .8f, 2) || !Physics.Raycast(p0 + new Vector3(x, -6, z), Vector3.down, out h, 200, ~0, QueryTriggerInteraction.Ignore) || Group(h.collider.transform) != "S4回転床") continue; bool flat = true; for (int e = 0; e < 4 && flat; e++) { RaycastHit q; flat = h.collider.Raycast(new Ray(h.point + Quaternion.Euler(0, e * 90, 0) * Vector3.forward * .5f + Vector3.up, Vector3.down), out q, 1.4f); } if (flat) hits.Add(h); }
                foreach (var g in hits.GroupBy(h => h.collider).Take(3))
                {
                    var h = g.OrderBy(q => (Flat(q.point) - Flat(g.First().collider.bounds.center)).sqrMagnitude).First(); field.SetClock(ck); motor.RestoreRuntimeState(p0, Quaternion.identity, h0, v0, false); int still; var on = Fall(() => Steer(h.point), false, out still); bool ok = on == h.collider.transform; Vector3 local = on ? on.InverseTransformPoint(motor.transform.position) : Vector3.zero; float slip = -1;
                    if (ok) { for (int i = 0; i < 120; i++) S4CakeTests.Step(Vector3.zero, false, false); ok = motor.IsGrounded && Under() == on; slip = Vector3.Distance(on.TransformPoint(local), motor.transform.position); }
                    log.Append(s[pi].Key + "\t" + pi + "\t" + a + "\t" + h.collider.name + "\t" + (on ? on.name : "-") + "\t" + (ok ? "成功" : "失敗") + "\t" + slip.ToString("F3") + "\t" + p0.ToString("F1") + "\t" + motor.transform.position.ToString("F1") + "\n");
                }
            }, () => File.WriteAllText(file, log.ToString())); return "件数" + jobs.Count;
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
