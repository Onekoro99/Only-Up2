
using System;using UnityEngine;
namespace GirlsFall.CandyAreaGraybox {
[Serializable] public sealed class CandyStageSettings {
 [Tooltip("ステージの表示名です。制作ラベルと検証HUDに使います。")] public string stageName;
 [Tooltip("ステージ中心の基準座標（m）です。X欄がワールドX、Y欄がワールドZです。大きいほど各軸の正方向へ移動します。")] public Vector2 center;
 [Tooltip("ステージの横幅・奥行きの基準寸法（m）です。大きくするとこのステージの地形配置が広がります。足場自体のサイズ・空隙は別の設定を使います。")] public Vector2 size;
 [Tooltip("ステージ内の接続点の中心からの位置（m）です。入口、分岐合流1、分岐合流2、出口の4点です。入口は直前のステージの出口を優先して接続します。変更後は明示的に再生成してください。")] public Vector2[] nodes;
 [Tooltip("この区間へ割り当てる高度差の基準（m）です。6区間の合計と全体の高さが異なる場合は、その割合で配分します。1回のジャンプ高は一律に拡大しません。")] public float heightGain;
 [Tooltip("安全寄りの標準ルートで使うジャンプ回数です。3分岐へ分けて配置します。増やすとアクション数と必要な足場が増えます。")] public int safeJumps;
 [Tooltip("標準ルートの地上移動距離の目安（m）です。大きいほど回り道が広がります。地形間の距離や勾配から必要な場合は、この値より長く生成します。")] public float groundDistance;
 [Tooltip("落下なし・初見の攻略時間の設計目標（分）です。表示・比較用で、待ち時間や入力制限は追加しません。実測値ではありません。")] public float targetMinutes;
 [Tooltip("仮形状の識別色です。本制作のマテリアルではなく、6ステージの位置を見分けるための色です。")] public Color color;
}
[CreateAssetMenu(menuName="Girls Fall/Candy Kingdom/Area Graybox Definition")]
public sealed class CandyAreaDefinition:ScriptableObject {
 [Header("エリア全体")]
 [Min(500),Tooltip("最下層の地面の横幅（m）です。大きくすると着地可能な地面と外周が左右に広がります。")] public float groundWidth=1000;
 [Min(500),Tooltip("最下層の地面の奥行き（m）です。大きくすると着地可能な地面と外周が前後に広がります。")] public float groundDepth=1000;
 [Min(300),Tooltip("攻略地形の横方向の配置範囲（m）です。大きくすると接続点の配置が左右に広がります。ジャンプの空隙や足場サイズは変えません。")] public float playableWidth=900;
 [Min(300),Tooltip("攻略地形の奥行きの配置範囲（m）です。大きくすると接続点の配置が前後に広がります。ジャンプの空隙や足場サイズは変えません。")] public float playableDepth=900;
 [Min(100),Tooltip("開始地点からゴールまでの攻略高度（m）です。6ステージの高度差の割合で配分し、残りの登りを道で接続します。")] public float mapHeight=480;
 [Header("ジャンプと着地面")]
 [Range(2.2f,4),Tooltip("安全ルートの足場幅（m）です。大きいほど着地の余裕が増え、中心間隔も広くして下の空隙は維持します。")] public float safeWidth=2.6f;
 [Range(.6f,1.1f),Tooltip("安全ルートの足場端と次の端の空隙（m）です。大きいほど遠くへ跳ぶ必要があります。中心間隔ではありません。")] public float safeGap=.8f;
 [Range(1.2f,2.2f),Tooltip("高難度ルートの足場幅（m）です。小さいほど着地点が狭くなります。プレイヤーのColliderは変更しません。")] public float hardWidth=1.7f;
 [Range(.8f,1.4f),Tooltip("高難度ルートの足場の端同士の空隙（m）です。大きいほど遠いジャンプが必要になります。高低差との組み合わせを再検証してください。")] public float hardGap=1.1f;
 [Range(.2f,.6f),Tooltip("安全ルート1回分の上昇量の基準（m）です。大きいほど高低差が増えます。実際は区間の高度差に合わせて上限を抑えます。")] public float jumpRise=.5f;
 [Range(.6f,.85f),Tooltip("高難度ルートのジャンプ回数を安全ルートの何倍にするかです。小さいほど手数を短縮し、同じ高度差を少ないジャンプで登ります。")] public float hardJumpRatio=.72f;
 [Min(2.8f),Tooltip("安全側の屋根・岩棚・橋として使う歩行部の幅（m）です。大きいほど余裕が増えます。ジャンプ区間の幅は別設定です。")] public float safeWalkWidth=3.6f;

