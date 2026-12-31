using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using OnlyUpPrototype;

namespace GirlsFall.MysteryTower.Editor {
    [InitializeOnLoad]
    public static class MysteryTowerExplorationV2 {
        private const string ScenePath = "Assets/GirlsFall/Areas/CandyKingdom/MysteryTower/ExplorationV2/CandyKingdom_MysteryTower_Exploration_v2.unity";
        private const string Pending = "MysteryTowerExplorationV2.Pending";
        private const string Previous = "MysteryTowerExplorationV2.Previous";
        private const string GroundStart = "MysteryTowerExplorationV2.Ground";

        static MysteryTowerExplorationV2() {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower V2/1 - Open Test Scene")]
        public static void Open() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path == ScenePath) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower V2/2 - Play from M0")]
        public static void PlayM0() => Launch(false);

        [MenuItem("Tools/Girls Fall/Mystery Tower V2/3 - Play from Start A")]
        public static void PlayA() => Launch(true);

        private static void Launch(bool groundStart) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Open();
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(GroundStart, groundStart);
            SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state) {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredEditMode) {
                var previousScene = SessionState.GetString(Previous, "");
                EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene =
                    string.IsNullOrEmpty(previousScene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScene);
                SessionState.SetBool(Pending, false);
            }
            if (state == PlayModeStateChange.EnteredPlayMode && !SessionState.GetBool(GroundStart, false))
                EditorApplication.delayCall += PlaceAtM0;
        }

        private static void PlaceAtM0() {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath) return;
            var motor = Object.FindFirstObjectByType<PrototypePlayerMotor>();
            if (!motor) return;
            motor.Teleport(new Vector3(-252.73f, 15.15f, -322.42f), Quaternion.identity);
            var camera = Camera.main ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            if (!camera) return;
            camera.ApplyLook(new Vector2(Mathf.DeltaAngle(camera.Yaw, 35) / camera.Sensitivity, 0));
            camera.SnapToTarget();
        }
    }
}
