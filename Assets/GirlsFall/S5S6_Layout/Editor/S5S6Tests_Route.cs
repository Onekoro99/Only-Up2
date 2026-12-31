using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GirlsFall.RotatingCakes.Editor;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.MapLayout.Editor
{
    public static partial class S5S6Tests
    {
        public static float FootY() { var b = motor.Controller; return motor.transform.position.y + (b.center.y - b.height / 2) * motor.transform.lossyScale.y; }
        static bool Floor(Vector3 at, float foot, float drop) { RaycastHit h; return Physics.SphereCast(new Vector3(at.x, foot + .5f, at.z), .12f, Vector3.down, out h, .5f + drop, ~0, QueryTriggerInteraction.Ignore) && !Own(h.collider); }

        // 目標の足場へ1つ進む。前に床が無い、または目標が高いときだけジャンプする。よじ登りは本物の自動つかまりに任せる。
        static string Hop(Vector3 target, bool dash, float arrive)
        {
            float low = Mathf.Min(FootY(), target.y) - 4f; bool grounded = motor.IsGrounded;
            for (int i = 0; i < 600; i++)
            {
                Vector3 d = Flat(target - motor.transform.position); float foot = FootY(); if (foot < low) return "落下 " + motor.transform.position.ToString("F1");
                if (motor.IsGrounded && !motor.IsLedgeClimbing && d.magnitude < arrive && Mathf.Abs(foot - target.y) < .7f) return null;
                bool jump = false, on = motor.IsGrounded && !motor.IsLedgeClimbing; float up = target.y - foot; Vector3 n = d.normalized;
                if (on) { bool gap = !Floor(motor.transform.position + n * .32f, foot, .6f) && d.magnitude > .5f; bool wall = up > .35f && Physics.Raycast(motor.transform.position + Vector3.up * .3f, n, .75f, ~0, QueryTriggerInteraction.Ignore); jump = gap && up > -1.2f || wall; }
                S4CakeTests.Step(motor.IsGrounded || motor.IsLedgeClimbing ? d : Steer(target), jump, dash); grounded = on;
            }
            return "時間切れ " + motor.transform.position.ToString("F1") + " 目標" + target.ToString("F1");
        }

        static int retries; // 失敗してその足場からやり直した回数
        static string Follow(IList<Vector3> path, int from, float arrive, out int reached)
        {
            reached = from; for (int i = from; i < path.Count; i++)
            {
                Vector3 at = motor.transform.position; string r = Hop(path[i], false, arrive);
                if (r != null) { retries++; motor.Teleport(at + Vector3.up * .05f, Quaternion.identity); for (int k = 0; k < 10; k++) S4CakeTests.Step(Vector3.zero, false, false); r = Hop(path[i], true, arrive); }
                if (r != null) return "点" + i + "/" + path.Count + " " + r; reached = i + 1;
            }
            return null;
        }

        static List<Vector3> Course(int si, bool risk)
        {
            var world = GameObject.Find("CandyKingdom_Area01_Graybox").transform; var stage = world.Find(si < 3 ? "Stage_5_天空のケーキ山脈" : "Stage_6_天空のお菓子城"); var safe = stage.Find(Seg[si] + "_SAFE"); var ledge = safe.Find("Continuous_Roof_Ledge_Bridge"); var v = ledge.GetComponent<MeshFilter>().sharedMesh.vertices; var p = new List<Vector3>();
            for (int i = 0; i < v.Length / 4; i += 2) p.Add(ledge.TransformPoint((v[i * 4] + v[i * 4 + 1]) / 2));
            foreach (var t in (risk ? stage.Find(Seg[si] + "_RISK") : safe).Cast<Transform>().Where(t => t.name.Contains("CakeShelf_") || t.name.Contains("WindowLedge_")).OrderBy(t => int.Parse(t.name.Substring(t.name.LastIndexOf('_') + 1)))) p.Add(t.position + Vector3.up * t.lossyScale.y / 2);
            Vector3 end = p[p.Count - 1]; var next = stage.parent.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Junction_S") && t.position.y > 300).OrderBy(t => Vector3.Distance(t.position, end)).First(); p.Add(next.position + Vector3.up * .5f); return p;
        }

        // S5・S6の全区間を、通常ルートと高難度ルートの両方で始点から終点まで通す。最後にゴール判定も確かめる。
        public static string Routes(string name)
        {
            Prepare(); Directory.CreateDirectory(Out); var log = new StringBuilder(); string file = Out + "routes_" + name + ".txt"; File.Delete(file); var goal = UnityEngine.Object.FindFirstObjectByType<PrototypeGoal>(); goal.RestoreReached(false); var jobs = new List<int[]>(); for (int si = 0; si < 6; si++) for (int r = 0; r < 2; r++) jobs.Add(new[] { si, r });
            Work("S5S6.Test", jobs, j =>
            {
                var c = Course(j[0], j[1] == 1); motor.Teleport(c[0] + Vector3.up * .1f, Quaternion.identity); for (int k = 0; k < 15; k++) S4CakeTests.Step(Vector3.zero, false, false); int n; string r = Follow(c, 1, .55f, out n); if (r == null && j[0] == 5) { goal.CheckPlayer(); if (!goal.IsReached) r = "ゴール判定が反応しない"; goal.RestoreReached(false); }
                log.AppendLine(Seg[j[0]] + (j[1] == 1 ? " 高難度" : " 通常") + " 足場" + c.Count + " " + (r ?? "踏破") + " 到達高さ" + FootY().ToString("F1") + "m");
            }, () => File.WriteAllText(file, log.ToString())); return "件数" + jobs.Count;
        }

        // ---- 着地後の再攻略 ----
        // 実際に着地した位置から、既存ルートの足場を順番にたどって登り直せるかを、本物のプレイヤーで確かめる。
        static object Call(Type t, string name, params object[] a) { return t.GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(null, a); }
        static string Text(float[] unused, string r, string done) { return r == null ? "再攻略できた " + done : "止まった " + r; }
        static Vector3 Top(Transform t) { var b = t.GetComponentInChildren<Collider>().bounds; return new Vector3(b.center.x, b.max.y, b.center.z); }
        static int Near(List<Vector3> c, Vector3 p) { return Enumerable.Range(0, c.Count).OrderBy(i => (c[i] - p).sqrMagnitude).First(); }

        static string Up(int si, bool risk, Vector3 from, string place)
        {
            var c = Course(si, risk); int k = Near(c, from), n; string r = Follow(c, k, .55f, out n); return Text(null, r, place + "→" + Seg[si] + "の終点 " + FootY().ToString("F0") + "m");
        }

        static string FromS5S6(Transform on, Vector3 p)
        {
            if (on.name.StartsWith("Cream_Section_Identifier")) return "対象外 土台側面の出っ張り"; var group = on.parent; int si = Array.FindIndex(Seg, g => group.name.StartsWith(g)); bool risk = group.name.EndsWith("RISK"); int n; string r;
            if (on.name.StartsWith("Mountain_Cliff_Mass") || on.name.StartsWith("Roof_Return_Ramp"))
            {
                var ramp = group.Cast<Transform>().Where(t => t.name.StartsWith("Roof_Return_Ramp")).OrderBy(t => Flat(t.position - p).sqrMagnitude).First(); Vector3 up = Vector3.up * .3f, low = ramp.position - ramp.forward * 5f + up, high = ramp.position + ramp.forward * 5f + up; var c = Course(si, false); var way = new List<Vector3>();
                if (on != ramp) { Vector3 side = Flat(ramp.right).normalized * 2.4f; if (Vector3.Dot(p - ramp.position, side) < 0) side = -side; if (Vector3.Dot(Flat(p - low), Flat(ramp.forward)) > 0) { way.Add(low + side + Vector3.Project(p - low, Flat(ramp.forward).normalized)); way.Add(low + side - Flat(ramp.forward).normalized); } way.Add(low - Flat(ramp.forward).normalized * .6f); for (int i = 0; i < way.Count; i++) way[i] = new Vector3(way[i].x, on.GetComponent<Collider>().bounds.max.y, way[i].z); }
                way.Add(high); way.Add(c[Near(c, high)]); r = Follow(way, 0, .6f, out n); return r != null ? "止まった 坂 " + r : Up(si, false, motor.transform.position, "屋根の坂");
            }
            if (group.name.StartsWith("Recovery") || on.name.StartsWith("FallReceiver"))
            {
                var stage = GameObject.Find("CandyKingdom_Area01_Graybox").transform.Find("Stage_5_天空のケーキ山脈"); var rec = stage.Find("Recovery_To_S5"); var l = rec.Find("Continuous_Roof_Ledge_Bridge"); var v = l.GetComponent<MeshFilter>().sharedMesh.vertices; var c = new List<Vector3>(); for (int i = 0; i < v.Length / 4; i += 2) c.Add(l.TransformPoint((v[i * 4] + v[i * 4 + 1]) / 2));
                foreach (var t in rec.Cast<Transform>().Where(t => t.name.StartsWith("Chocolate_CakeShelf")).OrderBy(t => t.name)) c.Add(t.position + Vector3.up * t.lossyScale.y / 2); var main = Course(2, false); c.Add(main[Near(main, c[c.Count - 1])]); r = Follow(c, on.name.StartsWith("FallReceiver") ? 0 : Near(c, p), .6f, out n); return r != null ? "止まった 復帰路 " + r : Up(2, false, motor.transform.position, "既存の復帰路");
            }
            if (si < 0) { int best = 0; float d = 1e9f; for (int i = 0; i < 6; i++) { var c = Course(i, false); float e = c.Take(c.Count - 1).Min(q => (q - p).sqrMagnitude); if (e < d) { d = e; best = i; } } return Up(best, false, p, "接続床"); }
            return Up(si, risk && on.name.Contains("_"), p, on.name.StartsWith("Continuous") ? "通路" : "分岐の足場");
        }

        // S4：番号順に進み、グミは本物のバウンドで渡る。07以降は行き止まりなので06の終わりまで戻る。
        static string FromS4(Transform on, Vector3 p)
        {
            var root = GameObject.Find("S4_A2_Playable_Static").transform; var all = root.GetComponentsInChildren<Transform>().Where(t => Regexp(t.name, "^(SAFE_\\d+_\\d+|GUMMY_\\d(_CATCH)?|RISK_FINISH_\\d+)$")).ToArray(); Func<string, Transform> find = s => all.First(t => t.name == s); var t0 = on; while (t0 && !Regexp(t0.name, "^(SAFE_|RISK_|GUMMY_|MALLOW_|LINK_)")) t0 = t0.parent; if (!t0) return "未判定 " + on.name; string name = t0.name; var way = new List<Transform>(); int last;
            if (name.StartsWith("LINK_") || name.StartsWith("MALLOW_")) return "既存試験で合格 " + name.Split('_')[0]; var safe = all.Where(t => t.name.StartsWith("SAFE_")).OrderBy(t => t.name).ToList(); last = safe.FindIndex(t => t.name == "SAFE_06_15");
            if (name.StartsWith("RISK_FINISH")) { int k = int.Parse(name.Substring(12)); for (int i = k; i <= 26; i++) way.Add(find("RISK_FINISH_" + i)); way.Add(safe[last]); }
            else { int k = safe.FindIndex(t => t.name == name); if (k < 0) return "未判定 " + name; if (k > last) for (int i = k; i >= last; i--) way.Add(safe[i]); else for (int i = k; i <= last; i++) { way.Add(safe[i]); if (safe[i].name == "SAFE_03_13") way.Add(find("GUMMY_4")); if (safe[i].name == "SAFE_05_10") way.Add(find("GUMMY_6")); } }
            foreach (var w in way) { string r; if (w.name.StartsWith("GUMMY")) r = (string)Call(typeof(S4CakeTests), "Gummy", w, Top(find(w.name + "_CATCH"))); else { int n; r = Follow(new List<Vector3> { Top(w) }, 0, .6f, out n); } if (r != null) return "止まった " + w.name + " " + r; }
            return "再攻略できた " + name.Substring(0, name.LastIndexOf('_')) + "→S5接続の手前 " + FootY().ToString("F0") + "m";
        }
        static bool Regexp(string s, string p) { return System.Text.RegularExpressions.Regex.IsMatch(s, p); }

        // S3：設計データの道と分岐点を使い、出口へ向かう最短の並びを最大6区間進む。
        static string FromS3(Vector3 p)
        {
            Type T = typeof(GirlsFall.S3Pipes.Editor.S3Tests); Call(T, "Begin", 1 / 60f); var L = GirlsFall.S3Pipes.Editor.S3Pipes.Layout(); Func<int[], string> key = n => n[0] + "," + n[1] + "," + n[2]; var dist = new Dictionary<string, int>(); var via = new Dictionary<string, object[]>(); var q = new Queue<string>(); q.Enqueue("8,5,18"); dist["8,5,18"] = 0;
            while (q.Count > 0) { string k = q.Dequeue(); foreach (var e in L.paths) { string m = key(e.b) == k ? key(e.a) : key(e.a) == k && e.t != "D" ? key(e.b) : null; if (m == null || dist.ContainsKey(m)) continue; dist[m] = dist[k] + 1; via[m] = new object[] { e, key(e.b) != k, k }; q.Enqueue(m); } }
            string node = null; float best = 1e9f; GirlsFall.S3Pipes.Editor.PipePath path = null; int at = 0; foreach (var n in L.nodes) { float h = Flat(n.At - p).magnitude, y = Mathf.Abs(n.At.y - p.y); if (y < 1.2f && h < 3.6f && h < best) { best = h; node = key(n.n); } }
            if (node == null) foreach (var e in L.paths) for (int i = 0; i + 1 < e.p.Length; i++) { Vector3 a = e.p[i].At, b = e.p[i + 1].At, ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(.01f, ab.sqrMagnitude)); float d = Vector3.Distance(a + ab * t, p); if (d < best) { best = d; path = e; at = i; } }
            if (node == null && best > 3f) return "経路外 最寄りの道まで" + best.ToString("F1") + "m"; Call(T, "Put", p); Vector3 pos = p; string first = null;
            if (node == null)
            {
                bool back = dist[key(path.a)] < dist[key(path.b)] && path.t != "D"; var pts = (GirlsFall.S3Pipes.Editor.PipePoint[])Call(T, "Points", path, back); int i = back ? pts.Length - 1 - at : at + 1; for (int k = i; k < pts.Length; k++) { first = (string)Call(T, "Move", k == i ? p : pts[k - 1].At, pts[k].At, pts[k].t, path.t == "d", k == i || pts[k - 1].t == "w"); if (first != null) return "止まった 道の途中 " + pts[k].t + " " + first + " " + motor.transform.position.ToString("F1"); } pos = pts[pts.Length - 1].At; node = key(back ? path.a : path.b);
            }
            int steps = 0; for (; steps < 6 && node != "8,5,18"; steps++)
            {
                var v = via[node]; var e = (GirlsFall.S3Pipes.Editor.PipePath)v[0]; bool back = (bool)v[1]; var pts = (GirlsFall.S3Pipes.Editor.PipePoint[])Call(T, "Points", e, back); var n = L.nodes.First(m => key(m.n) == node); string r = (string)Call(T, "Cross", n, pos, pts[0].At) ?? (string)Call(T, "Link", e, back); if (r != null) return "止まった 区間" + e.t + " " + r; pos = pts[pts.Length - 1].At; node = (string)v[2];
            }
            return "再攻略できた 出口側へ" + steps + "区間" + (node == "8,5,18" ? "（S3出口に到達）" : "、出口まで残り" + dist[node] + "区間") + " " + FootY().ToString("F0") + "m";
        }

        public static string Reclimb(string name)
        {
            Prepare(); var rows = File.ReadAllLines(Out + "falls_" + name + ".tsv").Select(l => l.Split('\t')).Where(q => q[3] == "3" && q[8] != "-" && q[5].StartsWith("S") && V(q[7]).y - V(q[8]).y > 8).Select(q => new { to = q[5], from = q[0], p = V(q[8]) }).GroupBy(q => new Vector3(Mathf.Round(q.p.x / 4), Mathf.Round(q.p.y / 2), Mathf.Round(q.p.z / 4))).Select(g => g.First()).ToList(); var log = new StringBuilder(); string file = Out + "reclimb_" + name + ".tsv"; File.Delete(file);
            Work("S5S6.Test", rows, j =>
            {
                field.SetClock(3); motor.Teleport(j.p + Vector3.up * .05f, Quaternion.identity); for (int k = 0; k < 20; k++) S4CakeTests.Step(Vector3.zero, false, false); var on = Under(); string g = on ? Group(on) : "", r;
                try { r = g == "S5" || g == "S6" ? FromS5S6(on, j.p) : g == "S4" ? FromS4(on, j.p) : g == "S3" ? FromS3(j.p) : g == "S2" ? "S2の既存足場" : "立てない"; } catch (Exception e) { r = "試験エラー " + (e.InnerException ?? e).Message; }
                log.Append(j.from + "\t" + j.to + "\t" + (on ? on.name : "-") + "\t" + j.p.ToString("F1") + "\t" + r + "\n");
            }, () => File.WriteAllText(file, log.ToString())); return "着地点" + rows.Count;
        }
        static Vector3 V(string s) { var a = s.Trim('(', ')').Split(',').Select(float.Parse).ToArray(); return new Vector3(a[0], a[1], a[2]); }
    }
}
