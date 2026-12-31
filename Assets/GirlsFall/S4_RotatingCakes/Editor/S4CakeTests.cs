using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OnlyUpPrototype;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GirlsFall.RotatingCakes.Editor
{
    // 再生中に呼ぶ検証。床・移動・ジャンプ・よじ登り・落下・いいね！の本物の処理を、決まった刻みで進める。
    // 自動操作は「跳べる時刻」を知っている機械であり、人の初見プレイの代わりにはならない。
    public static partial class S4CakeTests
    {
        public const string Out = "Captures/S4_RotatingCakes/";
        public static PrototypePlayerMotor motor; public static FallTracker falls; public static LikesSystem likes; static LedgeClimbController ledge; static ThirdPersonOrbitCamera orbit; public static RotatingCakeField field; static GroundContactProbe probe;
        static CakeLayout L; static Dictionary<string, Transform> node; public static float dt = 1 / 60f; public static Action OnStep; public static int jumps; public const float Grid = .1f; // 着地できる時刻を調べる刻み（秒）
        [Serializable] public class Window { public string link, route; public bool dash; public float angle, period, open, longest, worstWait, rise; public float[] ok; }
        [Serializable] public class Windows { public Window[] list; }

        public static void Begin(float step)
        {
            if (!Application.isPlaying) throw new Exception("再生中だけ使えます"); dt = step; motor = Object.FindFirstObjectByType<PrototypePlayerMotor>(); falls = motor.GetComponent<FallTracker>(); likes = motor.GetComponent<LikesSystem>(); ledge = motor.GetComponent<LedgeClimbController>(); orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); field = Object.FindFirstObjectByType<RotatingCakeField>();
            motor.enabled = field.enabled = orbit.enabled = false; L = S4Cakes.Layout(); node = L.nodes.ToDictionary(n => n.id, n => field.transform.Cast<Transform>().First(t => t.name.EndsWith("_" + n.id))); field.Tick(.001f); probe = motor.GetComponent<GroundContactProbe>(); jumps = 0;
        }
        public static void End() { motor.enabled = falls.enabled = likes.enabled = field.enabled = orbit.enabled = true; }
        public static void Step(Vector3 dir, bool jump, bool dash)
        {
            field.Tick(dt); dir.y = 0; if (dir.sqrMagnitude > 1e-6f) orbit.transform.rotation = Quaternion.LookRotation(dir); if (jump) jumps++; motor.Simulate(dir.sqrMagnitude > 1e-6f ? Vector2.up : Vector2.zero, jump, dt, dash); falls.Sample(motor.IsGrounded, motor.VerticalSpeed); likes.Tick(dt); if (OnStep != null) OnStep();
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public static CakeNode Node(string id) { return L.Get(id); }
        static bool Turning(CakeNode n) { return n.kind == "slice"; }
        static Quaternion RotAt(CakeNode n, double time) { var f = node[n.id].GetComponent<RotatingCakeFloor>(); return f && n.kind == "slice" ? Quaternion.Euler(0, f.AngleAt(time), 0) : node[n.id].rotation; }
        // 床nの内側（縁からmargin）で、ワールド点pに一番近い点。
        public static Vector3 Nearest(CakeNode n, Vector3 p, double time, float margin)
        {
            Quaternion q = RotAt(n, time); Vector3 l = Quaternion.Inverse(q) * Flat(p - n.Top); if (n.kind == "round") return n.Top + Flat(p - n.Top).normalized * Mathf.Min(Flat(p - n.Top).magnitude, n.radius - margin);
            if (n.kind != "slice") return n.Top + q * new Vector3(Mathf.Clamp(l.x, -S4Cakes.RestShort / 2 + margin, S4Cakes.RestShort / 2 - margin), 0, Mathf.Clamp(l.z, -S4Cakes.RestLong / 2 + margin, S4Cakes.RestLong / 2 - margin));
            Vector3 best = Vector3.zero; float d = 1e9f; for (int i = 0; i <= 10; i++) { float r = Mathf.Lerp(1.3f, n.radius - margin, i / 10f), half = Mathf.Max(0, n.angle / 2 - Mathf.Asin(Mathf.Min(1, margin / r)) * Mathf.Rad2Deg); for (int k = -6; k <= 6; k++) { Vector3 c = Quaternion.Euler(0, half * k / 6, 0) * Vector3.forward * r; float e = (c - l).sqrMagnitude; if (e < d) { d = e; best = c; } } }
            return n.Top + q * best;
        }
        static bool Inside(CakeNode n, Vector3 p) { RaycastHit h; return node[n.id].GetComponent<Collider>().Raycast(new Ray(new Vector3(p.x, n.y + 1, p.z), Vector3.down), out h, 2f); }
        public static bool On(CakeNode n) { return motor.IsGrounded && probe.Ground && probe.Ground.transform == node[n.id]; }
        // 床aの上で、bへ跳ぶ前に待つ場所。扇形はローカルの角度offset、それ以外はbに一番近い縁。
        public static Vector3 Wait(CakeNode a, CakeNode b, float offset, bool dash)
        {
            float back = dash ? 2.5f : .45f; if (a.kind == "slice") return a.Top + RotAt(a, field.Clock) * (Quaternion.Euler(0, a.angle / 2 * offset, 0) * Vector3.forward * (a.radius - back));
            Vector3 edge = Nearest(a, b.Top, field.Clock, .4f); return dash ? edge - Flat(b.Top - edge).normalized * 2.1f : edge;
        }
        // 今すぐaからbへ飛び移る。成功ならnull。
        public static string Hop(CakeNode a, CakeNode b, bool dash, float off = 1)
        {
            float rise = b.y - a.y; bool climb = rise > 1.15f, jumped = false; float limit = 0; float air = climb ? .45f : .35f + Mathf.Sqrt(Mathf.Max(.0005f, 2 * (1.2f - rise) / 20f)); int settle = 0;
            for (float t = 0; t < 4; t += dt)
            {
                Vector3 p = motor.transform.position; float left = jumped ? Mathf.Max(0, air - limit) : air + .15f; Vector3 aim = Nearest(b, p, field.Clock + left, climb ? .2f : .55f), d = Flat(aim - p); bool press = false; if (dash && off == 0 && !jumped && a.kind == "slice") d = Flat(node[a.id].TransformPoint(0, 0, a.radius + .6f) - p); // 中心線を先端まで走る
                if (!jumped && motor.IsGrounded) { press = !Inside(a, p + d.normalized * (dash ? .22f : .14f)); if (press) jumped = true; } else if (jumped) limit += dt;
                Step(d.magnitude < .08f && !climb ? Vector3.zero : d, press, dash);
                if (jumped && On(b) && !motor.IsLedgeClimbing) { if (++settle > 8) return null; } else settle = 0;
                if (motor.transform.position.y < Mathf.Min(a.y, b.y) - 1.5f) return "落下"; if (!jumped && t > 1.6f) return "踏切なし";
            }
            return "時間切れ " + ledge.LastRejection;
        }
        static bool Place(CakeNode a, CakeNode b, float offset, bool dash, double clock)
        {
            field.SetClock(clock); motor.Teleport(Wait(a, b, offset, dash) + Vector3.up * .05f, Quaternion.identity); falls.ResetTracking(); for (int i = 0; i < 5; i++) Step(Vector3.zero, false, false); return On(a);
        }
        public static bool Dash(CakeLink k) { return k.dash; }
        // 1周ぶんの全時刻で実際に跳び、着地できた時刻を集める。
        public static string Measure(int from, int count, float step, float sample)
        {
            Begin(step); var s = new StringBuilder(); var list = new List<Window>(); try
            {
                foreach (var k in L.links.Skip(from).Take(count)) foreach (bool dash in new[] { false, true })
                {
                    CakeNode a = Node(k.a), b = Node(k.b); float period = Turning(a) ? a.period : Turning(b) ? b.period : 1f; int n = Mathf.RoundToInt(period / sample); Window best = null; var union = new bool[n];
                    foreach (float off in Turning(a) ? new[] { 0, -.5f, .5f } : new[] { 0f })
                    {
                        var hit = new bool[n]; for (int i = 0; i < n; i++) if (Place(a, b, off, dash, i * period / n)) { hit[i] = Hop(a, b, dash, off) == null; union[i] |= hit[i]; }
                        var w = Make(k, dash, off, period, hit, b.y - a.y); if (best == null || w.open > best.open) best = w;
                    }
                    var u = Make(k, dash, best.angle, period, union, b.y - a.y); list.Add(best); s.AppendLine(k.a + "→" + k.b + (dash ? " ダッシュ" : " 歩き") + " 段差" + (b.y - a.y).ToString("F2") + " 1周" + period + "秒: 着地可能 " + best.open.ToString("F1") + "秒（連続最長" + best.longest.ToString("F1") + "）立ち位置を選ぶと" + u.open.ToString("F1") + "秒 / 最悪待ち " + best.worstWait.ToString("F1") + "秒");
                }
                Directory.CreateDirectory(Out); File.WriteAllText(Out + "Windows_" + Mathf.RoundToInt(1 / step) + "_" + from + ".json", JsonUtility.ToJson(new Windows { list = list.ToArray() }));
            }
            finally { End(); } return s.ToString();
        }
        static Window Make(CakeLink k, bool dash, float off, float period, bool[] hit, float rise)
        {
            int n = hit.Length, run = 0, longest = 0, gap = 0, wait = 0; for (int i = 0; i < 2 * n; i++) { if (hit[i % n]) { run++; gap = 0; } else { run = 0; gap++; } longest = Mathf.Max(longest, Mathf.Min(run, n)); wait = Mathf.Max(wait, Mathf.Min(gap, n)); }
            return new Window { link = k.a + ">" + k.b, route = k.route, dash = dash, angle = off, period = period, rise = rise, open = hit.Count(h => h) * period / n, longest = longest * period / n, worstWait = wait * period / n, ok = Enumerable.Range(0, n).Where(i => hit[i]).Select(i => i * period / n).ToArray() };
        }
        static Dictionary<string, Window> Load()
        {
            var d = new Dictionary<string, Window>(); foreach (var f in Directory.GetFiles(Out, "Windows_60_*.json").Concat(Mathf.Abs(dt - 1 / 60f) < 1e-4f ? new string[0] : Directory.GetFiles(Out, "Windows_" + Mathf.RoundToInt(1 / dt) + "_*.json"))) foreach (var w in JsonUtility.FromJson<Windows>(File.ReadAllText(f)).list) { bool want = Dash(L.links.First(k => k.a + ">" + k.b == w.link)); if (w.dash == want) d[w.link] = w; } return d;
        }
        // 開始時の時計を変えて、始点から終点まで通しで進む。
        public static string Route(string name, string path, double clock, float step)
        {
            Begin(step); try { var w = Load(); var ids = path.Split(' '); var waits = new List<float>(); field.SetClock(clock); var first = Node(ids[0]); motor.Teleport(first.Top + Vector3.up * .05f, Quaternion.identity); falls.ResetTracking(); likes.RestoreBalance(0); for (int i = 0; i < 5; i++) Step(Vector3.zero, false, false); double start = field.Clock; jumps = 0;
            for (int i = 0; i + 1 < ids.Length; i++)
            {
                var a = Node(ids[i]); var b = Node(ids[i + 1]); var win = w[ids[i] + ">" + ids[i + 1]]; if (win.ok.Length == 0) return "不合格 " + name + " " + win.link + " 窓なし"; double t0 = field.Clock; bool ready = false; int still = 0; var sorted = win.ok; float grid = win.period / Mathf.Round(win.period / Grid);
                while (field.Clock - t0 < win.period * 2 + 3)
                {
                    Vector3 d = Flat(Wait(a, b, win.angle, win.dash) - motor.transform.position); float ph = Mathf.Repeat((float)((field.Clock - 5 / 60.0) % win.period), win.period); /* 測定は配置後5コマ待ってから跳んでいる */ System.Func<float, bool> near = x => { float q = Mathf.Repeat(x, win.period); return sorted.Any(o => Mathf.Abs(Mathf.DeltaAngle((o - q) / win.period * 360, 0)) / 360 * win.period < grid * .51f); }; bool open = near(ph - grid * 1.5f) && near(ph) && near(ph + grid * 1.5f); /* 跳べる時間帯の端は避ける */ float tol = Mathf.Max(.07f, 2.1f * step), stay = a.kind == "round" ? tol * 2 : tol; /* 円形は床に流されながら位置を保つ */ still = d.magnitude < stay ? still + 1 : 0; if (still > 3 && open) { ready = true; break; }
                    Step(d.magnitude < tol ? Vector3.zero : d, false, false); if (!On(a) && motor.transform.position.y < a.y - 1) return "不合格 " + name + " " + a.id + "の上で落下";
                }
                if (!ready) return "不合格 " + name + " " + win.link + " 待っても跳べない"; waits.Add((float)(field.Clock - t0)); string at = " 踏切の位相" + Mathf.Repeat((float)((field.Clock - 5 / 60.0) % win.period), win.period).ToString("F2") + " 床の上" + node[a.id].InverseTransformPoint(motor.transform.position).ToString("F2") + " 速度" + motor.HorizontalVelocity.magnitude.ToString("F1"); var e = Hop(a, b, win.dash, win.angle); if (e != null) return "不合格 " + name + " " + win.link + " " + e + " clock " + clock + at + " よじ登り判定 " + ledge.LastRejection;
            }
            return "合格 " + name + " 時計" + clock + " " + Mathf.RoundToInt(1 / step) + "fps: " + (field.Clock - start).ToString("F0") + "秒 ジャンプ" + jumps + " 待ち 平均" + waits.Average().ToString("F1") + " 最大" + waits.Max().ToString("F1") + " いいね" + likes.Balance; } finally { End(); }
        }
        // 何も押さずに1周ぶん立ち続け、床の上の同じ場所に居るかを測る。
        public static string Stand(float step)
        {
            Begin(step); var s = new StringBuilder("静止 " + Mathf.RoundToInt(1 / step) + "fps: "); try { foreach (var n in L.nodes.Where(n => n.period > 0)) { field.SetClock(0); var t = node[n.id]; motor.Teleport(t.TransformPoint(0, 0, n.radius * .8f) + Vector3.up * .05f, Quaternion.identity); falls.ResetTracking(); likes.RestoreBalance(0); for (int i = 0; i < 10; i++) Step(Vector3.zero, false, false); Vector3 a = t.InverseTransformPoint(motor.transform.position); int off = 0; float drift = 0, bob = 0; for (int i = 0; i < n.period / step; i++) { Step(Vector3.zero, false, false); if (!motor.IsGrounded) off++; var p = t.InverseTransformPoint(motor.transform.position); drift = Mathf.Max(drift, Flat(p - a).magnitude); bob = Mathf.Max(bob, Mathf.Abs(p.y - a.y)); } s.Append(n.id + " ずれ" + (drift * 100).ToString("F1") + "cm上下" + (bob * 100).ToString("F1") + "cm" + (off > 0 ? " 接地切れ" + off : "") + (likes.Balance > 0 ? " 誤加算" : "") + "、"); } } finally { End(); } return s.ToString();
        }
    }
}
