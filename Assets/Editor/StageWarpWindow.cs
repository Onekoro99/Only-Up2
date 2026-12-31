using UnityEditor;
using UnityEngine;

namespace GirlsFall.StageWarp.Editor
{
    public sealed class StageWarpWindow : EditorWindow
    {
        Vector2 scroll;

        [MenuItem("Tools/Girls Fall/Stage Warp Window", false, 0)]
        public static void Open() { GetWindow<StageWarpWindow>("Stage Warp").minSize = new Vector2(380f, 300f); }

        void OnInspectorUpdate() { Repaint(); }

        void OnGUI()
        {
            var data = StageWarpTool.LoadData();
            if (!data) { EditorGUILayout.HelpBox("ワープ先のデータがありません: " + StageWarpTool.DataPath, MessageType.Error); return; }

            EditorGUILayout.HelpBox(EditorApplication.isPlaying
                ? "再生中：プレイヤーをすぐに移動します。"
                : "編集中：プレイヤーの配置とSceneビューを移動します。Ctrl+Zで戻せます。保存するとプレイヤーの初期位置も変わります。", MessageType.Info);

            var serialized = new SerializedObject(data); serialized.Update();
            var points = serialized.FindProperty("points");
            StageWarpData.Point warp = null, capture = null, focus = null;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < points.arraySize; i++)
            {
                var item = points.GetArrayElementAtIndex(i); var point = data.points[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(!point.registered))
                        {
                            if (GUILayout.Button(new GUIContent(point.label, "この地点へプレイヤーを移動します。"), GUILayout.Height(26f))) warp = point;
                            if (GUILayout.Button(new GUIContent("見る", "プレイヤーは動かさず、Sceneビューだけをこの地点へ向けます。"), GUILayout.Width(44f), GUILayout.Height(26f))) focus = point;
                        }
                        if (GUILayout.Button(new GUIContent("現在位置を登録", "プレイヤーの今の位置と向きで、この地点の座標を上書きします。再生中の登録も停止後に残ります。"), GUILayout.Width(110f), GUILayout.Height(26f))) capture = point;
                    }
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("footPosition"), new GUIContent("足元の座標", "プレイヤーの足元を置くワールド座標（m）です。Yは床の上面の高さです。"));
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("yaw"), new GUIContent("向き（度）", "0で北（+Z）、90で東（+X）を向き、増やすほど右へ回ります。"));
                }
            }
            EditorGUILayout.EndScrollView();
            if (serialized.ApplyModifiedProperties()) AssetDatabase.SaveAssetIfDirty(data);
            if (GUILayout.Button(new GUIContent("データファイルを選択", "名前や判定用オブジェクト名も含めて、Inspectorで編集できます。"))) { Selection.activeObject = data; EditorGUIUtility.PingObject(data); }

            if (warp != null) StageWarpTool.Warp(warp.id);
            if (focus != null) StageWarpTool.Focus(focus);
            if (capture != null) StageWarpTool.Capture(data, capture);
        }
    }
}
