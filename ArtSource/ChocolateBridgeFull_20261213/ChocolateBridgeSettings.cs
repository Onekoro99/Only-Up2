using UnityEngine;
namespace GirlsFall.ChocolateBridge {
public sealed class ChocolateBridgeSettings:MonoBehaviour {
 [Header("橋の生成範囲と既存ルート")]
 [Tooltip("承認済みのS2_Fork2_SAFE全区間を生成します。無効なら元の代表区間を使用します。他の同名の橋へは展開しません。")]public bool FullBridge;
 [Tooltip("元の橋です。このオブジェクトのMesh Colliderは変更しません。表示モデルだけを生成し、元の攻略用当たり判定を維持します。")]public Transform OriginalBridge;
 [Tooltip("既存ルート中心線のワールド座標です。生成記録から設定します。プレイヤー性能は変えません。")]public Vector3[] Path;
 [Tooltip("生成範囲の開始インデックスです。全橋モードは0、代表区間は37を使用します。")]public int StartIndex=37;
 [Tooltip("生成範囲の終了インデックスです。全橋モードは86、代表区間は49を使用します。")]public int EndIndex=49;
 [Header("床と支柱")]
 [Min(1),Tooltip("床の表示幅（m）です。元Colliderの幅3.6mは維持します。幅を変更した場合の衝突判定は別途確認してください。")]public float BridgeWidth=3.6f;
 [Min(.3f),Tooltip("板チョコ1枚の前後長の目安（m）です。区間端へ正確につなぐため、配置時に少し均等調整します。")]public float ChocolateLength=1.2f;
 [Range(.9f,1),Tooltip("板チョコの前後方向の充填率です。1で境界が接し、小さくすると見える継ぎ目が広がります。Colliderには隙間を開けません。")]public float FloorFill=.99f;
 [Min(2),Tooltip("大きな支柱のチェリー先端までの高さ（m）です。上側ロープの接続高も連動します。")]public float PostHeight=4.7f;
 [Min(5),Tooltip("大きな支柱の間隔の目安（m）です。生成範囲の両端と約12m間隔に配置します。")]public float PostSpacing=12;
 [Min(2),Tooltip("小型支柱の間隔の目安（m）です。大支柱間へ均等に割り付けます。")]public float MinorPostSpacing=3;
 [Header("ロープと装飾")]
 [Min(.025f),Tooltip("上側の編みチョコロープ全体の半径（m）です。景観用でColliderは持ちません。")]public float RopeRadius=.10f;
 [Range(.1f,2),Tooltip("支柱間の上側ロープが中央で下がる量（m）です。値を大きくすると深くたるみます。")]public float RopeSag=1.15f;
 [Range(0,1),Tooltip("ハートやクリーム装飾の密度です。0で追加装飾を省略し、1で承認済みの代表区間の配置密度にします。")]public float DecorationDensity=1;
 [Min(3),Tooltip("ランタンを置く間隔の目安（m）です。主支柱と中央付近へ配分し、リアルタイムLightは増やしません。")]public float LanternSpacing=6;
 [Tooltip("Blender制作モデルの共有マテリアルです。新規専用マテリアルを使用し、既存の素材は上書きしません。")]public Material[] Materials;
 [HideInInspector,Tooltip("マテリアル配列とモデル内部の素材名の対応を保存する生成記録です。")]public string[] MaterialKeys;
}
}
