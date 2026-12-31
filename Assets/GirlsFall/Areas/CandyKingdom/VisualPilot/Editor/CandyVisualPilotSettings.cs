using UnityEngine;
namespace GirlsFall.CandyAreaGraybox.Editor {
public sealed class CandyVisualPilotSettings:ScriptableObject {
 [Header("ステージ1の外観試作")]
 [Tooltip("スポンジケーキの色です。明るくすると断面が明るくなります。共有元のマテリアルには影響しません。")] public Color sponge=new Color(.87f,.66f,.39f);
 [Tooltip("クリームの色です。純白より少し暖かい色にすると日差しの中でも形が見えやすくなります。")] public Color cream=new Color(1f,.955f,.85f);
 [Tooltip("イチゴクリームと建物の基本色です。ゲーム内の安全・高難度のルート定義は変更しません。")] public Color pink=new Color(.95f,.60f,.72f);
 [Range(.5f,2f),Tooltip("試作シーンの日光の強さです。大きいほど明るくなります。初期値1.15です。元のGrayboxには影響しません。")] public float sunlight=1.15f;
 [Range(.5f,4f),Tooltip("地面の焼き目テクスチャ1枚分の実寸（m）です。大きいほど模様が大きく、小さいほど細かくなります。画像自体は512pxを維持します。")] public float groundPatternMeters=2f;
 [Range(0,1),Tooltip("地上の経路外へ置くスプリンクルの量です。大きいほど増えます。足場上とよじ登りの手元には置きません。")] public float sprinkleDensity=.6f;
 [Tooltip("試作装飾の配置に使用する乱数の種です。同じ数値なら同じ配置になります。攻略ルートには影響しません。")] public int seed=1101;
}
}
