using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using GirlsFall.CandyAreaGraybox;
using GirlsFall.RotatingCakes.Editor;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.MapLayout.Editor
{
    // 最終確認：通し攻略、カメラからの見え方と8方向入力、処理落ち時のすり抜け、いいね！と地上復帰、セーブの往復。
    public static partial class S5S6Tests
    {
        // S4接続の直前から、テレポートせずにゴールまで通す。
        public static string Whole()
        {
            Prepare(); string file = Out + "通し攻略.txt"; File.Delete(file); var log = new StringBuilder();
            Work("S5S6.Test", new[] { 0, 1 }, risk =>
            {
                string ends = S4CakeTests.Ends(); Prepare(); bool link = ends.Contains("S5入口 合格"); retries = 0; string r = null; int n; var goal = UnityEngine.Object.FindFirstObjectByType<PrototypeGoal>(); goal.RestoreReached(false);
                for (int si = 0; si < 6 && r == null; si++) { r = Follow(Course(si, risk == 1), 1, .55f, out n); if (r != null) r = Seg[si] + " " + r; }
                goal.CheckPlayer(); log.AppendLine((risk == 1 ? "高難度" : "通常") + " S4→S5接続" + (link ? "合格" : "不合格") + " → " + (r ?? "ゴールまで連続で到達") + " 高さ" + FootY().ToString("F1") + "m ゴール判定" + goal.IsReached + " 足場でのやり直し" + retries + "回"); goal.RestoreReached(false);
            }, () => File.WriteAllText(file, log.ToString())); return "開始";
        }

        static void Set(ThirdPersonOrbitCamera c, string f, float v) { typeof(ThirdPersonOrbitCamera).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(c, v); }
        static bool Sees(ThirdPersonOrbitCamera orbit, Vector3 at, float yaw, float pitch)
        {
            Set(orbit, "yaw", yaw); Set(orbit, "pitch", pitch); orbit.SnapToTarget(); orbit.Tick(1 / 60f); var cam = orbit.GetComponent<Camera>(); Vector3 v = cam.WorldToViewportPoint(at); if (v.z < 0 || v.x < .03f || v.x > .97f || v.y < .03f || v.y > .97f) return false;
            Vector3 from = cam.transform.position, d = at + Vector3.up * .15f - from; return !Physics.RaycastAll(from, d.normalized, d.magnitude - .3f, ~0, QueryTriggerInteraction.Ignore).Any(h => !Own(h.collider));
        }

        // 実際のカメラ（標準の距離3m・上下角の範囲内）で着地先が見えるかと、カメラ基準の8方向入力だけで着地できるか。step は1フレームの秒数。
        public static string Normal(string name, float step)
        {
            Prepare(); S4CakeTests.Begin(step); S4CakeTests.likes.enabled = false; string file = Out + "通常操作_" + name + ".tsv"; File.Delete(file); var log = new StringBuilder(); var orbit = UnityEngine.Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); var s = Starts(); var jobs = new List<int[]>(); for (int i = 0; i < s.Count; i++) for (int a = 0; a < 4; a += 2) jobs.Add(new[] { i, a });
            Work("S5S6.Test", jobs, j =>
            {
                int pi = j[0], a = j[1]; Vector3 dir = Quaternion.Euler(0, a * 90 + pi * 31, 0) * Vector3.forward; double clock = pi * 1.37 + a * .6; field.SetClock(clock); if (!Leave(s[pi].Value, dir, false)) return;
                Vector3 p0 = motor.transform.position, h0 = motor.HorizontalVelocity; float v0 = motor.VerticalSpeed; double ck = field.Clock; var aims = Candidates(p0, v0, ck); if (aims.Count == 0) return; var t = aims[0]; if (p0.y - t.point.y < 8) return;
                Vector3 to = Flat(t.point - p0); float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; var pitches = new[] { 6f, 20, 35, 50, 60, 70 };
                bool edge = pitches.Any(q => Sees(orbit, t.point, yaw, q)); field.SetClock(ck); motor.RestoreRuntimeState(p0, Quaternion.identity, h0, v0, false); float total = Mathf.Sqrt((p0.y - t.point.y) / 10), time = 0, seen = -1; int still; float height = 0;
                var on = Fall(() =>
                {
                    time += step; if (seen < 0 && Mathf.RoundToInt(time / step) % 6 == 0 && pitches.Any(q => Sees(orbit, t.point, yaw, q))) { seen = time; height = motor.transform.position.y - t.point.y; }
                    if (seen < 0 && !edge) return Vector3.zero; Vector3 w = Steer(t.point); if (w.magnitude < .35f) return Vector3.zero; float k = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg - yaw; return Quaternion.Euler(0, yaw + Mathf.Round(k / 45) * 45, 0) * Vector3.forward;
                }, false, out still);
                string g = on ? Group(on) : "静止せず"; log.Append(s[pi].Key + "\t" + t.group + "\t" + (edge ? "見える" : "見えない") + "\t" + (seen < 0 ? "-" : (seen / total).ToString("F2")) + "\t" + height.ToString("F0") + "\t" + g + "\t" + (on ? on.name : "-") + "\t" + p0.ToString("F1") + "\t" + t.point.ToString("F1") + "\t" + motor.transform.position.ToString("F1") + "\n");
            }, () => File.WriteAllText(file, log.ToString())); return "件数" + jobs.Count;
        }

        // いいね！：S5・S6から下へ着地した高さぶんが1回だけ入るか。地上に落ちたら既存の自動復帰が働くか。
        public static string LikesAndReturn()
        {
            Prepare(); var likes = S4CakeTests.likes; likes.enabled = true; var log = new StringBuilder(); int ok = 0, n = 0; var s = Starts(); var back = motor.GetComponent<GroundAutoReturn>();
            try
            {
                for (int i = 0; i < s.Count && n < 24; i += 5)
                {
                    likes.RestoreBalance(100); motor.Teleport(s[i].Value + Vector3.up * .08f, Quaternion.identity); for (int k = 0; k < 40; k++) S4CakeTests.Step(Vector3.zero, false, false); if (!motor.IsGrounded) continue; float y0 = FootY(); Vector3 dir = Quaternion.Euler(0, i * 31, 0) * Vector3.forward; bool left = false;
                    for (int k = 0; k < 900; k++) { S4CakeTests.Step(left ? Vector3.zero : dir, false, false); if (!left && motor.IsGrounded) y0 = FootY(); if (y0 - FootY() > 3) left = true; if (left && motor.IsGrounded) break; } for (int k = 0; k < 90; k++) S4CakeTests.Step(Vector3.zero, false, false); if (!left || !motor.IsGrounded) continue;
                    long gain = likes.Balance - 100; float drop = y0 - FootY(); n++; if (Mathf.Abs(gain - drop) <= 1.5f) ok++; else log.Append("  差あり 落差" + drop.ToString("F1") + " 獲得" + gain + " " + s[i].Value.ToString("F0") + "→" + motor.transform.position.ToString("F0") + "\n");
                }
                log.Insert(0, "いいね！の獲得が落差と一致（1回だけ加算） " + ok + "/" + n + "\n");
                motor.Teleport(new Vector3(-200, 60, -330), Quaternion.identity); if (back) { motor.enabled = true; int was = back.ReturnCount; for (int k = 0; k < 900 && back.ReturnCount == was; k++) { S4CakeTests.Step(Vector3.zero, false, false); back.Tick(1 / 60f); } motor.enabled = false; log.Append("地上への落下→既存の自動復帰 " + (back.ReturnCount > was ? "合格" : "不合格 " + back.Status) + " 位置" + motor.transform.position.ToString("F1") + " 復帰先" + back.ReturnSpawnPoint.position.ToString("F1") + "\n"); } else log.Append("自動復帰の部品がありません\n");
            }
            finally { likes.RestoreBalance(0); likes.enabled = false; }
            File.WriteAllText(Out + "いいね_復帰.txt", log.ToString()); return log.ToString();
        }

        static PlayerSaveState Copy(PlayerSaveState s) { return JsonUtility.FromJson<PlayerSaveState>(JsonUtility.ToJson(s)); }
        // 実際のセーブファイルへ書き、読み直して再開する。旧配置のよじ登り途中・落下中・設置アイテムも試す。
        public static string Saves()
        {
            Prepare(); string dir = Path.GetFullPath("Library/S5S6LayoutTestSave"); SaveDataManager.UseStorageForTests(dir); var save = motor.gameObject.AddComponent<AutoSaveController>(); save.enabled = false; var map = UnityEngine.Object.FindFirstObjectByType<MapLayoutMigration>(); var an = map.Anchors.Where(x => x.before != x.after).ToArray(); var log = new StringBuilder(); int fails = 0; string why = "";
            Func<Vector3, MapLayoutMigration.Anchor> near = p => an.OrderBy(x => (x.after - p).sqrMagnitude).First(); Func<MapLayoutMigration.Anchor, Vector3, Vector3> old = (x, p) => x.before + Quaternion.Euler(0, -x.yaw, 0) * (p - x.after);
            Func<PlayerSaveState, PlayerSaveState> trip = st => { st.sceneName = GameSession.GameplayScene; PlayerSaveState r; string e; for (int k = 0; k < 3; k++) { if (SaveDataManager.Instance.Save(st, true) && SaveDataManager.Instance.TryLoad(out r, out e)) return r; fails++; why = SaveDataManager.Instance.LastError + " 有効" + st.IsValid(); System.Threading.Thread.Sleep(30); } return null; };
            try
            {
                string bad0 = ""; int ok = 0, n = 0; for (int si = 0; si < 6; si++) foreach (var p in Course(si, false).Where((x, i) => i % 9 == 4)) { motor.Teleport(p + Vector3.up * .08f, Quaternion.Euler(0, 40, 0)); for (int k = 0; k < 30; k++) S4CakeTests.Step(Vector3.zero, false, false); if (!motor.IsGrounded) continue; n++; Vector3 at = motor.transform.position; var r = trip(save.Capture()); motor.Teleport(new Vector3(80, 226, -160), Quaternion.identity); if (r == null) continue; save.Restore(r); for (int k = 0; k < 20; k++) S4CakeTests.Step(Vector3.zero, false, false); if (motor.IsGrounded && Vector3.Distance(at, motor.transform.position) < .1f) ok++; else bad0 += at.ToString("F2") + "→" + motor.transform.position.ToString("F2") + ";"; }
                log.AppendLine("新配置で保存→ファイル→再開 同じ場所 " + ok + "/" + n + " " + bad0);

                ok = n = 0; int tried = 0; string bad = ""; for (int si = 0; si < 6; si++) { var c = Course(si, false); for (int i = c.Count - 20; i < c.Count - 1; i += 3)
                {
                    Vector3 d = Flat(c[i + 1] - c[i]).normalized; bool hang = false; tried++;
                    foreach (int turn in new[] { 90, -90, 0, 180 }) // 足場の横から、縁より1.6m低い位置をジャンプ中の状態で近づく
                    {
                        Vector3 v = Quaternion.Euler(0, turn, 0) * d, p = c[i] - v * 2.6f - Vector3.up * 1.6f; motor.RestoreRuntimeState(p, Quaternion.LookRotation(v), v * 3, 3.5f, false); motor.RestoreJumpIntent(true, p.y - .4f, .1f); for (int k = 0; k < 60 && !hang; k++) { S4CakeTests.Step(v, false, false); hang = motor.IsLedgeClimbing; } if (hang) { d = v; break; }
                    }
                    if (!hang) continue; for (int k = 0; k < 6; k++) S4CakeTests.Step(d, false, false); var st = save.Capture(); if (st.ledgeTraversal == null || !st.ledgeTraversal.active) continue; st = Copy(st); for (int k = 0; k < 240 && motor.IsLedgeClimbing; k++) S4CakeTests.Step(Vector3.zero, false, false); for (int k = 0; k < 20; k++) S4CakeTests.Step(Vector3.zero, false, false); Vector3 want = motor.transform.position; n++;
                    var x = near(st.position); Quaternion q = Quaternion.Euler(0, -x.yaw, 0); var l = st.ledgeTraversal; st.position = old(x, st.position); st.rotation = q * st.rotation; st.horizontalVelocity = q * st.horizontalVelocity; l.entry = old(x, l.entry); l.hang = old(x, l.hang); l.raised = old(x, l.raised); l.stand = old(x, l.stand); l.edge = old(x, l.edge); l.normal = q * l.normal; st.mapLayout = 0;
                    var r = trip(st); motor.Teleport(new Vector3(80, 226, -160), Quaternion.identity); if (r == null) { bad += "読込不可;"; continue; } save.Restore(r); for (int k = 0; k < 300; k++) S4CakeTests.Step(Vector3.zero, false, false); if (motor.IsGrounded && Vector3.Distance(want, motor.transform.position) < .8f) ok++; else bad += want.ToString("F1") + "→" + motor.transform.position.ToString("F1") + ";";
                } }
                log.AppendLine("旧配置のよじ登り途中のセーブ 同じ足場へ登りきる " + ok + "/" + n + "（よじ登りが起きた試行 " + n + "/" + tried + "） " + bad);

                ok = n = 0; bad = ""; foreach (var x in an.Where((v, i) => i % 40 == 0)) foreach (float up in new[] { 1.5f, 6f, -9f, -40f })
                {
                    var st = new PlayerSaveState { position = x.before + Vector3.up * up, grounded = false, airborne = true, falling = true, verticalVelocity = -4, departureHeight = x.before.y + 8, peakHeight = x.before.y + 8, pv = 5 }; var r = trip(st); if (r == null) { bad += "読込不可;"; continue; } n++; save.Restore(r); int k = 0; for (; k < 900 && !motor.IsGrounded; k++) S4CakeTests.Step(Vector3.zero, false, false); for (int i = 0; i < 20; i++) S4CakeTests.Step(Vector3.zero, false, false); if (motor.IsGrounded) ok++; else bad += st.position.ToString("F0") + ";";
                }
                log.AppendLine("旧配置の空中・落下中のセーブ 足場か地上に着地して続行できる " + ok + "/" + n + " " + bad);

                ok = n = 0; foreach (var x in an.Where((v, i) => i % 60 == 0)) { Quaternion q = Quaternion.Euler(0, 30, 0); var item = new PlacedExchangeItem { scenePath = motor.gameObject.scene.path, position = x.before + new Vector3(.3f, .2f, .1f), rotation = q }; var st = new PlayerSaveState { position = x.before, exchangeItems = new ExchangeSaveState { placed = new[] { item } } }; MapLayoutMigration.Upgrade(st, motor.gameObject); n++; Vector3 want = x.after + Quaternion.Euler(0, x.yaw, 0) * new Vector3(.3f, .2f, .1f); if ((st.exchangeItems.placed[0].position - want).magnitude < 1.5f) ok++; }
                log.AppendLine("書き込みのやり直し " + fails + "回 " + why); log.AppendLine("旧配置の設置アイテム 同じ足場の上へ移る " + ok + "/" + n);
            }
            finally { UnityEngine.Object.DestroyImmediate(save); }
            File.WriteAllText(Out + "save_test_追加.txt", log.ToString()); return log.ToString();
        }
    }
}
