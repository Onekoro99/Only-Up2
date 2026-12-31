using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OnlyUpPrototype;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GirlsFall.S3Pipes.Editor
{
    // 再生中に呼ぶ検証。設計データの道を、実際の移動・ジャンプ・よじ登りの処理でたどる。
    public static class S3Tests
    {
        static PrototypePlayerMotor motor; static FallTracker falls; static LikesSystem likes; static LedgeClimbController ledge; static ThirdPersonOrbitCamera orbit; static PipeLayout L; static float dt = 1 / 60f; static float clock;
        static void Begin(float step) { dt = step; motor = Object.FindFirstObjectByType<PrototypePlayerMotor>(); falls = motor.GetComponent<FallTracker>(); likes = motor.GetComponent<LikesSystem>(); ledge = motor.GetComponent<LedgeClimbController>(); orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); L = S3Pipes.Layout(); clock = 0; }
        static void Step(Vector2 move, bool jump, bool dash) { motor.Simulate(move, jump, dt, dash); falls.Sample(motor.IsGrounded, motor.VerticalSpeed); likes.Tick(dt); clock += dt; }
        static void Put(Vector3 p) { motor.Teleport(p + Vector3.up * .15f, Quaternion.identity); falls.ResetTracking(); for (int i = 0; i < 30; i++) Step(Vector2.zero, false, false); }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        // 1区間を進む。typeは設計データの渡りの種類。
        static string Move(Vector3 from, Vector3 to, string type, bool dash, bool fromPipe = false)
        {
            Vector3 dir = Flat(to - from).normalized; float rise = to.y - from.y; bool jumpy = (type == "g" || type == "d" || type == "k" || ((type == "J" || type == "C") && rise > .5f)) && rise > -.8f; bool jumped = false; int climbs = ledge.CompletedCount; float edge = type == "k" && !fromPipe ? .8f : -.12f; if ((type == "J" || type == "C") && rise < -.5f) to += dir * .7f;
            for (float t = 0; t < 14; t += dt)
            {
                Vector3 p = motor.transform.position, d = Flat(to - p); if (motor.IsGrounded && d.magnitude < .3f && Mathf.Abs(p.y - to.y) < .5f) return null; if (p.y < Mathf.Min(from.y, to.y) - 3f) return "落下";
                if (d.magnitude > .02f) orbit.transform.rotation = Quaternion.LookRotation(d); bool press = false;
                if (jumpy && motor.IsGrounded && !motor.IsLedgeClimbing)
                {
                    float along = Vector3.Dot(p - from, dir);
                    if (type == "g" || type == "d") press = !jumped && along >= edge; else if (type == "k") press = !jumped && along >= edge;
                    else if (type == "J") press = to.y - p.y > .5f && Vector3.Dot(to - p, dir) < 1.55f; else press = to.y - p.y > .5f && Vector3.Dot(to - p, dir) < 1.75f;
                    if (press) jumped = true;
                }
                Step(d.magnitude < .3f && !motor.IsGrounded ? Vector2.zero : Vector2.up, press, dash);
            }
            return "時間切れ（" + (ledge.LastRejection ?? "") + "）";
        }
        static PipeNode Node(int[] n) { return L.nodes.First(m => m.n.SequenceEqual(n)); }
        static PipePoint[] Points(PipePath q, bool back) { if (!back) return q.p; var r = q.p.Reverse().Select(p => new PipePoint { x = p.x, y = p.y, z = p.z, t = p.t }).ToArray(); for (int i = r.Length - 1; i > 0; i--) r[i].t = r[i - 1].t; r[0].t = "w"; return r; }
        static string Link(PipePath q, bool back)
        {
            var p = Points(q, back); for (int i = 1; i < p.Length; i++) { bool dash = q.t == "d"; var e = Move(p[i - 1].At, p[i].At, p[i].t, dash, i == 1 || p[i - 1].t == "w"); if (e != null) return e + " " + i + "/" + (p.Length - 1) + " " + motor.transform.position.ToString("F1"); } return null;
        }
        // 足場の上を、柱を避けて次の道の始まりまで歩く。
        static string Cross(PipeNode n, Vector3 a, Vector3 b)
        {
            Vector3 da = Flat(a - n.At).normalized, db = Flat(b - n.At).normalized; var via = new List<Vector3>();
            if (n.kind == "bend") { Vector3 c = n.At + da * 4 + db * 4; for (int i = 1; i < 6; i++) { float t = i / 6f * Mathf.PI / 2; via.Add(c - db * 4 * Mathf.Cos(t) - da * 4 * Mathf.Sin(t)); } }
            else if (Vector3.Dot(da, db) < -.5f && (n.kind == "plat" || n.kind == "big")) via.Add(n.At + Vector3.Cross(Vector3.up, da) * 2.1f);
            via.Add(b); Vector3 from = a; foreach (var v in via) { var e = Move(from, v, "w", false); if (e != null) return "足場の上で" + e; from = v; } return null;
        }
        // すべての区間を1つずつ、行きと戻りで試す。
        public static string Links(int band, float step)
        {
            Begin(step); var s = new StringBuilder(); int ok = 0, all = 0; foreach (var q in L.paths.Where(q => q.band == band)) foreach (bool back in new[] { false, true }) { if (back && q.t == "D") continue; all++; Put(Points(q, back)[0].At); var e = Link(q, back); if (e == null) ok++; else s.AppendLine("  不合格 " + q.Name + (back ? " 戻り" : "") + " " + q.t + " " + e); }
            return "区間ごと（" + Mathf.RoundToInt(1 / step) + "fps）: " + ok + "/" + all + "\n" + s;
        }
        // 節点の並びを通しで進む。
        public static string Route(string name, int[][] nodes, float step, Vector3 start)
        {
            Begin(step); long before = likes.Balance; Put(start); Vector3 at = start; for (int i = 0; i + 1 < nodes.Length; i++)
            {
                bool back = false; var q = L.paths.FirstOrDefault(p => p.a.SequenceEqual(nodes[i]) && p.b.SequenceEqual(nodes[i + 1])); if (q == null) { q = L.paths.First(p => p.b.SequenceEqual(nodes[i]) && p.a.SequenceEqual(nodes[i + 1])); back = true; }
                var pts = Points(q, back); var e = i == 0 ? Move(at, Node(nodes[0]).At, "w", false) ?? Move(Node(nodes[0]).At, pts[0].At, "w", false) : Cross(Node(nodes[i]), at, pts[0].At); if (e == null) e = Link(q, back); if (e != null) return "不合格 " + name + "：" + q.Name + " " + q.t + " " + e; at = pts[pts.Length - 1].At;
            }
            return "合格 " + name + "：" + (nodes.Length - 1) + "区間を" + clock.ToString("F0") + "秒で通過、高さ " + motor.transform.position.y.ToString("F1") + "m、いいね！の増加 " + (likes.Balance - before);
        }
        // 道の途中から横へ落ちて、どこに着くかを調べる。
        public static string Falls(int band, float steer = 0f)
        {
            Begin(1 / 60f); var kinds = new Dictionary<string, int>(); int stuck = 0, all = 0, wrong = 0; float max = 0; foreach (var q in L.paths.Where(q => q.band == band)) foreach (int side in new[] { -1, 1 })
            {
                Vector3 a = q.p[0].At, b = q.p[1].At, dir = Flat(b - a).normalized, mid = (a + b) / 2, off = Vector3.Cross(Vector3.up, dir) * side; Put(mid); if (!motor.IsGrounded) continue; long money = likes.Balance; float y0 = motor.transform.position.y; orbit.transform.rotation = Quaternion.LookRotation(off); bool left = false; int i = 0;
                for (; i < 1200; i++) { Step(left ? new Vector2(0, -steer) : Vector2.up, false, false); if (!motor.IsGrounded && y0 - motor.transform.position.y > 1.3f) left = true; if (left && motor.IsGrounded) break; } all++; if (i >= 1200) { stuck++; continue; }
                for (int k = 0; k < 20; k++) Step(Vector2.zero, false, false); float y = motor.transform.position.y, drop = y0 - y; max = Mathf.Max(max, drop); string where = y > 128 ? "S3の下の層" : y > 5 ? "S2・S1の構造物" : "地上"; int n; kinds.TryGetValue(where, out n); kinds[where] = n + 1; if (drop > 6 && likes.Balance <= money && y > 5) wrong++;
            }
            return (steer > 0 ? "落下中に戻る操作あり " : "操作なし ") + "横へ落下 " + all + "回: " + string.Join("、", kinds.Select(k => k.Key + " " + k.Value).ToArray()) + " / 着地しない " + stuck + " / 最大落差 " + max.ToString("F0") + "m / 報酬なし " + wrong;
        }
        // 迷宮の中へ落ちた場所から、歩くかジャンプで抜け出せるか。
        public static string Trapped(int band)
        {
            Begin(1 / 60f); int inside = 0, bad = 0; var where = new List<string>(); foreach (var q in L.paths.Where(q => q.band == band)) foreach (int side in new[] { -1, 1 }) foreach (float back in new[] { 0f, .5f, 1f })
            {
                Vector3 a = q.p[0].At, b = q.p[1].At, off = Vector3.Cross(Vector3.up, Flat(b - a).normalized) * side; Put((a + b) / 2); if (!motor.IsGrounded) continue; float y0 = motor.transform.position.y; orbit.transform.rotation = Quaternion.LookRotation(off); bool left = false; int i = 0;
                for (; i < 1200; i++) { Step(left ? new Vector2(0, -back) : Vector2.up, false, false); if (y0 - motor.transform.position.y > 1.3f) left = true; if (left && motor.IsGrounded) break; } if (motor.transform.position.y < 128) continue; inside++; Vector3 land = motor.transform.position; bool free = false;
                for (int k = 0; k < 8 && !free; k++) { motor.Teleport(land, Quaternion.identity); orbit.transform.rotation = Quaternion.Euler(0, k * 45, 0); for (int j = 0; j < 90 && !free; j++) { Step(Vector2.up, j == 40, false); free = Flat(motor.transform.position - land).magnitude > 2f; } } if (!free) { bad++; where.Add(land.ToString("F1")); }
            }
            return "迷宮内へ落下 " + inside + "回: 抜け出せない " + bad + " " + string.Join(" ", where.ToArray());
        }
        // 出口の足場から、S4の足場を順番に渡れるか。
        public static string ToS4(int count)
        {
            Begin(1 / 60f); Put(new Vector3(80, 225.08f, -157)); Vector3 at = motor.transform.position; for (int n = 1; n <= count; n++)
            {
                var g = GameObject.Find("S4_A2_Playable_Static").transform.Find("SAFE_00_" + n.ToString("00")); var bs = g.GetComponentInChildren<Collider>().bounds; Vector3 to = new Vector3(bs.center.x, bs.max.y, bs.center.z); Vector3 dir = Flat(to - at).normalized; bool done = false; int wait = 0;
                for (int i = 0; i < 600 && !done; i++) { Vector3 p = motor.transform.position, d = Flat(to - p); orbit.transform.rotation = Quaternion.LookRotation(d); bool jump = motor.IsGrounded && ++wait > 5 && p.y < to.y - .2f && d.magnitude < Flat(bs.extents).x + 1.6f; Step(d.magnitude < .2f ? Vector2.zero : Vector2.up, jump, false); if (p.y < 220) return "不合格 S4の" + n + "つ目の手前で落下 " + p.ToString("F1"); done = motor.IsGrounded && Mathf.Abs(motor.transform.position.y - to.y) < .25f && d.magnitude < .6f; }
                if (!done) return "不合格 S4の" + n + "つ目 " + motor.transform.position.ToString("F1"); at = motor.transform.position;
            }
            return "合格 出口からS4の足場を" + count + "個渡れる：" + at.ToString("F1");
        }
        // 道の上のカメラ：障害物に近づきすぎる場所を数える。
        public static string Cam(int band)
        {
            Begin(1 / 60f); var cam = orbit.GetComponentInChildren<Camera>() ?? Camera.main; int bad = 0, all = 0; float min = 99; foreach (var q in L.paths.Where(q => q.band == band)) foreach (var p in new[] { q.p[0].At, (q.p[0].At + q.p[1].At) / 2 }) for (int y = 0; y < 360; y += 45)
            {
                S3Play.View(p, y, 0); float d = Vector3.Distance(cam.transform.position, motor.transform.position + Vector3.up * 1.2f); all++; min = Mathf.Min(min, d); if (d < 1.5f) bad++;
            }
            return "カメラ " + all + "通り: 1.5m未満まで近づいた " + bad + " / 最短 " + min.ToString("F1") + "m";
        }
        // 柱のある足場で、柱の周り8方向に立ち、カメラを8方向へ向けて見え方を調べる。
        public static string ColumnCam()
        {
            Begin(1 / 60f); var fade = Object.FindFirstObjectByType<CandyColumnFade>(); string r = ""; int layer = LayerMask.NameToLayer(S3Pipes.ColumnLayer);
            foreach (float far in new[] { 2.1f, 2.5f, 3f, 4f })
            {
                int all = 0, hid = 0, near = 0, blocked = 0; float min = 99; var where = new List<string>(); foreach (var n in L.nodes.Where(n => (n.n[0] + n.n[1]) % 2 == 0)) for (int side = 0; side < 360; side += 45)
                {
                    Vector3 at = n.At + Quaternion.Euler(0, side, 0) * Vector3.forward * far; RaycastHit floor; if (!Physics.Raycast(at + Vector3.up * .8f, Vector3.down, out floor, 1.2f) || floor.normal.y < .8f) continue; if (Physics.CheckSphere(at + Vector3.up * 1f, .27f)) continue; if (!Physics.Raycast(at + Vector3.up * .5f, Quaternion.Euler(0, side, 0) * Vector3.back, far, 1 << layer)) continue;
                    for (int y = 0; y < 360; y += 45)
                    {
                        S3Play.View(floor.point - Vector3.up * .1f, y, 0); if (fade) fade.Tick(1f); Vector3 eye = orbit.transform.position, body = motor.transform.position + Vector3.up * 1.2f; float d = Vector3.Distance(eye, body); all++; min = Mathf.Min(min, d); if (orbit.IsPlayerHidden) hid++; if (d < 1.5f) { near++; if (where.Count < 3) where.Add(floor.point.ToString("F0") + "向き" + y); }
                        if (Physics.RaycastAll(body, eye - body, d).Any(h => !h.collider.transform.IsChildOf(motor.transform) && !(fade && h.collider.gameObject.layer == layer && h.collider.transform.parent.GetComponentsInChildren<Renderer>().All(q => fade.IsFaded(q))))) blocked++;
                    }
                }
                r += "柱から" + far + "m " + all + "通り: 消える " + hid + " / 1.5m未満 " + near + " / 最短 " + min.ToString("F1") + "m / さえぎられたまま " + blocked + " " + string.Join(" ", where.ToArray()) + "\n";
            }
            return r;
        }
        // 再生中だけ、全体の設計を仮に組んで試す。シーンには保存しない。
        public static string PreviewAll()
        {
            if (!Application.isPlaying) return "再生中だけ使えます"; var old = GameObject.Find(S3Pipes.Group); if (old) old.SetActive(false); return S3Pipes.Stats(S3Pipes.Assemble(3, null, "S3_FullPreview"));
        }
        // 入口から出口まで、指定した種類の道だけで最短の並びを探す。
        public static int[][] Find(string kinds)
        {
            L = S3Pipes.Layout(); Func<int[], string> key = n => string.Join(",", n.Select(i => i.ToString()).ToArray()); var from = new Dictionary<string, int[]>(); var start = N(0, 0, 0); var queue = new Queue<int[]>(); queue.Enqueue(start); from[key(start)] = null;
            while (queue.Count > 0) { var n = queue.Dequeue(); foreach (var q in L.paths.Where(q => kinds.Contains(q.k))) { int[] m = q.a.SequenceEqual(n) ? q.b : q.b.SequenceEqual(n) && q.t != "D" ? q.a : null; if (m == null || from.ContainsKey(key(m))) continue; from[key(m)] = n; queue.Enqueue(m); } }
            var list = new List<int[]>(); for (var n = N(8, 5, 18); n != null; n = from[key(n)]) list.Add(n); list.Reverse(); return list.ToArray();
        }
        static int[] N(int c, int r, int l) { return new[] { c, r, l }; }
        public static readonly int[][] RouteA = { N(0,0,0), N(1,0,0), N(2,0,0), N(3,0,1), N(3,1,1), N(3,2,1), N(2,2,1), N(2,1,2), N(1,1,2), N(1,2,2), N(1,3,2), N(2,3,2), N(3,3,2), N(4,3,3), N(4,2,3), N(5,2,3), N(6,2,4) };
        public static readonly int[][] RouteB = { N(0,0,0), N(0,1,0), N(0,2,0), N(1,2,0), N(2,2,1), N(2,1,2), N(3,1,2), N(4,1,3), N(4,2,3), N(5,2,3), N(6,2,4) };
    }
}
