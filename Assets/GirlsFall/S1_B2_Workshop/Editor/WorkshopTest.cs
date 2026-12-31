using System.Collections.Generic;
using System.Text;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.Workshop.Editor
{
    // 再生中に、実際のプレイヤーの移動処理を使って足場を順に渡る。
    public static class WorkshopTest
    {
        const float Dt = 1f / 60f;
        static PrototypePlayerMotor m; static LedgeClimbController ledge; static Vector3 forward, right; static int ticks;
        public static readonly List<Vector3> Trail = new List<Vector3>();
        static float Foot { get { return m.transform.position.y + m.Controller.center.y - m.Controller.height / 2f; } }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static void Sim(Vector3 d, bool jump = false, bool dash = false)
        {
            d = Vector3.ClampMagnitude(Flat(d), 1f); m.Simulate(new Vector2(Vector3.Dot(d, right), Vector3.Dot(d, forward)), jump, Dt, dash); ticks++;
            if (ticks % 6 == 0) Trail.Add(m.transform.position);
        }
        static string Under()
        {
            float best = 99; string name = "-";
            foreach (var h in Physics.SphereCastAll(m.transform.position + Vector3.up * .6f, .2f, Vector3.down, .95f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(m.transform) && h.distance < best) { best = h.distance; name = h.collider.name; }
            return name;
        }
        static bool Support(Vector3 p, string id)
        {
            foreach (var h in Physics.RaycastAll(p + Vector3.up * .5f, Vector3.down, .95f, ~0, QueryTriggerInteraction.Ignore)) if (h.collider.name == id) return true;
            return false;
        }
        static bool WallAhead(Vector3 u)
        {
            foreach (var h in Physics.RaycastAll(m.transform.position + Vector3.up * .45f, u, .5f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(m.transform)) return true;
            return false;
        }
        static bool WalkTo(Vector3 t, float tol = .12f, int limit = 900)
        {
            for (int i = 0; i < limit; i++)
            {
                var d = Flat(t - m.transform.position); if (d.magnitude < tol) return true;
                if (m.transform.position.y < t.y - 6) return false;
                Sim(d.normalized * Mathf.Clamp(d.magnitude * 2f, .25f, 1f));
            }
            return false;
        }
        static void Rest(int n = 15) { for (int i = 0; i < n; i++) Sim(Vector3.zero); }
        static void Begin()
        {
            m = Object.FindFirstObjectByType<PrototypePlayerMotor>(); ledge = m.GetComponent<LedgeClimbController>();
            forward = Flat(Camera.main.transform.forward).normalized; right = Vector3.Cross(Vector3.up, forward); ticks = 0; Trail.Clear();
        }
        static void Put(Vector3 p) { m.Teleport(p + Vector3.up * .15f, Quaternion.identity); Rest(30); }

        public static string Run(string[] steps, float early = 0f)
        {
            if (!EditorApplication.isPlaying) return "再生中に実行してください";
            Begin(); var log = new StringBuilder(); Pad at = null; int bad = 0, count = 0;
            foreach (var step in steps)
            {
                var part = step.Split(' '); string how = part[0], id = part[1];
                if (how == "start") { at = WorkshopPlan.ById[id]; Put(id == "Entrance" ? at.Center : at.Closest(m.transform.position, .7f)); if (id == "Floor_South") Put(new Vector3(-246, 21, -275.5f)); continue; }
                if (how == "at") { at = WorkshopPlan.ById[id]; continue; }
                count++; string result;
                if (id[0] == '@') { var q = id.Substring(1).Split(','); var t = new Vector3(float.Parse(q[0]), m.transform.position.y, float.Parse(q[1])); result = WalkTo(t) ? "OK" : "NG 到達できない"; }
                else { var to = WorkshopPlan.ById[id]; result = Hop(at, to, how, early); if (!result.StartsWith("OK")) Put(to.Closest(at.Center, .8f)); at = to; }
                if (!result.StartsWith("OK")) bad++;
                log.AppendLine(result + "  " + step);
            }
            return "NG=" + bad + "/" + count + " 所要" + (ticks * Dt).ToString("F0") + "秒\n" + log;
        }

        static string Hop(Pad from, Pad to, string how, float early)
        {
            bool dash = how == "dash" || how == "gummy", jumped = false; int climbs = ledge.CompletedCount;
            var target = to.Closest(m.transform.position, .6f); var edge = from.Closest(target, .3f);
            for (int k = 0; k < 4; k++) { target = to.Closest(edge, .6f); edge = from.Closest(target, .3f); }
            if (how == "gummy")
            {
                var bear = WorkshopPlan.GummyPosition; WalkTo(bear + new Vector3(0, 0, -4.6f)); target = to.Center;
                bool launched = false; float peak = -99;
                for (int i = 0; i < 700; i++)
                {
                    var d = Flat(target - m.transform.position); float before = m.VerticalSpeed;
                    bool jump = !launched && m.IsGrounded && m.transform.position.z > bear.z - 3.6f;
                    Sim(launched && d.magnitude < 1.2f ? d * .8f : d.normalized, jump, true);
                    if (!launched && m.VerticalSpeed > 12f) { launched = true; peak = Foot; }
                    if (launched) { peak = Mathf.Max(peak, Foot); if (m.IsGrounded && Under() == to.id) { Rest(); return Under() == to.id ? "OK 最高点" + peak.ToString("F1") + "m" : "NG 滑り落ち"; } }
                    if (launched && m.IsGrounded) return "NG 着地 " + Under() + " 最高点" + peak.ToString("F1");
                    if (m.transform.position.y < 15) break;
                }
                return "NG " + (launched ? "届かない" : "発射しない") + m.transform.position.ToString("F1");
            }
            if (how != "drop" || true)
            {
                var back = edge - Flat(target - edge).normalized * (dash ? 1.2f : .5f); WalkTo(from.Closest(back, .3f));
            }
            Vector3 last = m.transform.position; int still = 0;
            for (int i = 0; i < 700; i++)
            {
                still = (m.transform.position - last).magnitude < .004f ? still + 1 : 0; last = m.transform.position;
                var d = Flat(target - m.transform.position); var u = d.magnitude > .01f ? d.normalized : Vector3.zero; string under = Under();
                if (m.IsGrounded && !ledge.IsActive && under == to.id && Mathf.Abs(Foot - to.top) < .2f)
                { Rest(); return Under() == to.id ? "OK" + (ledge.CompletedCount > climbs ? "(よじ登り)" : "") : "NG 滑り落ち"; }
                bool mallow = how == "mallow" && !jumped && m.IsGrounded; bool jump = false;
                if (how != "drop" && !jumped && m.IsGrounded && !ledge.IsActive)
                {
                    jump = !Support(m.transform.position + u * ((dash ? .22f : .16f) + early), from.id) || WallAhead(u) || still > 6; if (jump) jumped = true;
                }
                if (how == "mallow" && jumped && !m.IsGrounded) { var pad = WorkshopPlan.ById["Mallow_Plate"].Center; if (m.transform.position.z < pad.z + .1f && Foot > 26.4f) target = new Vector3(pad.x, to.top, to.z0 + .8f); }
                Sim(u, jump, dash);
                if (m.transform.position.y < to.top - 5f && how != "drop") return "NG 落下 " + m.transform.position.ToString("F1") + " " + ledge.LastRejection;
                if (jumped && !jump && m.IsGrounded && !ledge.IsActive && Under() == from.id) jumped = false;
            }
            return "NG 時間切れ " + m.transform.position.ToString("F1") + " " + Under() + " " + ledge.LastRejection;
        }

        // 現在の性能を、壁のない場所で測り直す。
        public static string Measure()
        {
            Begin(); var g = new GameObject("MeasureFloor"); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(60, 1, 60); g.transform.position = new Vector3(-247, 119.5f, -255); Physics.SyncTransforms();
            var s = new StringBuilder(); var cc = m.Controller; s.AppendLine("半径" + cc.radius.ToString("F3") + " 高さ" + cc.height.ToString("F3") + " step" + cc.stepOffset + " slope" + cc.slopeLimit);
            foreach (bool dash in new[] { false, true })
            {
                Put(new Vector3(-270, 120, -255)); var a = m.transform.position; int full = 0; float speed = 0;
                for (int i = 0; i < 120; i++) { var b = m.transform.position; Sim(Vector3.right, false, dash); speed = (m.transform.position.x - b.x) / Dt; if (full == 0 && speed > (dash ? 6.9f : 3.45f)) { full = i; s.Append((dash ? "ダッシュ" : "歩き") + " 全速までの助走" + (m.transform.position.x - a.x).ToString("F2") + "m "); } }
                a = m.transform.position; float peak = 0; Sim(Vector3.right, true, dash); int air = 1; for (; air < 200 && !m.IsGrounded; air++) { peak = Mathf.Max(peak, m.transform.position.y - a.y); Sim(Vector3.right, false, dash); }
                s.AppendLine("速度" + speed.ToString("F2") + " ジャンプ高さ" + peak.ToString("F3") + " 水平" + (m.transform.position.x - a.x).ToString("F2") + "m");
            }
            Object.DestroyImmediate(g); return s.ToString();
        }
    }
}
