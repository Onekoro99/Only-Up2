using System;using UnityEngine;
namespace GirlsFall.DreamWorld {
public enum BlockoutTerrainKind { StartPlateau,CookieCliff,TwinCakeMountain,CreamRidge,FloatingIsland,CastleIsland }
[Serializable] public sealed class WorldAreaLayout {
[Tooltip("地形を識別するIDです。ガイドと階層名に使います。")]public string id;
[Tooltip("この地形の役割を示す名称です。配置の確認に使います。")]public string displayName;
[Tooltip("使用する仮モデルです。台地・崖・複峰の山・岩山・浮遊島・城の島を切り替えます。")]public BlockoutTerrainKind kind;
[Tooltip("地形中心の水平座標（m）です。X欄はワールドX、Y欄はワールドZです。大きいほど各軸の正方向へ移動します。")]public Vector2 centerXZ;
[Tooltip("地形の横幅と奥行き（m）です。Xを大きくすると横へ、Yを大きくすると奥行き方向へ広がります。プレイヤー性能は変わりません。")]public Vector2 footprint;
[Tooltip("山体・島の底面の高さ（m）です。小さくすると下へ伸びます。攻略開始高度とは別です。")]public float baseHeight;
[Tooltip("地形上面・山頂の高さ（m）です。大きくすると山体が高くなります。城では城を載せる台地の高さです。")]public float topHeight;
[Tooltip("この地形を攻略する高度の下限・上限（m）です。現段階では設計情報で、自動的に足場は生成しません。")]public Vector2 playableHeightBand;
[Tooltip("地形を上から見た回転角（度）です。大きくするとY軸を中心に右回りに回転します。")]public float yaw;
}
[CreateAssetMenu(menuName="Girls Fall/Dream World/Blockout Layout")]
public sealed class DreamWorldLayoutDefinition:ScriptableObject {
[Header("設計範囲")]
[Tooltip("配置に使用する横幅・奥行き（m）です。X欄が横幅、Y欄が奥行きです。設計枠の表示用で、地形やジャンプ間隔を一律拡大しません。")]public Vector2 worldSize=new Vector2(600,600);
[Tooltip("予定する攻略高度の上限（m）です。設計枠とゴール案の確認に使います。地形の高さは下の各エリアで編集します。")]public float worldHeight=300;
[Tooltip("プレイヤーの開始位置案（m）です。フェーズ2では静止したモデルを置く基準で、ゲームのスポーン設定は変更しません。")]public Vector3 startPosition=new Vector3(-240,20.1f,-240);
[Tooltip("ゴール位置案（m）です。フェーズ2ではガイド表示のみで、既存ゴール処理はまだ接続しません。")]public Vector3 goalPosition=new Vector3(-70,300,240);
[Header("大地形の配置")]
[Tooltip("9つの主要地形の位置・寸法・高さ・種類です。変更後はEditorの再生成メニューを押して反映します。編集だけでは再生成しません。")]public WorldAreaLayout[] areas=new[]{
new WorldAreaLayout{id="1",displayName="スタート台地",kind=BlockoutTerrainKind.StartPlateau,centerXZ=new Vector2(-230,-230),footprint=new Vector2(100,100),baseHeight=0,topHeight=20,playableHeightBand=new Vector2(0,20)},
new WorldAreaLayout{id="2",displayName="クッキーの崖",kind=BlockoutTerrainKind.CookieCliff,centerXZ=new Vector2(-185,-50),footprint=new Vector2(120,160),baseHeight=0,topHeight=80,playableHeightBand=new Vector2(20,80)},
new WorldAreaLayout{id="3A",displayName="ケーキ山A",kind=BlockoutTerrainKind.TwinCakeMountain,centerXZ=new Vector2(-80,135),footprint=new Vector2(130,130),baseHeight=10,topHeight=115,playableHeightBand=new Vector2(80,115),yaw=8},
new WorldAreaLayout{id="3B",displayName="ケーキ山B",kind=BlockoutTerrainKind.TwinCakeMountain,centerXZ=new Vector2(95,95),footprint=new Vector2(130,130),baseHeight=20,topHeight=140,playableHeightBand=new Vector2(105,140),yaw=-14},
new WorldAreaLayout{id="3C",displayName="クリーム岩山",kind=BlockoutTerrainKind.CreamRidge,centerXZ=new Vector2(155,-75),footprint=new Vector2(110,130),baseHeight=30,topHeight=160,playableHeightBand=new Vector2(130,160),yaw=12},
new WorldAreaLayout{id="4A",displayName="浮遊島A",kind=BlockoutTerrainKind.FloatingIsland,centerXZ=new Vector2(255,-15),footprint=new Vector2(60,60),baseHeight=130,topHeight=185,playableHeightBand=new Vector2(160,185)},
new WorldAreaLayout{id="4B",displayName="浮遊島B",kind=BlockoutTerrainKind.FloatingIsland,centerXZ=new Vector2(240,125),footprint=new Vector2(80,80),baseHeight=155,topHeight=215,playableHeightBand=new Vector2(185,215),yaw=15},
new WorldAreaLayout{id="4C",displayName="浮遊島C",kind=BlockoutTerrainKind.FloatingIsland,centerXZ=new Vector2(100,235),footprint=new Vector2(90,70),baseHeight=180,topHeight=240,playableHeightBand=new Vector2(215,240),yaw=-8},
new WorldAreaLayout{id="5",displayName="お菓子の城",kind=BlockoutTerrainKind.CastleIsland,centerXZ=new Vector2(-70,240),footprint=new Vector2(110,100),baseHeight=175,topHeight=240,playableHeightBand=new Vector2(240,300)}};
[Header("接続案と表示")]
[Tooltip("仮の橋の幅（m）です。大きくすると橋が横に広がります。詳細なジャンプ足場のサイズではありません。")]public float bridgeWidth=5;
[Tooltip("主ルートの概略ガイドを表示します。有効でもジャンプ足場は自動生成しません。")]public bool showRouteGuides=true;
[Tooltip("主ルート・分岐ガイドの太さ（m）です。大きいほど全景で見つけやすくなります。")]public float routeGuideWidth=1.3f;
[Tooltip("新規シーンのカメラ描画距離（m）です。大きくすると遠くまで描画しますが、負荷が増える場合があります。既存カメラには反映しません。")]public float farClipDistance=1500;
[Tooltip("新規シーンだけに使う遠景の霞の濃さです。大きいほど遠くが霞み、小さいほど城や山が見えやすくなります。")]public float fogDensity=.0008f;
}
}
