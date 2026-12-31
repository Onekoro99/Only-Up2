using System;using UnityEngine;
namespace GirlsFall.ParallelCourses {
[Serializable] public sealed class CoursePoint {
 [Tooltip("足場上面の位置（m）です。生成記録で、直接編集してもモデルは動きません。")] public Vector3 position;
 [Tooltip("この足場へ跳び移る区間の記録です。プレイヤーの入力を自動化する設定ではありません。")] public bool jump;
 [Tooltip("この足場への移動でよじ登りを使う記録です。")] public bool mantle;
 [Tooltip("着地面の幅（m）です。生成・検証用の記録です。")] public float width;
 [Tooltip("動く足場のHierarchy名です。空欄は静止足場です。生成記録です。")] public string dynamicName;
}
[Serializable] public sealed class CourseSection {
 [Tooltip("専用ステージの識別名です。")] public string code;
 [Tooltip("専用ステージの日本語表示名です。")] public string title;
 [Tooltip("このステージの足場・歩行部の生成記録です。")] public CoursePoint[] points;
 [Tooltip("基準Aルートから割り当てた自動検証時間の目安（秒）です。人の攻略時間ではありません。")] public float budgetSeconds;
}
[Serializable] public sealed class IndependentRoute {
 [Tooltip("入口の識別文字です。")] public string letter;
 [Tooltip("入口の日本語名です。")] public string title;
 [Tooltip("地上の開始位置（m）です。ゲーム中に任意ワープさせる機能ではありません。")] public Vector3 start;
 [Tooltip("ここに記録された番号の既存ステージから共通ルートに合流します。")] public int mergeStage;
 [Tooltip("合流前に攻略する専用ステージの記録です。")] public CourseSection[] sections;
}
public sealed class ParallelCourseLayout:ScriptableObject {
 [Tooltip("作業直前に開いていたSceneです。戻すメニューで使用します。")] public string previousScene;
 [Tooltip("基準にした既存GrayboxのSceneです。")] public string originalScene;
 [Tooltip("Aのステージ別の自動検証時間（秒）です。人の初見攻略時間ではありません。")] public float[] baselineStageSeconds;
 [Tooltip("A〜Dの地上の開始位置と専用区間です。")] public IndependentRoute[] routes;
}
[Serializable] public sealed class BaselineTiming {public float[] stageSeconds;public float total;}
}
