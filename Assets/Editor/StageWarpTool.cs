using System.Linq;
using CandyKingdom.Motion;
using OnlyUpPrototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.StageWarp.Editor
{
    // 各ステージの開始地点へプレイヤーを移動する開発用ツール。ゲーム本体には含まれない。
    public static class StageWarpTool
    {
        public const string DataPath = "Assets/Editor/StageWarpData.asset";
        const string Menu = "Tools/Girls Fall/Stage Warp/", Tag = "[Stage Warp] ";

        [MenuItem(Menu + "スタート地点（0m）", false, 0)] static void Start0() { Warp("START"); }
        [MenuItem(Menu + "S1 お菓子の街", false, 20)] static void S1() { Warp("S1"); }
        [MenuItem(Menu + "S2 クッキーの大渓谷", false, 21)] static void S2() { Warp("S2"); }
        [MenuItem(Menu + "S3 キャンディ立体迷宮", false, 22)] static void S3() { Warp("S3"); }
        [MenuItem(Menu + "S4 マカロン浮遊群島", false, 23)] static void S4() { Warp("S4"); }
        [MenuItem(Menu + "S5 天空のケーキ山脈", false, 24)] static void S5() { Warp("S5"); }
        [MenuItem(Menu + "S6 天空のお菓子城", false, 25)] static void S6() { Warp("S6"); }

        public static StageWarpData LoadData() { return AssetDatabase.LoadAssetAtPath<StageWarpData>(DataPath); }

        static bool Fail(string message, Object context = null) { Debug.LogError(Tag + message, context); return false; }
        static string SceneName { get { return SceneManager.GetActiveScene().name; } }

        public static bool Warp(string id)
        {
            var data = LoadData();
            if (!data) return Fail("ワープ先のデータがありません: " + DataPath);
            var point = data.Find(id);
            if (point == null) return Fail("ワープ先「" + id + "」がデータにありません。", data);
            if (!point.registered) return Fail("「" + point.label + "」の座標が未登録です。Stage Warp Window の「現在位置を登録」で設定してください。", data);

            GameObject player; string error;
            if (!FindPlayer(out player, out error)) return Fail(error);
            if (!string.IsNullOrEmpty(point.stageObject) && !StageExists(point.stageObject))
                return Fail("シーン「" + SceneName + "」に「" + point.label + "」（" + point.stageObject + "）がありません。ステージのあるシーンを開いてください。");
            float ground;
            if (!FindGround(point.footPosition, player.transform, out ground))
                return Fail("シーン「" + SceneName + "」では、「" + point.label + "」の座標 " + point.footPosition.ToString("F1") + " に床がありません。落下を防ぐため移動しませんでした。", data);

            var controller = player.GetComponent<CharacterController>();
            var position = point.footPosition + Vector3.up * FootToPivot(controller);
            var rotation = Quaternion.Euler(0f, point.yaw, 0f);
            if (EditorApplication.isPlaying) WarpInPlay(player, controller, position, rotation, point.yaw);
            else WarpInEdit(player, position, rotation, point);
            Debug.Log(Tag + point.label + " へ移動しました。足元 " + point.footPosition.ToString("F2"), player);
            return true;
        }

        static void WarpInPlay(GameObject player, CharacterController controller, Vector3 position, Quaternion rotation, float yaw)
        {
            if (player.GetComponent<AutoSaveController>())
                Debug.LogWarning(Tag + "このシーンは自動保存が有効です。移動先の位置が進行セーブに記録されることがあります。", player);

            // 移動による高さの差を、落下報酬として数えさせない。
            var likes = player.GetComponent<LikesSystem>(); if (likes) likes.CancelUnconfirmedFallForManualReturn();

            // 有効なままだと元の位置へ引き戻されるため、必ず無効にしてから動かす。
            controller.enabled = false;
            player.transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            Physics.SyncTransforms();

            // Teleportも同じ手順で置き直し、落下速度・慣性・ダッシュ・よじ登りを消す。
            var motor = player.GetComponent<PrototypePlayerMotor>(); if (motor) motor.Teleport(position, rotation);
            var falls = player.GetComponent<FallTracker>(); if (falls) falls.ResetTracking();
            var motion = player.GetComponent<CandyMotionDriver>(); if (motion) motion.ResetTracking();
            var orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>();
            if (!orbit) return;
            orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw, yaw) / orbit.Sensitivity, 0f)); orbit.SnapToTarget();
        }

        static void WarpInEdit(GameObject player, Vector3 position, Quaternion rotation, StageWarpData.Point point)
        {
            Undo.RecordObject(player.transform, "Stage Warp: " + point.label);
            player.transform.SetPositionAndRotation(position, rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            Selection.activeGameObject = player;
            Focus(point);
        }

        public static void Focus(StageWarpData.Point point)
        {
            var view = SceneView.lastActiveSceneView;
            if (!view) { Debug.LogWarning(Tag + "Sceneビューが開いていないため、カメラは移動しませんでした。"); return; }
            view.LookAt(point.footPosition + Vector3.up, Quaternion.Euler(25f, point.yaw, 0f), 8f, false, true); view.Repaint();
        }

        // プレイヤーの今の位置と向きを、ワープ先として保存する。再生中でも停止後に残る。
        public static bool Capture(StageWarpData data, StageWarpData.Point point)
        {
            GameObject player; string error;
            if (!FindPlayer(out player, out error)) return Fail(error);
            var foot = player.transform.position - Vector3.up * FootToPivot(player.GetComponent<CharacterController>());
            float ground;
            if (!FindGround(foot, player.transform, out ground)) return Fail("プレイヤーの足元に床がないため、登録しませんでした。床の上に立ってから登録してください。", player);
            foot.y = ground;
            Undo.RecordObject(data, "Stage Warp: 現在位置を登録");
            point.footPosition = foot; point.yaw = Mathf.Repeat(player.transform.eulerAngles.y, 360f); point.registered = true;
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log(Tag + point.label + " を " + foot.ToString("F2") + " / 向き " + point.yaw.ToString("F0") + "° に登録しました。", data);
            return true;
        }

        // PrototypePlayerMotorを持つものを優先し、なければCharacterControllerが1つだけの場合に採用する。
        static bool FindPlayer(out GameObject player, out string error)
        {
            player = null; error = null;
            var motors = Object.FindObjectsByType<PrototypePlayerMotor>(FindObjectsSortMode.None).Select(m => m.gameObject).Where(g => g.GetComponent<CharacterController>()).ToArray();
            var found = motors.Length > 0 ? motors : Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Select(c => c.gameObject).ToArray();
            if (found.Length == 1) { player = found[0]; return true; }
            error = found.Length == 0
                ? "シーン「" + SceneName + "」にプレイヤー（CharacterController付き）がいません。ステージのあるシーンを開いてください。"
                : "プレイヤーの候補が複数あり、特定できません: " + string.Join("、", found.Select(g => g.name).ToArray());
            return false;
        }

        // 作り直しで元のステージが非表示になっている場合もあるため、非表示も含める。乗れるかどうかは床で判断する。
        static bool StageExists(string prefix)
        {
            return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(t => t.name.StartsWith(prefix, System.StringComparison.Ordinal));
        }

        static bool FindGround(Vector3 foot, Transform player, out float height)
        {
            Physics.SyncTransforms(); height = 0f; float best = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(foot + Vector3.up * .5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(player) && hit.distance < best) { best = hit.distance; height = hit.point.y; }
            return best < float.MaxValue;
        }

        static float FootToPivot(CharacterController c)
        {
            float scale = Mathf.Abs(c.transform.lossyScale.y);
            return (c.height * .5f - c.center.y) * scale + c.skinWidth;
        }
    }
}
