using System.IO;
using System.Reflection;
using OnlyUpPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.Workshop.Editor
{
    // お菓子工房の試遊メニュー。シーンは変更せず、本番のセーブデータも使わない。
    [InitializeOnLoad]
    public static class WorkshopPlay
    {
        const string Menu = "Tools/Girls Fall/B2 Sweets Workshop/";
        const string Pending = "Workshop.Pending", Previous = "Workshop.PreviousStart", Spot = "Workshop.Spot";
        const string TestSaveFolder = "Library/WorkshopPlaySave";

        static readonly Vector3[] Positions =
        {
            new Vector3(-269f, 25.5f, -268f), new Vector3(-246f, 21f, -275.5f), new Vector3(-240f, 21f, -272f),
            new Vector3(-258f, 28.5f, -231f), new Vector3(-262f, 32.2f, -238.3f), new Vector3(-222f, 35.5f, -236f)
        };
        static readonly float[] Yaws = { 90f, 0f, 110f, 0f, 90f, 290f };

        static WorkshopPlay() { EditorApplication.playModeStateChanged += OnPlayModeChanged; }

        [MenuItem(Menu + "1 - 工房の入口から遊ぶ")] static void P0() { Go(0); }
        [MenuItem(Menu + "2 - グミクマの近道から遊ぶ（上級）")] static void P1() { Go(1); }
        [MenuItem(Menu + "3 - オーブン側の道から遊ぶ")] static void P2() { Go(2); }
        [MenuItem(Menu + "4 - 北の窓から外壁へ出る")] static void P3() { Go(3); }
        [MenuItem(Menu + "5 - 吹き抜けの横断から遊ぶ")] static void P4() { Go(4); }
        [MenuItem(Menu + "6 - 出口の手前から遊ぶ")] static void P5() { Go(5); }

        // 再生中に選んだ場合は、その場所へ移動する。
        public static void Go(int spot)
        {
            if (EditorApplication.isPlaying)
            {
                if (SceneManager.GetActiveScene().path == WorkshopBuild.ScenePath) Place(spot);
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (SceneManager.GetActiveScene().path != WorkshopBuild.ScenePath) EditorSceneManager.OpenScene(WorkshopBuild.ScenePath);
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetInt(Spot, spot); SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(WorkshopBuild.ScenePath);
            EditorApplication.isPlaying = true;
        }

        // シーンが読み込まれる前に、進行セーブの保存先を試遊専用フォルダーへ切り替える。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void UseTestSave()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            var field = typeof(SaveDataManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null)
            {
                Debug.LogError("試遊用セーブへ切り替えられないため、再生を中止しました。");
                EditorApplication.isPlaying = false; return;
            }
            string folder = Path.GetFullPath(TestSaveFolder);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            field.SetValue(null, new SaveDataManager(folder));
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Place(SessionState.GetInt(Spot, 0));
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string previous = SessionState.GetString(Previous, "");
                EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene =
                    string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Pending, false);
            }
        }

        static void Place(int spot)
        {
            var motor = Object.FindFirstObjectByType<PrototypePlayerMotor>();
            if (!EditorApplication.isPlaying || !motor) return;
            motor.Teleport(Positions[spot] + Vector3.up * .15f, Quaternion.Euler(0f, Yaws[spot], 0f));
            var falls = motor.GetComponent<FallTracker>(); if (falls) falls.ResetTracking();
            var orbit = Object.FindFirstObjectByType<ThirdPersonOrbitCamera>(); if (!orbit) return;
            orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw, Yaws[spot]) / orbit.Sensitivity, 0f)); orbit.SnapToTarget();
        }
    }
}
