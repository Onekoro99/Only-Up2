using System.IO;
using System.Reflection;
using OnlyUpPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.S3Pipes.Editor
{
    // S3キャンディ立体迷宮の試遊メニュー。本番のセーブは使わず、シーンも変更しない。
    [InitializeOnLoad]
    public static class S3Play
    {
        const string Menu = "Tools/Girls Fall/S3 Candy Pipes/", Pending = "S3Pipes.Pending", Previous = "S3Pipes.PreviousStart", Spot = "S3Pipes.Spot", SaveFolder = "Library/S3PipesPlaySave";
        static readonly Vector3[] Positions = { new Vector3(-94f, 135f, -30f), new Vector3(-333.5f, 81f, -7f), new Vector3(-57.7f, 145f, -53.5f), new Vector3(1.8f, 150f, -80.2f), new Vector3(40f, 155.1f, -89f), new Vector3(42f, 175.1f, -58f), new Vector3(42f, 200.1f, -110f), new Vector3(80f, 225.1f, -157f) };
        static readonly float[] Yaws = { 90f, 60f, 135f, 90f, 180f, 90f, 270f, 90f };
        static S3Play() { EditorApplication.playModeStateChanged += Changed; }

        [MenuItem(Menu + "0 - 検証シーンを開く", false, 0)] static void Open() { if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(S3Pipes.ScenePath); }
        [MenuItem(Menu + "1 - S3の入口から遊ぶ", false, 11)] static void P0() { Go(0); }
        [MenuItem(Menu + "2 - S2の大砲から遊ぶ", false, 12)] static void P1() { Go(1); }
        [MenuItem(Menu + "3 - 見晴らし台（145m）から遊ぶ", false, 13)] static void P2() { Go(2); }
        [MenuItem(Menu + "4 - 導入区間の終盤（150m）から遊ぶ", false, 14)] static void P3() { Go(3); }

        [MenuItem(Menu + "5 - 立体交差（155m）から遊ぶ", false, 15)] static void P4() { Go(4); }
        [MenuItem(Menu + "6 - 迷宮（175m）から遊ぶ", false, 16)] static void P5() { Go(5); }
        [MenuItem(Menu + "7 - 最終区間（200m）から遊ぶ", false, 17)] static void P6() { Go(6); }
        [MenuItem(Menu + "8 - 出口（S4の手前）から遊ぶ", false, 18)] static void P7() { Go(7); }

        public static void Go(int spot)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != S3Pipes.ScenePath) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(S3Pipes.ScenePath); }
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)); SessionState.SetInt(Spot, spot); SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(S3Pipes.ScenePath); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void IsolateSave()
        {
            if (!SessionState.GetBool(Pending, false)) return; var field = typeof(SaveDataManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null) { Debug.LogError("試遊用セーブへ切り替えられないため、再生を中止しました。"); EditorApplication.isPlaying = false; return; }
            string folder = Path.GetFullPath(SaveFolder); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder); field.SetValue(null, new SaveDataManager(folder));
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Place(SessionState.GetInt(Spot, 0));
            if (state != PlayModeStateChange.EnteredEditMode) return; string previous = SessionState.GetString(Previous, ""); SessionState.SetBool(Pending, false);
            EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }
        static void Place(int spot) { View(Positions[spot], Yaws[spot], 0); }
        public static void View(Vector3 at, float yaw, float pitch)
        {
            var motor = Object.FindFirstObjectByType<PrototypePlayerMotor>(); if (!EditorApplication.isPlaying || !motor) return;
            motor.Teleport(at + Vector3.up * .15f, Quaternion.Euler(0, yaw, 0)); var falls = motor.GetComponent<FallTracker>(); if (falls) falls.ResetTracking();
            var orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); if (!orbit) return; orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw, yaw) / orbit.Sensitivity, pitch / orbit.Sensitivity)); orbit.SnapToTarget();
        }
    }
}
