using UnityEngine;
namespace GirlsFall.ParallelCourses {
public sealed class ParallelCourseSettings:ScriptableObject {
 [Header("地上の入口")]
 [Tooltip("Bの開始位置（ワールド座標・m）です。位置を変えた後は再生成と全経路の検証が必要です。")] public Vector3 startB=new Vector3(-350,0,10);
 [Tooltip("Cの開始位置（m）です。地上から専用ステージを攻略してステージ5へ合流します。")] public Vector3 startC=new Vector3(200,0,-130);
 [Tooltip("Dの開始位置（m）です。地上から専用ステージを攻略してステージ3へ合流します。")] public Vector3 startD=new Vector3(-15,0,230);
 [Header("足場と攻略時間の調整")]
 [Range(2.6f,3.2f),Tooltip("通常の専用足場の幅（m）です。大きいほど着地しやすくなります。初期値2.8mです。")] public float platformWidth=2.8f;
 [Range(.65f,1),Tooltip("通常足場同士の空隙の目安（m）です。大きいほど遠くへ跳ぶ必要があります。初期値0.8mです。")] public float platformGap=.8f;
 [Range(.65f,1.4f),Tooltip("B専用区間の長さ倍率です。大きいほど足場数と攻略時間が増えます。実測したAとの比較で調整します。")] public float lengthB=1;
 [Range(.65f,1.4f),Tooltip("C専用区間の長さ倍率です。大きいほど足場数と攻略時間が増えます。")] public float lengthC=1;
 [Range(.65f,1.4f),Tooltip("D専用区間の長さ倍率です。大きいほど足場数と攻略時間が増えます。")] public float lengthD=1;
 [Range(.05f,.25f),Tooltip("Aに対して許容する自動走行時間の差です。0.15は±15％です。人のプレイ時間を保証する値ではありません。")] public float timingTolerance=.15f;
 [Tooltip("Aのステージ別の自動検証時間（秒）です。測定メニューで更新する生成記録です。")] public float[] baselineStageSeconds;
}
}
