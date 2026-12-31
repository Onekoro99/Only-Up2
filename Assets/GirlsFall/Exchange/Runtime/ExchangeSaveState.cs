using System;
using UnityEngine;
namespace GirlsFall {
[Serializable] public sealed class ExchangeInventoryEntry {
 [Tooltip("交換アイテムの固定IDです。表示名を変えてもIDは維持してください。")] public string itemId;
 [Tooltip("購入済みで未設置の個数です。保存時の記録値です。")] public int count;
}
[Serializable] public sealed class PlacedExchangeItem {
 [Tooltip("重複復元を防ぐ設置物の固有IDです。保存時に自動設定します。")] public string instanceId;
 [Tooltip("設置したアイテムの固定IDです。")] public string itemId;
 [Tooltip("設置先Sceneのパスです。別Sceneの記録も保持します。")] public string scenePath;
 [Tooltip("設置時のステージ番号です。足場上で既存HUDのステージ表示を維持します。")] public int stage=1;
 [Tooltip("設置時のワールド座標（m）です。")] public Vector3 position;
 [Tooltip("設置時のワールド回転です。")] public Quaternion rotation=Quaternion.identity;
 [Tooltip("大砲の発射角度（度）の記録です。足場では使いません。")] public float launchPitch;
 [Tooltip("大砲を発射した回数の記録です。足場では0のままです。")] public int usedCount;
 [Tooltip("使い切った大砲かの記録です。有効な記録はロードしても復元しません。")] public bool spent;
}
[Serializable] public sealed class ExchangeSaveState {
 [Tooltip("未使用アイテムの保存記録です。旧セーブでは空として扱います。")] public ExchangeInventoryEntry[] inventory=Array.Empty<ExchangeInventoryEntry>();
 [Tooltip("設置済み足場の保存記録です。プレビューは登録しません。")] public PlacedExchangeItem[] placed=Array.Empty<PlacedExchangeItem>();
 public bool Valid(){
  if(inventory!=null)foreach(var x in inventory)if(x==null||string.IsNullOrEmpty(x.itemId)||x.count<0)return false;
  if(placed!=null)foreach(var x in placed){if(x==null||string.IsNullOrEmpty(x.instanceId)||string.IsNullOrEmpty(x.itemId)||string.IsNullOrEmpty(x.scenePath))return false;
   var p=x.position;var q=x.rotation;if(!Finite(p.x)||!Finite(p.y)||!Finite(p.z)||!Finite(q.x)||!Finite(q.y)||!Finite(q.z)||!Finite(q.w)||q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w<.5f||!Finite(x.launchPitch)||x.usedCount<0)return false;}
  return true;
 }
 static bool Finite(float f){return !float.IsNaN(f)&&!float.IsInfinity(f);}
}
}
