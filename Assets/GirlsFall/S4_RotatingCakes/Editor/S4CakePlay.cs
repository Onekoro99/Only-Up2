using System.IO;
using OnlyUpPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.RotatingCakes.Editor
{
    // S4回転ケーキ群の試遊メニュー。本番のセーブは使わず、シーンも変更しない。
    [InitializeOnLoad]
    public static class S4CakePlay
    {
        const string Menu = "Tools/Girls Fall/S4 Rotating Cakes/", Pending = "S4Cakes.Pending", Previous = "S4Cakes.PreviousStart", Spot = "S4Cakes.Spot";
        static readonly string[] Ids = { "S3", "M", "R1", "R2", "E", "LINK" };
        static S4CakePlay() { EditorApplication.playModeStateChanged += Changed; }
        [MenuItem(Menu + "0 - 検証シーンを開く", false, 0)] static void Open() { if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(S4Cakes.ScenePath); }
        [MenuItem(Menu + "1 - S3出口から遊ぶ", false, 11)] static void P0() { Go(0); }
        [MenuItem(Menu + "2 - 導入マカロンから遊ぶ", false, 12)] static void P1() { Go(1); }
        [MenuItem(Menu + "3 - 休憩床R1から遊ぶ", false, 13)] static void P2() { Go(2); }
        [MenuItem(Menu + "4 - 休憩床R2から遊ぶ", false, 14)] static void P3() { Go(3); }
        [MenuItem(Menu + "5 - 回転区間の終点から遊ぶ", false, 15)] static void P4() { Go(4); }
        [MenuItem(Menu + "6 - S5接続の手前から遊ぶ", false, 16)] static void P5() { Go(5); }
        public static void Go(int spot)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != S4Cakes.ScenePath) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(S4Cakes.ScenePath); }
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)); SessionState.SetInt(Spot, spot); SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(S4Cakes.ScenePath); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void IsolateSave() { if (SessionState.GetBool(Pending, false)) SaveDataManager.UseStorageForTests(Path.GetFullPath("Library/S4CakesPlaySave")); }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Place(SessionState.GetInt(Spot, 0));
            if (state != PlayModeStateChange.EnteredEditMode) return; string previous = SessionState.GetString(Previous, ""); SessionState.SetBool(Pending, false);
            EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }
        static void Place(int spot)
        {
            var L = S4Cakes.Layout(); Vector3 at = spot == 0 ? new Vector3(80, 225.08f, -160) : spot == 5 ? new Vector3(94, 274, -76) : L.Get(Ids[spot]).Top; Vector3 to = spot == 0 ? L.Get("M").Top : spot == 1 ? L.Get("C1").Top : spot == 2 ? L.Get("C2").Top : spot == 3 ? L.Get("E").Top : spot == 4 ? new Vector3(117, 238, -130) : new Vector3(90, 305, -15); to -= at; View(at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0);
        }
        public static void View(Vector3 at, float yaw, float pitch)
        {
            var motor = Object.FindFirstObjectByType<PrototypePlayerMotor>(); if (!EditorApplication.isPlaying || !motor) return;
            motor.Teleport(at + Vector3.up * .15f, Quaternion.Euler(0, yaw, 0)); var falls = motor.GetComponent<FallTracker>(); if (falls) falls.ResetTracking();
            var orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); if (!orbit) return; orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw, yaw) / orbit.Sensitivity, pitch / orbit.Sensitivity)); orbit.SnapToTarget();
        }
    }
}
