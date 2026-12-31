using System;using System.Collections.Generic;using UnityEngine;
namespace GirlsFall.CandyCliff {
[Serializable] public sealed class CliffRouteEdge {
[Tooltip("このジャンプの出発足場です。生成結果の記録で、通常は手動変更しません。")] public Transform from;
[Tooltip("このジャンプの着地足場です。生成結果の記録で、通常は手動変更しません。")] public Transform to;
[Tooltip("出発足場の歩ける幅（m）です。生成時の記録です。")] public float fromWidth;
[Tooltip("着地足場の歩ける幅（m）です。生成時の記録です。")] public float toWidth;
[Tooltip("分岐ルートなら有効です。到達検証とルートの識別に使う生成記録です。")] public bool branch;
}
public sealed class CandyCliffStageLayout:MonoBehaviour {
[Header("生成設定とステージ参照")]
[Tooltip("高さ・幅・区間ごとの足場サイズ・装飾密度などを編集する設定アセットです。変更後はEditorの再生成メニューを実行します。")] public CandyCliffStageDefinition definition;
[Tooltip("新規開始・マップ外への緊急復帰に使う出発位置です。通常の落下は下の足場や地面へ着地します。")] public Transform start;
[Tooltip("頂上の既存PrototypeGoalを載せたオブジェクトです。位置は生成結果です。")] public Transform goal;
[Header("生成されたルート")]
[Tooltip("スタートから頂上までの足場一覧です。Inspectorで個別に選択して移動・回転・大きさを調整できます。手動変更後は到達検証を実行してください。")] public List<Transform> mainPlatforms=new List<Transform>();
[Tooltip("本線と分岐の各ジャンプを記録します。生成結果の検証用です。通常は直接編集しません。")] public List<CliffRouteEdge> edges=new List<CliffRouteEdge>();
}
}
