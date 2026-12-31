using System;
using System.Collections.Generic;
using UnityEngine;

namespace GirlsFall.StageWarp.Editor
{
    // ワープ先の一覧。座標はスクリプトではなく、このアセットに保存する。
    [CreateAssetMenu(menuName = "Girls Fall/Stage Warp Data", fileName = "StageWarpData")]
    public sealed class StageWarpData : ScriptableObject
    {
        [Serializable]
        public sealed class Point
        {
            [Tooltip("メニューと結び付ける名前です（START、S1〜S6）。変更するとメニューから移動できなくなります。")]
            public string id;
            [Tooltip("ウィンドウとログに表示する名前です。変更しても移動先には影響しません。")]
            public string label;
            [Tooltip("このステージがシーンにあるかを確かめるための、オブジェクト名の先頭部分です。見つからない場合は移動せずエラーを表示します。空欄なら確認しません。")]
            public string stageObject;
            [Tooltip("座標を登録済みかどうかです。無効のワープ先へは移動しません。「現在位置を登録」を押すと自動で有効になります。")]
            public bool registered;
            [Tooltip("プレイヤーの足元を置くワールド座標（m）です。Yは床の上面の高さです。")]
            public Vector3 footPosition;
            [Tooltip("移動後に向く方向（度）です。0で北（+Z）、90で東（+X）を向き、増やすほど右へ回ります。")]
            public float yaw;
        }

        [Header("ワープ先")]
        [Tooltip("ワープ先の一覧です。並び順はウィンドウの表示順になります。")]
        public List<Point> points = new List<Point>();

        public Point Find(string id) { return points.Find(p => p.id == id); }
    }
}
