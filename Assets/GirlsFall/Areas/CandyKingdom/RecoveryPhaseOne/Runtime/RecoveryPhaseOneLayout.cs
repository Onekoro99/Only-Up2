using System;using UnityEngine;
namespace GirlsFall.RecoveryPhaseOne {
[Serializable] public sealed class EntranceCourse {
 [Tooltip("入口の識別名です。Bは裏庭、Cは工房の接続です。")] public string letter;
 [Tooltip("地上入口の上面の座標（m）です。実装結果の記録です。")] public Vector3 start;
 [Tooltip("足場上面の中心座標（m）の順番です。生成結果の記録で、変更だけではシーンを更新しません。")] public Vector3[] points;
 [Tooltip("各足場の着地面の幅（m）です。生成結果の記録です。")] public float[] widths;
 [Tooltip("よじ登りを必要とする到着足場の番号です。生成結果の記録です。")] public int[] mantleIndices;
}
public sealed class RecoveryPhaseOneLayout:ScriptableObject {
 [Tooltip("追加入口B/Cの座標・幅・よじ登り区間の記録です。Inspectorから読めますが、手動編集だけでは形状を変更しません。")] public EntranceCourse[] courses;
 [Tooltip("作業前にシーンと生成コードを保存したプロジェクト内フォルダです。")] public string backup;
}
}
