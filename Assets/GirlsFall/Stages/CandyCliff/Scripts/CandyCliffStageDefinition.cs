using System;using UnityEngine;
namespace GirlsFall.CandyCliff {
[Serializable] public sealed class CliffAreaSettings {
[Tooltip("エリアの表示名です。Inspectorで区間を識別するために使います。")] public string areaName;
[Range(.5f,.95f),Tooltip("1回のジャンプで登る高さ（m）です。大きいほど高く跳ぶ必要があります。既存の最大上昇量より余裕を取り、0.95m以下にしてください。")] public float rise=.78f;
[Range(1.4f,5),Tooltip("通常足場の歩ける部分の幅（m）です。小さいほど着地が難しく、大きいほど余裕が増えます。")] public float platformWidth=2.4f;
[Range(.3f,.9f),Tooltip("足場の端と次の端の間隔（m）です。大きいほど遠いジャンプが必要です。中心間距離ではありません。")] public float edgeGap=.6f;
}
[CreateAssetMenu(menuName="Girls Fall/Candy Cliff/Stage Definition")]
public sealed class CandyCliffStageDefinition:ScriptableObject {
[Header("ステージの規模")]
[Range(40,500),Tooltip("スタートからゴールまでの高さ（m）です。増やすと同じジャンプ性能を保ちながら足場数が増えます。初期値200mです。")] public float height=200;
[Range(60,140),Tooltip("崖本体の横幅（m）です。大きいほど一周の登山ルートが長くなります。初期値100mです。")] public float width=100;
[Range(50,120),Tooltip("崖本体の奥行き（m）です。大きいほど側面・背面のルートが長くなります。初期値80mです。")] public float depth=80;
[Header("装飾と再生成")]
[Tooltip("モデルの種類・飾りの配置を決める乱数の種です。同じ値なら同じ装飾になります。ジャンプ性能は変えません。")] public int seed=2710;
[Range(0,2),Tooltip("イチゴ・キャンディなどの装飾密度です。0は追加装飾なし、1は標準、2は多めです。大きいほど描画する数が増えます。")] public float decorationDensity=1;
[Range(0,4),Tooltip("本線から外側へ膨らむ分岐の張り出し（m）です。大きいほど本線から離れます。到達検証が必要なので初期値4mを推奨します。")] public float branchOffset=4;
[Tooltip("高さを等分した5区間の難易度です。上から導入・基本・中難度・高難度・頂上の順です。再生成後に実プレイヤーで到達検証してください。")] public CliffAreaSettings[] areas=new[]{
new CliffAreaSettings{areaName="導入",rise=.72f,platformWidth=2.8f,edgeGap=.50f},
new CliffAreaSettings{areaName="基本アクション",rise=.78f,platformWidth=2.5f,edgeGap=.58f},
new CliffAreaSettings{areaName="中難度",rise=.83f,platformWidth=2.2f,edgeGap=.66f},
new CliffAreaSettings{areaName="高難度",rise=.88f,platformWidth=1.8f,edgeGap=.78f},
new CliffAreaSettings{areaName="頂上",rise=.80f,platformWidth=2.1f,edgeGap=.68f}};
}
}
