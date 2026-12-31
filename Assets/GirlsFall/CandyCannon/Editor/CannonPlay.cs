using System.IO;
using System.Reflection;
using OnlyUpPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.Cannon.Editor
{
    // 大砲の試遊メニュー。本番のセーブは使わず、シーンも変更しない。
    [InitializeOnLoad]
    public static class CannonPlay
    {
        const string Menu = "Tools/Girls Fall/Candy Cannon/", Pending = "Cannon.Pending", Previous = "Cannon.PreviousStart", Spot = "Cannon.Spot", SaveFolder = "Library/CannonPlaySave";
        static readonly Vector3[] Positions = { new Vector3(-325.1f, 78f, -40.2f), new Vector3(-333.5f, 81f, -7f), new Vector3(-309.7f, 78.8f, -34.1f), new Vector3(-94f, 135f, -30f) };
        static readonly float[] Yaws = { 285f, 60f, 250f, 90f };
        static CannonPlay() { EditorApplication.playModeStateChanged += Changed; }

        [MenuItem(Menu + "1 - マシュマロ終点から遊ぶ", false, 1)] static void P0() { Go(0); }
        [MenuItem(Menu + "2 - 固定式の大砲の前から遊ぶ", false, 2)] static void P1() { Go(1); }
        [MenuItem(Menu + "3 - 最後のマシュマロから遊ぶ", false, 3)] static void P2() { Go(2); }
        [MenuItem(Menu + "4 - S3の入口から遊ぶ", false, 4)] static void P3() { Go(3); }
        [MenuItem(Menu + "再生中 - 試遊用にいいね！を500増やす", false, 30)] static void Likes() { var l = Object.FindFirstObjectByType<LikesSystem>(); if (l) l.AddLikes(500); }
        [MenuItem(Menu + "再生中 - 試遊用にいいね！を500増やす", true)] static bool CanLikes() { var l = EditorApplication.isPlaying ? Object.FindFirstObjectByType<LikesSystem>() : null; return l && l.IsPreview; }

        // 検証用。自動保存のある本編シーンを、隔離したセーブ先で再生する。シーンは変更しない。
        public static void GoGameplayForTest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty) return;
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)); SessionState.SetInt(Spot, -1); SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/CandyKingdom/Scenes/CandyTown_EnclosedWorld.unity"); EditorApplication.isPlaying = true;
        }
        public static void Go(int spot)
        {
            if (EditorApplication.isPlaying) { if (SceneManager.GetActiveScene().path == CannonStage.ScenePath) Place(spot); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (SceneManager.GetActiveScene().path != CannonStage.ScenePath) EditorSceneManager.OpenScene(CannonStage.ScenePath);
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)); SessionState.SetInt(Spot, spot); SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(CannonStage.ScenePath); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void UseTestSave()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            var field = typeof(SaveDataManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null) { Debug.LogError("試遊用セーブへ切り替えられないため、再生を中止しました。"); EditorApplication.isPlaying = false; return; }
            string folder = Path.GetFullPath(SaveFolder); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder); field.SetValue(null, new SaveDataManager(folder));
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Place(SessionState.GetInt(Spot, 0));
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string previous = SessionState.GetString(Previous, ""); SessionState.SetBool(Pending, false);
            EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }
        static void Place(int spot)
        {
            var motor = Object.FindFirstObjectByType<PrototypePlayerMotor>(); if (!EditorApplication.isPlaying || !motor || spot < 0) return;
            motor.Teleport(Positions[spot] + Vector3.up * .15f, Quaternion.Euler(0, Yaws[spot], 0)); var falls = motor.GetComponent<FallTracker>(); if (falls) falls.ResetTracking();
            var orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); if (!orbit) return; orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw, Yaws[spot]) / orbit.Sensitivity, 0)); orbit.SnapToTarget();
        }
    }
}
