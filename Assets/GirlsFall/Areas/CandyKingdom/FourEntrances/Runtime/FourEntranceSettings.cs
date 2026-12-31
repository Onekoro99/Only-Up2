using UnityEngine;
namespace GirlsFall.FourEntrances {
public sealed class FourEntranceSettings:ScriptableObject {
 [Header("地上の登り口")]
 [Tooltip("B：クッキー採掘場の地上位置（m）です。Xは東西、Yは高さ、Zは南北です。変更後は新マップ生成メニューで反映します。")] public Vector3 cookieEntrance=new Vector3(-350,0,10);
 [Tooltip("C：チョコレート工房の地上位置（m）です。変更後は再生成と到達検証が必要です。")] public Vector3 chocolateEntrance=new Vector3(200,0,-130);
 [Tooltip("D：マカロン庭園の地上位置（m）です。変更後は再生成と到達検証が必要です。")] public Vector3 macaronEntrance=new Vector3(-15,0,230);
 [Header("低層の接続路")]
 [Range(3.2f,5),Tooltip("新しい歩行路の幅（m）です。大きいほど歩きやすくなりますが、既存地形を避けるため迂回が増える場合があります。初期値3.6mです。")] public float roadWidth=3.6f;
 [Range(3,6),Tooltip("高さ15mの接続路を探索する間隔（m）です。小さいほど細かく障害物を避けますが、生成時間が増えます。初期値5mです。")] public float gridSize=5;
 [Tooltip("高さ15mの共通広場の中心（m）です。プレイヤーをワープさせる設定ではありません。")] public Vector3 commonPlaza=new Vector3(-210,15,-310);
 [Range(0,1),Tooltip("各入口の経路外に置くお菓子装飾の量です。大きいほど装飾が増えます。攻略用の足場は減りません。")] public float decorationDensity=.7f;
}

}
