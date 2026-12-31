using System.Collections.Generic;
using OnlyUpPrototype;
using UnityEngine;

namespace GirlsFall.S3Pipes
{
    // カメラとプレイヤーの間に入った柱・アーチだけを、一時的に半透明にする。当たり判定は変えない。
    [DefaultExecutionOrder(110)]
    public sealed class CandyColumnFade : MonoBehaviour
    {
        [Header("対象")]
        [SerializeField, Tooltip("プレイヤーを映すカメラです。このカメラとプレイヤーの間に入った柱を半透明にします。")]
        private ThirdPersonOrbitCamera orbit;
        [SerializeField, Tooltip("見失わないようにするプレイヤーのTransformです。")]
        private Transform player;
        [SerializeField, Tooltip("半透明にする柱・アーチのレイヤーです。カメラのCollision Maskからは、同じレイヤーを外しておきます。")]
        private LayerMask columnLayers;

        [Header("見え方")]
        [SerializeField, Range(0f, 1f), Tooltip("間に入った柱の不透明度です。小さいほど透け、大きいほど柱がはっきり残ります。1で透けません。")]
        private float clearAlpha = .25f;
        [SerializeField, Min(.01f), Tooltip("半透明になる・元に戻るまでの時間（秒）です。大きいほどゆっくり切り替わります。")]
        private float fadeTime = .15f;
        [SerializeField, Min(.05f), Tooltip("柱が間にあるかを調べる線の太さ（半径、m）です。大きいほど、体の端にかかる柱も早めに透けます。")]
        private float checkRadius = .35f;
        [SerializeField, Min(0f), Tooltip("プレイヤーの足元から、調べる線の始点までの高さ（m）です。大きいほど頭寄りを基準にします。")]
        private float playerHeight = 1.2f;

        [Header("材質の対応（組み立て時に自動設定）")]
        [SerializeField, Tooltip("柱に使っている通常の材質です。下の半透明用の材質と同じ順番に並べます。")]
        private Material[] normalMaterials = new Material[0];
        [SerializeField, Tooltip("半透明のあいだ使う材質です。上の通常の材質と同じ順番に並べます。")]
        private Material[] clearMaterials = new Material[0];

        private sealed class Fade { public Renderer r; public Material[] normal; public float alpha = 1f; public bool wanted; }
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly Dictionary<Renderer, Fade> active = new Dictionary<Renderer, Fade>();
        private readonly Dictionary<Transform, Renderer[]> groups = new Dictionary<Transform, Renderer[]>();
        private readonly List<Renderer> finished = new List<Renderer>();
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private MaterialPropertyBlock block;

        public int FadedCount { get { return active.Count; } }
        public bool IsFaded(Renderer r) { return active.ContainsKey(r); }

        private void LateUpdate() { Tick(Time.unscaledDeltaTime); }
        public void Tick(float dt)
        {
            if (!orbit || !player) return;
            foreach (var f in active.Values) f.wanted = false;
            Vector3 from = player.position + Vector3.up * playerHeight, way = orbit.transform.position - from; float length = way.magnitude;
            if (length > .01f)
            {
                var ray = new Ray(from, way / length); int count = Physics.SphereCastNonAlloc(ray, checkRadius, hits, length, columnLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++) Mark(hits[i].collider.transform.parent.parent, ray, length);
            }
            foreach (var f in active.Values)
            {
                f.alpha = Mathf.MoveTowards(f.alpha, f.wanted ? clearAlpha : 1f, (1f - clearAlpha) * dt / fadeTime);
                if (!f.r || (!f.wanted && f.alpha >= 1f)) finished.Add(f.r); else Paint(f);
            }
            foreach (var r in finished) { Restore(active[r]); active.Remove(r); }
            finished.Clear();
        }
        // 同じ柱のうち、視線にかかる部品だけを対象にする。
        private void Mark(Transform group, Ray ray, float length)
        {
            Renderer[] parts; if (!groups.TryGetValue(group, out parts)) groups[group] = parts = group.GetComponentsInChildren<Renderer>();
            foreach (var r in parts)
            {
                var b = r.bounds; b.Expand(checkRadius * 2f); float at; if (!b.IntersectRay(ray, out at) || at > length) continue;
                Fade f; if (!active.TryGetValue(r, out f)) { f = new Fade { r = r, normal = r.sharedMaterials }; active[r] = f; r.sharedMaterials = System.Array.ConvertAll(f.normal, Clear); }
                f.wanted = true;
            }
        }
        private Material Clear(Material m) { int i = System.Array.IndexOf(normalMaterials, m); return i >= 0 && i < clearMaterials.Length && clearMaterials[i] ? clearMaterials[i] : m; }
        private void Paint(Fade f)
        {
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < f.normal.Length; i++) { Color c = f.normal[i].GetColor(BaseColor); c.a = f.alpha; block.Clear(); block.SetColor(BaseColor, c); f.r.SetPropertyBlock(block, i); }
        }
        private static void Restore(Fade f)
        {
            if (!f.r) return; for (int i = 0; i < f.normal.Length; i++) f.r.SetPropertyBlock(null, i); f.r.sharedMaterials = f.normal;
        }
        private void OnDisable() { foreach (var f in active.Values) Restore(f); active.Clear(); }
    }
}
