using UnityEngine;
namespace GirlsFall.CandyAreaGraybox {
public sealed class CandyAreaLayout:ScriptableObject {
 [Tooltip("生成に使った設定です。再生成する場合はこの設定を編集します。")] public CandyAreaDefinition definition;
 [Tooltip("生成された39経路等の記録です。安全・高難度・下層からの接続を区別します。")] public GrayboxPath[] paths;
 [Tooltip("6ステージの開始点と最後のゴール点のワールド座標（m）です。生成後の記録です。")] public Vector3[] stageEntries;
 [Tooltip("最下層への開始位置（m）です。生成後の記録です。")] public Vector3 spawn;
 [Tooltip("エリア最終ゴール位置（m）です。生成後の記録です。")] public Vector3 goal;
 [Tooltip("指定した落下テストを開始する空中の座標（m）です。通常のプレイでワープを行う機能ではありません。")] public Vector3[] fallDepartures;
 [Tooltip("落下先として想定するステージ番号です。生成後の検証用記録です。")] public int[] fallStages;
}
}
