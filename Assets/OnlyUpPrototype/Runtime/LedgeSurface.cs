
using UnityEngine;
namespace OnlyUpPrototype {
public sealed class LedgeSurface:MonoBehaviour {
 [Tooltip("無効にするとこの足場への自動よじ登りを禁止します。通常の衝突やジャンプは変えません。")] public bool allowClimbing=true;
 [Tooltip("有効にすると指定した面からだけよじ登れます。薄い板の裏側や禁止面の誤作動を抑えます。")] public bool oneSided;
 [Tooltip("許可面から外へ向く方向（このオブジェクトのローカル座標）です。初期値は後方です。")] public Vector3 outwardDirection=Vector3.back;
 public bool Allows(Vector3 movement){return allowClimbing&&(!oneSided||Vector3.Dot(movement,-transform.TransformDirection(outwardDirection).normalized)>.7f);}
}
}
