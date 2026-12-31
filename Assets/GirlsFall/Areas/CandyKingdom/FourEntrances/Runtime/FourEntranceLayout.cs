using System;using UnityEngine;
namespace GirlsFall.FourEntrances {
[Serializable] public sealed class EntranceNode {
 [Tooltip("足元の目標位置（ワールド座標・m）です。生成後の検証記録で、直接編集しても地形は変わりません。")] public Vector3 position;
 [Tooltip("この点へ移る際にジャンプを行う検証記録です。ゲーム内の入力を自動化する設定ではありません。")] public bool jump;
 [Tooltip("この段差でよじ登りの完了も確認する検証記録です。")] public bool mantle;
 [Tooltip("着地面の幅（m）です。生成後の検証記録です。")] public float width=3.2f;
}
[Serializable] public sealed class EntranceRoute {
 [Tooltip("登り口の記号です。A〜Dの案内表示に使用します。")] public string letter;
 [Tooltip("登り口の日本語名です。")] public string displayName;
 [Tooltip("地上の入口位置（ワールド座標・m）です。全て地上にあり、高所へのワープ地点ではありません。")] public Vector3 ground;
 [Tooltip("入口の識別色です。案内・地形の装飾に使用します。")] public Color color;
 [Tooltip("入口から低層の合流点までの経路記録です。ゲーム中の自動移動は行いません。")] public EntranceNode[] nodes;
}
public sealed class FourEntranceLayout:ScriptableObject {
 [Tooltip("変更せずに複製した元のSceneのパスです。戻すメニューから開けます。")] public string originalScene;
 [Tooltip("4つの地上の登り口と接続経路の生成記録です。")] public EntranceRoute[] routes;
 [Tooltip("高さ15mの共通広場の位置です。生成記録で、編集だけでは地形は変わりません。")] public Vector3 commonPlaza;
 [Tooltip("既存ステージ1へつながる高さ20mの接続位置です。生成記録です。")] public Vector3 existingJoin;
}

}
