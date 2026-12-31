using System.Collections.Generic;
using System.Linq;
using System.Text;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.RotatingCakes.Editor
{
    public static partial class S4CakeTests
    {
        static string Foot() { var h = Physics.RaycastAll(motor.transform.position + Vector3.up * .3f, Vector3.down, .8f, ~0, QueryTriggerInteraction.Ignore).Where(q => !q.collider.transform.IsChildOf(motor.transform)).OrderBy(q => q.distance).FirstOrDefault(); return h.collider ? AnimationUtility.CalculateTransformPath(h.collider.transform, null) : "なし"; }
        // 静止した足場から次の足場へ。グミは踏めば自動で跳ねる。
        static string Static(Vector3 to, float half, bool jumpNeeded)
        {
            bool jumped = false; int rest = 0; Vector3 from = motor.transform.position; for (float t = 0; t < 6; t += dt)
            {
                if (jumped && motor.IsGrounded && ++rest > 6) { jumped = false; rest = 0; }
                Vector3 p = motor.transform.position, d = Flat(to - p); bool press = false; if (motor.IsGrounded && Mathf.Abs(p.y - to.y) < .3f && d.magnitude < half) { for (int i = 0; i < 6; i++) Step(Vector3.zero, false, false); return null; }
                if (jumpNeeded && !jumped && motor.IsGrounded) { RaycastHit h; Vector3 ahead = p + d.normalized * .16f; press = Physics.Raycast(p + Vector3.up * .35f, d.normalized, .5f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(ahead + Vector3.up * .3f, Vector3.down, out h, .7f, ~0, QueryTriggerInteraction.Ignore) || h.point.y > p.y + .25f || d.magnitude < half + .9f; if (press) jumped = true; }
                Step(d.magnitude < .06f ? Vector3.zero : d, press, false); if (motor.transform.position.y < Mathf.Min(from.y, to.y) - 2) return "落下 " + motor.transform.position.ToString("F1");
            } return "時間切れ " + motor.transform.position.ToString("F1") + " " + Foot();
        }
        static Vector3 TopOf(Transform t) { var c = t.GetComponentsInChildren<Collider>().OrderByDescending(q => q.bounds.max.y).First().bounds; return new Vector3(c.center.x, c.max.y, c.center.z); }
        static void StandAt(Vector3 p) { motor.Teleport(p + Vector3.up * .08f, Quaternion.identity); falls.ResetTracking(); for (int i = 0; i < 12; i++) Step(Vector3.zero, false, false); }
        static string Gummy(Transform g, Vector3 land)
        {
            var pad = g.GetComponentInChildren<GirlsFall.GummyBounce.GummyBouncePad>(); int n = pad.LaunchCount; Vector3 top = TopOf(g); float peak = 0; bool jumped = false; for (float t = 0; t < 7; t += dt)
            {
                Vector3 p = motor.transform.position; bool up = pad.LaunchCount > n; Vector3 d = Flat((up ? land : top) - p); bool press = !up && !jumped && motor.IsGrounded && d.magnitude < 2.3f; if (press) jumped = true; Step(d.magnitude < .08f ? Vector3.zero : d, press, false); peak = Mathf.Max(peak, motor.transform.position.y);
                if (up && motor.IsGrounded && Mathf.Abs(motor.transform.position.y - land.y) < .3f) { for (int i = 0; i < 6; i++) Step(Vector3.zero, false, false); return null; } if (motor.transform.position.y < top.y - 3) return "落下 発射" + up + " 最高" + peak.ToString("F1");
            } return "時間切れ " + motor.transform.position.ToString("F1") + " " + Foot();
        }
        // S3出口→導入マカロン、終点→既存グミ、S5接続の全手順。
        public static string Ends()
        {
            Begin(1 / 60f); var s = new StringBuilder(); try
            {
                foreach (float c in new[] { 0f, 4, 9, 13 }) { field.SetClock(c); StandAt(new Vector3(80, 225.08f, -160)); var M = Node("M"); string e = Static(Nearest(M, motor.transform.position, 0, 1.2f), .6f, true); s.AppendLine("S3出口→円形 時計" + c + " " + (e ?? "合格") + " 乗った床 " + Foot()); }
                var old = GameObject.Find(S4Cakes.Old).transform; StandAt(Node("E").Top); string g = Gummy(old.Find("GUMMY_2"), TopOf(old.Find("GUMMY_2_CATCH"))); s.AppendLine("終点→既存グミ→238m " + (g ?? "合格"));
                foreach (var id in new[] { "SAFE_02_01", "SAFE_02_02", "SAFE_02_03" }) if (g == null) { g = Static(TopOf(old.Find(id)), .7f, true); s.AppendLine("  続き " + id + " " + (g ?? "合格")); }
                StandAt(Node("E").Top); foreach (var id in new[] { "MALLOW_REST", "MALLOW_RETURN_0", "MALLOW_RETURN_1", "MALLOW_RETURN_2" }) { var t = old.Find(id); if (id == "MALLOW_REST") StandAt(TopOf(t)); else { var e = Static(TopOf(t), .8f, true); s.AppendLine("寄り道の戻り " + id + " " + (e ?? "合格")); if (e != null) break; } } { var e = Static(Nearest(Node("E"), motor.transform.position, 0, .8f), .5f, true); s.AppendLine("寄り道→終点 " + (e ?? "合格")); }
                var link = GameObject.Find(S4Cakes.LinkGroup).transform; StandAt(new Vector3(94, 274, -76)); string r = null; for (int i = 1; i <= 5 && r == null; i++) { r = Gummy(link.Find("LINK_GUMMY_" + i), TopOf(link.Find("LINK_CATCH_" + i))); s.AppendLine("S5接続 グミ" + i + " " + (r ?? "合格 " + motor.transform.position.y.ToString("F1") + "m")); }
                for (int i = 1; r == null && link.Find("LINK_STEP_" + i); i++) { r = Static(TopOf(link.Find("LINK_STEP_" + i)), .7f, true); s.AppendLine("S5接続 足場" + i + " " + (r ?? "合格")); } if (r == null) { r = Static(new Vector3(90, 305, -15.6f), .8f, true); s.AppendLine("S5入口 " + (r ?? "合格") + " " + Foot()); }
            }
            finally { End(); } return s.ToString();
        }
        // 設計にない組み合わせを全時刻で試し、大幅な近道がないか調べる。
        public static string Skips(int part, int parts, float sample)
        {
            Begin(1 / 60f); var s = new StringBuilder(); int tried = 0; try
            {
                var pairs = new List<CakeNode[]>(); foreach (var a in L.nodes) foreach (var b in L.nodes) { if (a == b || b.y < a.y - .1f || L.links.Any(k => k.a == a.id && k.b == b.id || k.a == b.id && k.b == a.id) || b.y - a.y > 2.12f) continue; float ra = a.kind == "slice" || a.kind == "round" ? a.radius : 3.9f, rb = b.kind == "slice" ? b.radius : 3.9f; if (Flat(b.Top - a.Top).magnitude - ra - rb < 5.2f) pairs.Add(new[] { a, b }); }
                for (int i = part; i < pairs.Count; i += parts) { var a = pairs[i][0]; var b = pairs[i][1]; float period = Mathf.Max(a.kind == "slice" ? a.period : 1, b.kind == "slice" ? b.period : 1) * (a.kind == "slice" && b.kind == "slice" && a.period != b.period ? 3 : 1); int n = Mathf.RoundToInt(period / sample), ok = 0; for (int k = 0; k < n; k++) foreach (float off in a.kind == "slice" ? new[] { -.5f, .5f } : new[] { 0f }) { tried++; if (Place(a, b, off, true, k * sample) && Hop(a, b, true) == null) { ok++; break; } } if (ok > 0) s.AppendLine("  " + a.id + "→" + b.id + " 段差" + (b.y - a.y).ToString("F1") + " 可能 " + (100 * ok / n) + "%"); }
                return "設計外の接続 " + pairs.Count + "組のうち担当 " + (pairs.Count + parts - 1 - part) / parts + "組 試行" + tried + "\n" + s;
            }
            finally { End(); }
        }
        // 各床の縁から落ち、着地先・報酬・抜け出せるかを調べる。
        public static string Falls()
        {
            Begin(1 / 60f); var where = new Dictionary<string, int>(); int all = 0, bad = 0, wrong = 0, stuck = 0; var note = new StringBuilder(); try
            {
                foreach (var n in L.nodes) for (int k = 0; k < 4; k++)
                {
                    field.SetClock(k * 2.3); Vector3 inside = Nearest(n, n.Top + Quaternion.Euler(0, k * 90, 0) * Vector3.forward * 3, field.Clock, .5f); StandAt(inside); if (!On(n)) { bad++; note.Append(n.id + "に立てない "); continue; } likes.RestoreBalance(0); Vector3 dir = Quaternion.Euler(0, k * 90, 0) * Vector3.forward; float y0 = motor.transform.position.y; bool left = false; int i = 0; all++; int peak = 0;
                    for (; i < 1800; i++) { Step(left ? Vector3.zero : dir, false, false); peak = Mathf.Max(peak, likes.ExpectedLikes); if (y0 - motor.transform.position.y > 1) left = true; if (left && motor.IsGrounded) break; } if (i >= 1800) { stuck++; note.Append(n.id + "着地せず "); continue; }
                    string f = Foot().Split('/')[0] == "CandyKingdom_Area01_Graybox" ? Foot().Split('/')[1] : Foot().Split('/')[0]; float drop = y0 - motor.transform.position.y; for (int j = 0; j < 20; j++) Step(Vector3.zero, false, false); int c; where.TryGetValue(f, out c); where[f] = c + 1; if (Mathf.Abs(likes.Balance - drop) > 2.2f) { wrong++; note.Append(n.id + " 落差" + drop.ToString("F1") + "に報酬" + likes.Balance + " "); }
                }
            }
            finally { End(); } return "縁からの落下 " + all + "回: 着地先 " + string.Join("、", where.Select(w => w.Key + " " + w.Value).ToArray()) + " / 着地せず " + stuck + " / 報酬のずれ " + wrong + " / 立てない " + bad + "\n" + note;
        }
        // 静止ジャンプの流され方と、動く床の上での歩行・報酬。
        public static string Takeoff()
        {
            Begin(1 / 60f); var s = new StringBuilder(); try { foreach (var id in new[] { "A1", "B1", "C1" }) { var n = Node(id); field.SetClock(2); var f = node[id].GetComponent<RotatingCakeFloor>(); StandAt(node[id].TransformPoint(0, 0, 3)); likes.RestoreBalance(0); Vector3 a = motor.transform.position; float v = f.VelocityAt(a).magnitude; Step(Vector3.zero, true, false); float peak = 0; int air = 0; for (; air < 90; air++) { Step(Vector3.zero, false, false); peak = Mathf.Max(peak, motor.transform.position.y - a.y); if (motor.IsGrounded) break; } s.AppendLine(id + " 床の速さ" + v.ToString("F2") + "m/秒 静止ジャンプ高さ" + peak.ToString("F2") + "m 空中の水平移動" + Flat(motor.transform.position - a).magnitude.ToString("F2") + "m 着地 " + (On(n) ? "同じ床" : "床の外") + " いいね" + likes.Balance); } } finally { End(); } return s.ToString();
        }
        // 床同士の貫通、横から来た床との接触、床の下からの頭打ち、空中・よじ登り中のセーブ、ポーズ、スタートへ戻る。
        public static string Extra()
        {
            Begin(1 / 60f); var s = new StringBuilder(); var save = motor.gameObject.AddComponent<AutoSaveController>(); save.enabled = false; SaveDataManager.UseStorageForTests(System.IO.Path.GetFullPath("Library/S4CakesTestSave")); try
            {
                // 静止床の縁で1周待ち、横を通る床に押される・埋まる・落とされることがないか。
                foreach (var id in new[] { "R1", "R2", "E", "M" }) { var n = Node(id); int bad = 0; float moved = 0; for (int k = 0; k < 8; k++) { Vector3 p = Nearest(n, n.Top + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 5, 0, .3f); field.SetClock(0); StandAt(p); if (!On(n)) continue; Vector3 l = node[id].InverseTransformPoint(motor.transform.position); for (int i = 0; i < 960; i++) Step(Vector3.zero, false, false); moved = Mathf.Max(moved, (node[id].InverseTransformPoint(motor.transform.position) - l).magnitude); if (!On(n)) bad++; } s.AppendLine(id + " の縁で16秒待機: 落とされた " + bad + "/8 最大のずれ " + moved.ToString("F2") + "m"); }
                // 回る床が来る場所に立てる物はないので、床の下から跳んで頭を打つ場合と、側面へ落ちる場合を見る。
                { int tries = 0, end = 0, deep = 0; float worst = 0; long frames = 0; var cc = motor.Controller; foreach (var n in L.nodes.Where(q => q.kind == "slice")) for (int k = 0; k < 16; k++) { field.SetClock(k * .77); var t = node[n.id]; var c = t.GetComponent<Collider>(); motor.Teleport(n.Top + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * (k % 3 == 0 ? 1.8f : 2.9f) + Vector3.down * (k % 4 == 0 ? 3.4f : k % 4 == 1 ? 2.2f : k % 4 == 2 ? 1.1f : .5f), Quaternion.identity); { Vector3 d0; float e0; if (Physics.ComputePenetration(cc, cc.transform.position, cc.transform.rotation, c, t.position, t.rotation, out d0, out e0)) continue; } motor.RestoreRuntimeState(motor.transform.position, Quaternion.identity, Vector3.zero, 7, false); falls.ResetTracking(); tries++; bool hit = false; for (int i = 0; i < 150; i++) { Step(Vector3.zero, false, false); Vector3 d; float e; if (Physics.ComputePenetration(cc, cc.transform.position, cc.transform.rotation, c, t.position, t.rotation, out d, out e)) { worst = Mathf.Max(worst, e); if (e > .1f) { frames++; hit = true; } } } if (hit) deep++; if (motor.transform.position.y < n.y - 5 || motor.IsGrounded) end++; } s.AppendLine("空中で床の下・側面に当たる " + tries + "回: 0.1m以上めり込んだ " + deep + "回（計" + frames + "コマ、最大" + worst.ToString("F2") + "m） / 抜けて落下か着地 " + end); }
                // 空中のセーブ
                field.SetClock(20); StandAt(node["B2"].TransformPoint(0, 0, 3)); Step(Vector3.zero, true, false); for (int i = 0; i < 12; i++) Step(Vector3.zero, false, false); { var st = JsonUtility.FromJson<PlayerSaveState>(JsonUtility.ToJson(save.Capture())); st.sceneName = GameSession.GameplayScene; Vector3 p = motor.transform.position; double c = field.Clock; for (int i = 0; i < 200; i++) Step(Vector3.forward, false, false); save.Restore(st); s.Append("空中のセーブ 有効" + st.IsValid() + " 位置の差" + (motor.transform.position - p).magnitude.ToString("F3") + "m 時計の差" + (field.Clock - c).ToString("F3")); for (int i = 0; i < 60; i++) Step(Vector3.zero, false, false); s.AppendLine(" その後 " + (On(Node("B2")) ? "同じ床に着地" : "床の外 " + motor.transform.position.ToString("F1")) + " いいね" + likes.Balance); }
                // よじ登り中のセーブ：高難度の飛び移りを走らせ、つかまった瞬間に保存する。
                { var a = Node("C1"); var b = Node("C2"); PlayerSaveState st = null; Vector3 p = Vector3.zero; for (int k = 0; k < 50 && st == null; k++) { OnStep = () => { if (st == null && motor.IsLedgeClimbing) { st = JsonUtility.FromJson<PlayerSaveState>(JsonUtility.ToJson(save.Capture())); p = motor.transform.position; } }; if (Place(a, b, .5f, true, k * .2)) Hop(a, b, true); } OnStep = null; if (st == null) s.AppendLine("よじ登り中のセーブ 再現できず"); else { st.sceneName = GameSession.GameplayScene; save.Restore(st); s.Append("よじ登り中のセーブ 有効" + st.IsValid() + " 位置の差" + (motor.transform.position - p).magnitude.ToString("F3") + "m よじ登り継続" + motor.IsLedgeClimbing); for (int i = 0; i < 240; i++) { Step(Vector3.zero, false, false); if (motor.IsGrounded) break; } s.AppendLine(" その後 " + (On(b) ? "C2の上" : "落下中か床の外 " + motor.transform.position.ToString("F1"))); } }
                var menu = Object.FindFirstObjectByType<GameplayMenuController>(); StandAt(node["A4"].TransformPoint(0, 0, 3)); likes.RestoreBalance(5); if (menu) { menu.Pause(true); bool z = Time.timeScale == 0; menu.RequestReturnToStart(); bool ok = menu.ConfirmReturnToStart(); s.AppendLine("ポーズ " + z + " / スタートへ戻る " + ok + " 位置 " + motor.transform.position.ToString("F1") + " 再開後の時間 " + Time.timeScale + " いいね" + likes.Balance); for (int i = 0; i < 30; i++) Step(Vector3.zero, false, false); s.AppendLine("  戻った後 接地" + motor.IsGrounded + " 乗っている回転床 " + (field.Riding ? field.Riding.name : "なし")); }
            }
            finally { OnStep = null; Object.DestroyImmediate(save); End(); } return s.ToString();
        }
        // 回転床の上・空中・よじ登り中に保存し、時計を進めてから読み込む。本番のセーブは使わない。
        public static string SaveLoad()
        {
            Begin(1 / 60f); SaveDataManager.UseStorageForTests(System.IO.Path.GetFullPath("Library/S4CakesTestSave")); var s = new StringBuilder(); var save = motor.gameObject.AddComponent<AutoSaveController>(); save.enabled = false; try
            {
                foreach (var id in new[] { "M", "A4", "B2", "C3", "R1" })
                {
                    var n = Node(id); field.SetClock(123.4); StandAt(node[id].TransformPoint(n.kind == "rest" ? new Vector3(1, 0, 1) : new Vector3(.2f, 0, 2.6f))); Vector3 local = node[id].InverseTransformPoint(motor.transform.position); var state = JsonUtility.FromJson<PlayerSaveState>(JsonUtility.ToJson(save.Capture())); state.sceneName = GameSession.GameplayScene; bool valid = state.IsValid(); double clock = field.Clock;
                    field.SetClock(clock + 6.7); motor.Teleport(new Vector3(80, 226, -160), Quaternion.identity); save.Restore(state); for (int i = 0; i < 30; i++) Step(Vector3.zero, false, false); s.AppendLine(id + " 有効" + valid + " 時計の差" + (field.Clock - clock - .5).ToString("F3") + "秒 床の上のずれ" + (node[id].InverseTransformPoint(motor.transform.position) - local).magnitude.ToString("F3") + "m " + (On(n) ? "同じ床で再開" : "床の外 " + Foot()) + " いいね" + likes.Balance);
                }
                var o = JsonUtility.FromJson<PlayerSaveState>("{\"schemaVersion\":1,\"position\":{\"x\":80,\"y\":225.2,\"z\":-160},\"rotation\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1},\"grounded\":true}"); bool ok = o.IsValid(); save.Restore(o); for (int i = 0; i < 20; i++) Step(Vector3.zero, false, false); s.AppendLine("項目のない古いセーブ 有効" + ok + " 位置 " + motor.transform.position.ToString("F1") + " 接地" + motor.IsGrounded);
            }
            finally { Object.DestroyImmediate(save); End(); } return s.ToString();
        }
    }
}
