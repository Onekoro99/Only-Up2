using System;
using UnityEngine;

namespace GirlsFall.MapLayout
{
    // 配置変更前に保存された座標を、同じ足場の新しい位置へ読み替える。このコンポーネントが無いシーンでは何もしない。
    [DisallowMultipleComponent]
    public sealed class MapLayoutMigration : MonoBehaviour
    {
        public const int Current = 1;

        [Serializable]
        public struct Anchor
        {
            [Tooltip("配置変更前の足場の位置（m）です。生成時の記録値なので手で変えないでください。")] public Vector3 before;
            [Tooltip("配置変更後の同じ足場の位置（m）です。生成時の記録値なので手で変えないでください。")] public Vector3 after;
            [Tooltip("配置変更で足場が水平に回った角度（度）です。生成時の記録値なので手で変えないでください。")] public float yaw;
        }

        [Header("旧配置のセーブの読み替え")]
        [SerializeField, Min(0f), Tooltip("保存座標から、この水平距離（m）以内に旧配置の足場があれば読み替えます。大きいほど足場から離れた空中のセーブも対象になります。")]
        private float horizontalRange = 20f;
        [SerializeField, Min(0f), Tooltip("保存座標から、この高さの差（m）以内にある旧配置の足場だけを対象にします。大きいほど落下途中のセーブも対象になります。")]
        private float verticalRange = 12f;
        [SerializeField, Tooltip("旧配置と新配置の足場の対応表です。生成ツールが書き込む記録値です。")]
        private Anchor[] anchors = new Anchor[0];

        public Anchor[] Anchors { get { return anchors; } set { anchors = value; } }

        public static int VersionFor(GameObject player) { return Find(player) ? Current : 0; }

        // 旧配置のセーブだけを新しい座標へ直す。S1〜S4など対象外の場所の座標は変えない。
        public static void Upgrade(PlayerSaveState state, GameObject player)
        {
            var map = Find(player); if (!map || state == null || state.mapLayout >= Current) return;
            Anchor a;
            if (map.Nearest(state.position, out a))
            {
                Quaternion turn = Quaternion.Euler(0, a.yaw, 0);
                state.position = Move(a, state.position); state.rotation = turn * state.rotation; state.horizontalVelocity = turn * state.horizontalVelocity;
                var l = state.ledgeTraversal;
                if (l != null && l.active) { l.entry = Move(a, l.entry); l.hang = Move(a, l.hang); l.raised = Move(a, l.raised); l.stand = Move(a, l.stand); l.edge = Move(a, l.edge); l.normal = turn * l.normal; }
            }
            if (state.exchangeItems != null && state.exchangeItems.placed != null)
                foreach (var item in state.exchangeItems.placed) if (item != null && item.scenePath == player.scene.path) map.TryMove(ref item.position, ref item.rotation);
            state.mapLayout = Current;
        }

        public bool TryMove(ref Vector3 position, ref Quaternion rotation)
        {
            Anchor a; if (!Nearest(position, out a)) return false;
            position = Move(a, position); rotation = Quaternion.Euler(0, a.yaw, 0) * rotation; return true;
        }

        private static MapLayoutMigration Find(GameObject player)
        {
            foreach (var m in FindObjectsByType<MapLayoutMigration>(FindObjectsSortMode.None)) if (m.gameObject.scene == player.scene) return m;
            return null;
        }

        private static Vector3 Move(Anchor a, Vector3 p) { return a.after + Quaternion.Euler(0, a.yaw, 0) * (p - a.before); }

        private bool Nearest(Vector3 p, out Anchor best)
        {
            best = default(Anchor); float nearest = float.MaxValue;
            foreach (var a in anchors)
            {
                Vector3 d = p - a.before; float flat = d.x * d.x + d.z * d.z;
                if (flat > horizontalRange * horizontalRange || Mathf.Abs(d.y) > verticalRange) continue;
                float score = flat + d.y * d.y; if (score < nearest) { nearest = score; best = a; }
            }
            return nearest < float.MaxValue;
        }
    }
}