 [Header("よじ登り段差")]
 [Tooltip("一部のジャンプ足場だけを高くし、ジャンプ後につかんで登る段差を設けます。横位置・足場数・分岐・合流高度は維持します。変更後は高さ適用メニューまたは再生成を実行してください。")] public bool enableMantleSteps=true;
 [Range(1.4f,1.8f),Tooltip("安全側で選ばれた段差の直前の足場からの高低差（m）です。大きいほど高い縁をつかみます。通常ジャンプの性能は変更しません。初期値1.55mです。")] public float safeMantleRise=1.55f;
 [Range(1.4f,1.9f),Tooltip("高難度側で選ばれた段差の直前の足場からの高低差（m）です。大きいほど高い縁をつかむ必要があります。初期値1.70mです。変更後は走破を再検証してください。")] public float riskMantleRise=1.7f;
 [Header("表示と装飾")]
 [Range(0,1),Tooltip("仮建築の壁面・層の識別部材を置く密度です。0は追加部材なし、1は多めです。必須ルートの足場数は変えません。")] public float decorationDensity=.35f;
 [Tooltip("仮形状の模様と部材種類を決める種です。同じ値なら同じ仮形状を作ります。プレイヤーの性能は変更しません。")] public int seed=3010;
 [Min(1200),Tooltip("新しい検証シーンのカメラ描画距離（m）です。大きいほど遠いステージまで見えますが描画負荷が増える場合があります。")] public float farClip=2200;
 [Tooltip("Sceneビューでステージ名と分岐名を表示します。Play中は制作ラベルを自動的に非表示にします。")] public bool showLabels=true;
 [Header("6ステージ")]
 [Tooltip("6ステージの配置・高度差・アクション数の設定です。値の編集だけではSceneを更新しません。生成メニューを押して反映してください。")] public CandyStageSettings[] stages=Defaults();
 public static Vector2[] ReferenceSizes={new Vector2(300,280),new Vector2(300,300),new Vector2(420,320),new Vector2(360,320),new Vector2(440,340),new Vector2(300,260)};
 static CandyStageSettings S(string name,Vector2 c,Vector2 size,float h,int jumps,float distance,float minutes,Color color,params Vector2[] points){for(int i=0;i<points.Length;i++)points[i]-=c;return new CandyStageSettings{stageName=name,center=c,size=size,heightGain=h,safeJumps=jumps,groundDistance=distance,targetMinutes=minutes,color=color,nodes=points};}
 public static CandyStageSettings[] Defaults(){return new[]{
 S("お菓子の街",new Vector2(-200,-240),ReferenceSizes[0],60,30,420,7,new Color(.96f,.72f,.79f),new Vector2(-320,-300),new Vector2(-230,-330),new Vector2(-140,-250),new Vector2(-270,-110)),
 S("クッキーの大渓谷",new Vector2(-230,20),ReferenceSizes[1],75,42,500,9,new Color(.91f,.75f,.6f),new Vector2(-270,-110),new Vector2(-345,-15),new Vector2(-150,100),new Vector2(-80,-30)),
 S("チョコレート山脈",new Vector2(140,-40),ReferenceSizes[2],90,50,610,10,new Color(.53f,.34f,.26f),new Vector2(-80,-30),new Vector2(220,-145),new Vector2(280,75),new Vector2(80,-160)),
 S("マカロン浮遊群島",new Vector2(-70,-180),ReferenceSizes[3],80,58,580,11,new Color(.72f,.66f,.9f),new Vector2(80,-160),new Vector2(-180,-230),new Vector2(-180,-45),new Vector2(90,-15)),
 S("天空のケーキ山脈",new Vector2(160,150),ReferenceSizes[4],95,68,710,13,new Color(.61f,.82f,.83f),new Vector2(90,-15),new Vector2(80,60),new Vector2(320,240),new Vector2(-20,230)),
 S("天空のお菓子城",new Vector2(-120,300),ReferenceSizes[5],80,52,680,10,new Color(.94f,.77f,.86f),new Vector2(-20,230),new Vector2(-225,190),new Vector2(-200,365),new Vector2(-120,330))};}
}
[Serializable] public sealed class GrayboxPath {
 [Tooltip("生成後の経路識別名です。テストログとHierarchyを対応させます。")] public string id;
 [Tooltip("この経路が属するステージ番号（1〜6）の生成記録です。")] public int stage;
 [Tooltip("ステージ内の分岐番号の生成記録です。1〜3が通常の分岐で、0は落下先からの接続です。")] public int fork;
 [Tooltip("高難度ルートなら有効です。生成後の記録で、変更だけでは形状は変わりません。")] public bool hard;
 [Tooltip("下層の着地先から戻る接続なら有効です。通常の本線の連続検証からは分けます。")] public bool recovery;
 [Tooltip("歩行部の中心線座標（m）です。生成結果の記録で、編集だけではモデルを更新しません。")] public Vector3[] walk;
 [Tooltip("歩行部の途中でジャンプが必要な区切りの開始インデックスです。浮遊群島の短い屋根間ジャンプを検証するための生成記録です。")] public int[] walkJumpStarts;
 [Tooltip("ジャンプする足場の上面中心（m）です。生成結果の記録です。")] public Vector3[] jumps;
 [Tooltip("よじ登り用に高さを調整した足場のインデックスです。生成結果の記録で、直接編集しても形状は変わりません。")] public int[] mantleIndices;
 [Tooltip("高さ調整前のジャンプ足場の高度（m）です。再適用時の累積上昇を防ぐための元の生成記録です。直接編集しないでください。")] public float[] originalJumpHeights;
 [Tooltip("ジャンプ先ごとの着地面の幅（m）です。最終合流地点は広い丸い床になります。")] public float[] widths;
}
}
