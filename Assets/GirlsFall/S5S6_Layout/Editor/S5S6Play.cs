using System.IO;
using System.Linq;
using GirlsFall.RotatingCakes.Editor;
using OnlyUpPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.MapLayout.Editor
{
    // S5・S6配置改修シーンの試遊メニュー。本番のセーブは使わず、シーンも変更しない。
    [InitializeOnLoad]
    public static class S5S6Play
    {
        const string Menu = "Tools/Girls Fall/S5・S6 Layout/", Pending = "S5S6.Pending", Previous = "S5S6.PreviousStart", Spot = "S5S6.Spot", Target = "S5S6.Scene";
        public const string SaveFolder = "Library/S5S6LayoutPlaySave";
        static S5S6Play() { EditorApplication.playModeStateChanged += Changed; }
        [MenuItem(Menu + "0 - 検証シーンを開く", false, 0)] static void Open() { if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(S5S6Layout.ScenePath); }
        [MenuItem(Menu + "1 - S4の終わり（S5接続の手前）から遊ぶ", false, 11)] static void P0() { Go(0, S5S6Layout.ScenePath); }
        [MenuItem(Menu + "2 - S5の開始（305m）から遊ぶ", false, 12)] static void P1() { Go(1, S5S6Layout.ScenePath); }
        [MenuItem(Menu + "3 - S5-2の開始（337m）から遊ぶ", false, 13)] static void P2() { Go(2, S5S6Layout.ScenePath); }
        [MenuItem(Menu + "4 - S5-3の開始（368m・S3側へ寄せた通路）から遊ぶ", false, 14)] static void P3() { Go(3, S5S6Layout.ScenePath); }
        [MenuItem(Menu + "5 - S6の開始（400m）から遊ぶ", false, 15)] static void P4() { Go(4, S5S6Layout.ScenePath); }
        [MenuItem(Menu + "6 - S6-2の開始（427m）から遊ぶ", false, 16)] static void P5() { Go(5, S5S6Layout.ScenePath); }
        [MenuItem(Menu + "7 - S6-3の開始（453m・ゴール前）から遊ぶ", false, 17)] static void P6() { Go(6, S5S6Layout.ScenePath); }
        public static void Go(int spot, string scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != scene) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(scene); }
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)); SessionState.SetInt(Spot, spot); SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void IsolateSave() { if (SessionState.GetBool(Pending, false)) SaveDataManager.UseStorageForTests(Path.GetFullPath(SaveFolder)); }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Place(SessionState.GetInt(Spot, 0));
            if (state != PlayModeStateChange.EnteredEditMode) return; string previous = SessionState.GetString(Previous, ""); SessionState.SetBool(Pending, false);
            EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }
        static void Place(int spot)
        {
            if (spot < 0) return;
            if (spot == 0) { S4CakePlay.View(new Vector3(94, 274, -76), 0, 0); return; }
            // つなぎ目の床に立ち、これから進む通路の方向を向く。
            Vector3 at = S5S6Layout.NewJoint()[spot - 1]; at.y = S5S6Layout.Joint[spot - 1].y + .6f;
            string stage = spot < 4 ? "Stage_5_天空のケーキ山脈" : "Stage_6_天空のお菓子城", fork = "S" + (spot < 4 ? 5 : 6) + "_Fork" + ((spot - 1) % 3 + 1) + "_SAFE";
            var ledge = GameObject.Find("CandyKingdom_Area01_Graybox").transform.Find(stage + "/" + fork + "/Continuous_Roof_Ledge_Bridge"); var v = ledge.GetComponent<MeshFilter>().sharedMesh.vertices; Vector3 to = ledge.TransformPoint(v[24]) - at;
            S4CakePlay.View(at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0);
        }
    }
}
