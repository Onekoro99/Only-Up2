using UnityEngine;
using GirlsFall.GummyBounce;
namespace GirlsFall.Marshmallow {
// Presentation switch only. All collision, launch, reward and animation logic stays shared.
[DisallowMultipleComponent]
public sealed class MarshmallowEffects:MonoBehaviour {
 [Tooltip("有効ならバウンド時の白い粒子を再生します。無効でもバウンドと効果音は変わりません。")]
 public bool EnableEffects=true;
 [Tooltip("グミと共通で使うバウンド処理です。このマシュマロの高さ・弾力・音量はこの参照先で調整します。")]
 public GummyBouncePad Bounce;
 [Tooltip("ふわっと広がる白・クリーム色の粒子です。非表示中も参照を保持し、再び有効にすると使用します。")]
 public ParticleSystem Effect;
 void OnEnable(){Apply();}
 void OnValidate(){Apply();}
 public void Apply(){if(Bounce)Bounce.PopEffect=EnableEffects?Effect:null;}
}
}
