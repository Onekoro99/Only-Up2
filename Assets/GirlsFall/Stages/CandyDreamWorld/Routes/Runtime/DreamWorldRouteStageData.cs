
using System;using UnityEngine;
namespace GirlsFall.DreamWorldRoutes {
[Serializable] public sealed class RouteSection {
 [Tooltip("生成したルート区間の識別名です。検証結果とHierarchyの対応に使用します。")] public string id;
 [Tooltip("区間の種類（road、bridge、jump、stairs）です。制作時の記録で、種類を変更する場合はBlender側のモデルも再生成してください。")] public string kind;
 [Tooltip("歩行部分または足場の幅（m）です。生成結果の記録値で、ここを変えるだけではモデルの幅は変わりません。")] public float width;
 [Tooltip("安全な迂回路として作成した区間です。有効な区間は主ルートの連続登頂テストとは別に検証します。")] public bool branch;
 [Tooltip("区間の中心線・足場中心のワールド座標（m）です。ルート検証用の記録値で、地形を編集する場合はBlender側の配置も合わせて再生成してください。")] public Vector3[] points;
 [Tooltip("ジャンプ区間で使うPrefab名です。CookieStepはクッキー、MacaronStepはマカロンを使います。")] public string pad;
 [Tooltip("隣り合うジャンプ足場の中心間隔（m）です。生成結果の記録値で、大きいほど必要な横移動距離が長くなります。")] public float step;
 [Tooltip("ジャンプ足場から下の回収地形までの深さの設計値（m）です。生成結果の記録値で、大きいほど失敗時に長く落下します。")] public float depth;
}
[CreateAssetMenu(menuName="Girls Fall/Dream World/Route Stage Data")]
public sealed class DreamWorldRouteStageData:ScriptableObject {
 [Header("開始地点とゴール")]
 [Tooltip("検証シーンの開始位置（ワールド座標m）です。再生成時にプレイヤーとマップ外からの復帰地点を配置します。")] public Vector3 start;
 [Tooltip("検証用ゴールの中心位置（ワールド座標m）です。再生成時に城前のゴール判定と円形足場を配置します。道・階段の位置は移動しません。")] public Vector3 goal;
 [Header("ルートの生成記録")]
 [Tooltip("Blenderで生成した主ルートと迂回路の記録です。追加・位置変更を行う場合は生成モデルも更新してください。編集だけでは地形・足場を再生成しません。")] public RouteSection[] sections;
 [Tooltip("大地を生成した格子間隔（m）です。生成後の記録値で、Inspector上の編集だけではメッシュの細かさは変わりません。")] public float gridSpacing=3;
 [Header("検証シーンの表示")]
 [Tooltip("カメラが描画する最遠距離（m）です。大きいほど遠い山や城まで表示し、描画負荷が増える場合があります。再生成時に反映します。")] public float cameraFarDistance=1500;
 [Tooltip("Sceneビューで区間名を表示します。Play中はHUDが自動的に非表示にし、ゲーム画面を隠しません。再生成時に反映します。")] public bool showEditorLabels=true;
}
}
