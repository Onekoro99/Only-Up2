using System.Collections.Generic;
using System.Linq;
using System.Text;
using GirlsFall.CandyAreaGraybox;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.Cannon.Editor
{
    // 再生中に呼ぶ検証。実際の移動・飛翔・報酬の処理を、決まった時間刻みで進める。
    public static class CannonTests
    {
        static PrototypePlayerMotor motor; static CannonFlight flight; static FallTracker falls; static LikesSystem likes; static ThirdPersonOrbitCamera orbit; static CandyAreaPreview stage; static CandyExchangeController shop;
        static StringBuilder log;
        static void Begin()
        {
            log = new StringBuilder(); motor = Object.FindFirstObjectByType<PrototypePlayerMotor>(); flight = CannonFlight.For(motor); falls = motor.GetComponent<FallTracker>(); likes = motor.GetComponent<LikesSystem>();
            orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); stage = Object.FindFirstObjectByType<CandyAreaPreview>(); shop = motor.GetComponent<CandyExchangeController>();
        }
        static void Check(string name, bool ok, string detail = "") { log.AppendLine((ok ? "合格 " : "不合格 ") + name + (detail == "" ? "" : "：" + detail)); }
        public static void Step(float dt, Vector2 move = default(Vector2), bool board = false, bool fire = false, bool jump = false)
        {
            flight.Tick(dt, move, board, fire); motor.Simulate(flight.IsActive ? Vector2.zero : move, jump, dt, false);
            if (!motor.IsExternallyDriven) falls.Sample(motor.IsGrounded, motor.VerticalSpeed); likes.Tick(dt);
        }
        static void Look(Vector3 direction) { orbit.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up)); }
        static bool Walk(Vector3 to, float seconds = 20f)
        {
            for (float t = 0; t < seconds; t += 1 / 60f)
            {
                Vector3 d = Vector3.ProjectOnPlane(to - motor.transform.position, Vector3.up); if (d.magnitude < .15f) return true; Look(d); Step(1 / 60f, Vector2.up);
                if (motor.transform.position.y < to.y - 6f) return false;
            }
            return false;
        }
        static void Put(Vector3 p) { motor.Teleport(p + Vector3.up * .1f, Quaternion.identity); falls.ResetTracking(); for (int i = 0; i < 30; i++) Step(1 / 60f); }
        static bool Seat() { Step(1 / 60f, Vector2.zero, true); for (int i = 0; i < 60 && flight.State != CannonFlight.Phase.Ready; i++) Step(1 / 60f); return flight.State == CannonFlight.Phase.Ready; }

        public static string Fixed()
        {
            Begin(); var cannon = Object.FindFirstObjectByType<FixedCandyCannon>(); long start = likes.Balance;
            Put(new Vector3(-325.1f, 78f, -40.2f)); bool route = Walk(new Vector3(-331f, 78, -39.5f)) && Walk(new Vector3(-333.5f, 78, -35.5f)) && Walk(new Vector3(-333.5f, 81, -8.5f)) && Walk(new Vector3(-333.5f, 81, -2.3f));
            Check("マシュマロ終点から大砲まで、ジャンプなしで歩ける", route && motor.IsGrounded, motor.transform.position.ToString("F1"));
            stage.Sample(); Check("大砲の台はステージ2", stage.CurrentStage == 2);
            Vector3 before = motor.transform.position; float zoom = orbit.TargetDistance; Check("乗り込み", Seat()); Step(1 / 60f, Vector2.zero, true); for (int i = 0; i < 20; i++) Step(1 / 60f);
            Check("発射前に降りると元の場所へ戻る", flight.State == CannonFlight.Phase.Idle && Vector3.Distance(before, motor.transform.position) < .1f && motor.IsGrounded && motor.Controller.enabled);
            Check("溜め中にやめられる", Seat() && Charge() && Cancel());
            foreach (float rate in new[] { 60f, 24f, 144f, 0f })
            {
                Put(new Vector3(-333.5f, 81, -2.3f)); Seat(); Step(1 / 60f, Vector2.zero, false, true); float top = 0, time = 0; int n = 0; bool bump = false; Vector3 v = Vector3.zero;
                while (flight.IsActive && time < 20f) { bool was = flight.IsFlying; float h = Vector3.ProjectOnPlane(flight.Velocity, Vector3.up).magnitude; float dt = rate > 0 ? 1f / rate : (n % 7 == 0 ? .09f : 1f / (40 + n * 13 % 90)); Step(dt, new Vector2(1, 1)); n++; if (was) time += dt; if (was && flight.IsFlying && Vector3.ProjectOnPlane(flight.Velocity, Vector3.up).magnitude < h - 1f) bump = true; top = Mathf.Max(top, motor.transform.position.y); }
                Vector3 off = motor.transform.position - cannon.Target.position; for (int i = 0; i < 30; i++) Step(1 / 60f); stage.Sample();
                Check("S3へ飛翔（" + (rate > 0 ? rate + "fps" : "不安定なfps") + "）", !flight.IsActive && motor.IsGrounded && off.magnitude < .6f && !bump && stage.CurrentStage == 3, "着地のずれ " + new Vector2(off.x, off.z).magnitude.ToString("F2") + "m 飛翔 " + time.ToString("F1") + "秒 最高 " + top.ToString("F0") + "m ステージ" + stage.CurrentStage);
            }
            Check("飛翔でいいね！が増えない", likes.Balance == start && likes.PendingReward == 0, likes.Balance.ToString());
            Check("着地後に状態が通常へ戻る", motor.Controller.enabled && !motor.IsExternallyDriven && motor.HorizontalVelocity.magnitude < .01f && Mathf.Abs(orbit.TargetDistance - zoom) < .01f);
            float y0 = motor.transform.position.y, peak = y0; Step(1 / 60f, Vector2.zero, false, false, true); for (int i = 0; i < 60; i++) { Step(1 / 60f); peak = Mathf.Max(peak, motor.transform.position.y); }
            Check("着地後のジャンプ高さが通常どおり", Mathf.Abs(peak - y0 - motor.NormalJumpHeight) < .12f, (peak - y0).ToString("F2") + "m");
            Check("着地点から迷宮の正規入口まで歩ける", Walk(new Vector3(-84, 135, -30)) && Walk(new Vector3(-80, 135, -30)) && motor.IsGrounded, motor.transform.position.ToString("F1"));
            // 着地後の飛び降りは、従来どおりの報酬になる。
            Put(new Vector3(-93, 135, -30)); long b = likes.Balance; Look(Vector3.left); for (int i = 0; i < 900 && !(motor.IsGrounded && motor.transform.position.y < 120f); i++) Step(1 / 60f, i < 260 ? Vector2.up : Vector2.zero); float land = motor.transform.position.y; for (int i = 0; i < 10; i++) Step(1 / 60f);
            Check("着地後に飛び降りると、通常の計算でいいね！が入る", Mathf.Abs(likes.Balance - b - Mathf.Floor(135f - land)) <= 1, "落下 " + (135f - land).ToString("F1") + "m → +" + (likes.Balance - b));
            Put(new Vector3(-333.5f, 81, -2.3f)); return log.ToString();
        }
        static bool Charge() { Step(1 / 60f, Vector2.zero, false, true); for (int i = 0; i < 10; i++) Step(1 / 60f); return flight.State == CannonFlight.Phase.Charging; }
        static bool Cancel() { Step(1 / 60f, Vector2.zero, true); Step(1 / 60f); return flight.State == CannonFlight.Phase.Idle && motor.IsGrounded; }

        // 既存の操作と仕掛けが、今までどおり動くか。
        public static string Existing()
        {
            Begin(); Put(new Vector3(-320, 0, -300)); Look(Vector3.back); float top = 0, dash = 0;
            for (int i = 0; i < 40; i++) { motor.Simulate(Vector2.up, false, 1 / 60f, false); top = Mathf.Max(top, motor.HorizontalVelocity.magnitude); } for (int i = 0; i < 40; i++) { motor.Simulate(Vector2.up, false, 1 / 60f, true); dash = Mathf.Max(dash, motor.HorizontalVelocity.magnitude); }
            float ratio = new SerializedObject(motor).FindProperty("dashSpeedMultiplier").floatValue; Check("歩きとダッシュがシーンの設定どおり", Mathf.Abs(top - motor.WalkSpeed) < .01f && Mathf.Abs(dash - motor.WalkSpeed * ratio) < .01f, top.ToString("F2") + " / " + dash.ToString("F2"));
            foreach (var name in new[] { "M_36", "GUMMY_BASE_ExistingPrefab" })
            {
                var pad = Object.FindObjectsByType<GirlsFall.GummyBounce.GummyBouncePad>(FindObjectsSortMode.None).First(p => p.name == name); var col = pad.GetComponentInChildren<Collider>(); float y = col.bounds.max.y; int n = pad.LaunchCount; motor.Teleport(new Vector3(col.bounds.center.x, y + .8f, col.bounds.center.z), Quaternion.identity); falls.ResetTracking(); float peak = 0; bool up = false;
                for (int i = 0; i < 150; i++) { Step(1 / 60f); if (pad.LaunchCount > n) up = true; if (up && pad.LaunchCount == n + 1) peak = Mathf.Max(peak, motor.transform.position.y - y); } Check((name[0] == 'M' ? "マシュマロ" : "グミクマ") + "のはね返り", up && Mathf.Abs(peak - pad.JumpHeight) < .2f, "高さ " + peak.ToString("F2") + "m / 設定 " + pad.JumpHeight.ToString("F2") + "m");
            }
            var ledge = motor.GetComponent<LedgeClimbController>(); Put(new Vector3(-320, 0, -300)); var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = motor.transform.position + new Vector3(0, .95f, -2.2f); wall.transform.localScale = new Vector3(4, 2.1f, 2); Physics.SyncTransforms(); Look(Vector3.back); int done = ledge.CompletedCount; motor.transform.rotation = Quaternion.LookRotation(Vector3.back); bool climbed = false;
            for (int i = 0; i < 40; i++) Step(1 / 60f, Vector2.up); for (int i = 0; i < 240; i++) { Look(Vector3.back); Step(1 / 60f, i < 150 ? Vector2.up : Vector2.zero, false, false, i == 0); climbed |= motor.IsLedgeClimbing; if (ledge.CompletedCount > done) break; }
            Check("よじ登り", climbed && ledge.CompletedCount > done, ledge.LastRejection ?? ""); Object.DestroyImmediate(wall); return log.ToString();
        }

        // --- 交換所用。設置は次のフレームで操作が戻るため、段階に分けて呼ぶ。
        public static string BuyAndPreview(Vector3 stand, float price)
        {
            Begin(); Put(stand); long b = likes.Balance; if (likes.Balance > 0) likes.TrySpendLikes(likes.Balance); Check("残高不足では交換できない", !shop.TryPurchase("candy_cannon") && shop.Count("candy_cannon") == 0);
            likes.AddLikes((long)price * 2 + 5); int had = shop.Count("candy_cannon"); bool bought = shop.TryPurchase("candy_cannon"); Check("交換できる", bought && shop.Count("candy_cannon") == had + 1 && likes.Balance == (long)price + 5, "残高 " + likes.Balance + " 所持 " + shop.Count("candy_cannon"));
            Check("設置を始められる", shop.BeginPlacement("candy_cannon") && shop.IsPlacing && Time.timeScale == 0f); return log.ToString();
        }
        public static string TryBadSpots(Vector3 ok, Dictionary<string, Vector3> bad)
        {
            Begin(); int had = shop.Count("candy_cannon"), placed = shop.PlacedCount; string why;
            foreach (var pair in bad) { bool allowed = shop.ValidatePlacement("candy_cannon", pair.Value, Quaternion.identity, out why); bool put = !allowed && shop.TryPlace(pair.Value, Quaternion.identity); Check("設置できない：" + pair.Key, !allowed && !put, why); }
            Check("失敗しても個数は減らない", shop.Count("candy_cannon") == had && shop.PlacedCount == placed); Check("正しい足場は設置可能", shop.ValidatePlacement("candy_cannon", ok, Quaternion.identity, out why), why); return log.ToString();
        }
        public static PlacedCandyCannon Mine() { return Object.FindObjectsByType<PlacedCandyCannon>(FindObjectsSortMode.None).FirstOrDefault(c => c.CanBoard); }
        public static string FirePlaced(bool steer)
        {
            Begin(); var c = Mine(); if (!c) return "設置済みの大砲がありません"; long b = likes.Balance; float pitch = c.Pitch, yaw = c.transform.eulerAngles.y; Vector3 from = motor.transform.position;
            Check("設置した大砲に乗れる", Seat()); for (int i = 0; i < 20; i++) Step(1 / 60f, new Vector2(1, -1)); Check("乗ったまま向きと角度を変えられる", Mathf.Abs(Mathf.DeltaAngle(yaw, c.transform.eulerAngles.y)) > 10f && c.Pitch < pitch - 5f, "向き " + yaw.ToString("F0") + "→" + c.transform.eulerAngles.y.ToString("F0") + "° 角度 " + pitch.ToString("F0") + "→" + c.Pitch.ToString("F0") + "°");
            var state = shop.Capture().placed.First(p => p.instanceId == c.InstanceId); Check("変えた向きが記録される", Mathf.Abs(state.launchPitch - c.Pitch) < .01f && Quaternion.Angle(state.rotation, c.transform.rotation) < .1f && !state.spent);
            Step(1 / 60f, Vector2.zero, false, true); float top = 0, t = 0; while (flight.IsActive && t < 30f) { Step(1 / 60f, steer ? Vector2.up : Vector2.zero); t += 1 / 60f; top = Mathf.Max(top, motor.transform.position.y); } for (int i = 0; i < 20; i++) Step(1 / 60f);
            Vector3 d = motor.transform.position - from; Check("発射して着地し、通常操作へ戻る", !flight.IsActive && motor.IsGrounded && motor.Controller.enabled, "上昇 " + (top - from.y).ToString("F1") + "m 水平 " + new Vector2(d.x, d.z).magnitude.ToString("F1") + "m 高低差 " + d.y.ToString("F1") + "m");
            Check("飛翔でいいね！が増えない", likes.Balance == b && likes.PendingReward == 0); Check("使用済みになり、もう乗れない", c.Spent && !c.CanBoard && !flight.Board(c)); return log.ToString();
        }
        public static string RoundTrip()
        {
            Begin(); var a = shop.Capture(); string json = JsonUtility.ToJson(a); var back = JsonUtility.FromJson<ExchangeSaveState>(json); shop.Restore(back); shop.Restore(back); string again = JsonUtility.ToJson(shop.Capture()); int live = Object.FindObjectsByType<PlacedCandyCannon>(FindObjectsSortMode.None).Count(c => c.CanBoard);
            Check("保存→復元を2回くり返しても同じ内容で、増えない", json == again, json); Check("復元される大砲は未使用の物だけ", live == a.placed.Count(p => p.itemId == "candy_cannon" && !p.spent), "未使用 " + live + " / 記録 " + a.placed.Length); return log.ToString();
        }
    }
}
