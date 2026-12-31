using System;
using UnityEngine;
namespace GirlsFall {
public enum ExchangeItemKind { [InspectorName("足場")] Platform, [InspectorName("大砲")] Cannon }
[Serializable] public sealed class ExchangeItemDefinition {
 [Tooltip("保存に使用する固定IDです。発売後は変更しないでください。")] public string id="candy_platform";
 [Tooltip("交換所に表示するアイテム名です。")] public string displayName="キャンディ足場";
 [Tooltip("アイテムの種類です。足場は空中に設置でき、大砲は足場の上にだけ設置できます。大砲のPrefabにはPlacedCandyCannonが必要です。")] public ExchangeItemKind kind=ExchangeItemKind.Platform;
 [Min(1),Tooltip("1個と交換するいいね！数です。大きいほど購入に必要な残高が増えます。初期値50です。")] public int price=50;
 [Tooltip("設置するPrefabです。元の見た目と寸法を保持した専用Prefabを指定します。大砲の飛翔性能や設置条件は、このPrefabで調整します。")] public GameObject prefab;
 [Tooltip("交換所の商品画像です。元の足場Prefabを撮影した画像を使用します。")] public Sprite icon;
}
[CreateAssetMenu(menuName="Girls Fall/いいね！交換カタログ")]
public sealed class CandyExchangeCatalog:ScriptableObject {
 [Tooltip("交換可能なアイテム一覧です。追加時は固有ID・価格・Prefabを設定します。今回の使用処理は固定足場の設置です。")] public ExchangeItemDefinition[] items={new ExchangeItemDefinition()};
 public ExchangeItemDefinition Find(string id){if(items!=null)foreach(var x in items)if(x!=null&&x.id==id)return x;return null;}
}
}
