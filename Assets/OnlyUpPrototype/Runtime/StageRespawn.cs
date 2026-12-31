using System;
using UnityEngine;

namespace OnlyUpPrototype
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(PrototypePlayerMotor), typeof(FallTracker))]
    public sealed class StageRespawn : MonoBehaviour
    {
        [SerializeField]
        [Header("マップ外からの復帰")]
        [Tooltip("マップ外まで落ちた場合などに戻る地点のTransformです。位置と向きを復元します。未設定なら復帰処理は行いません。")]
        private Transform startPoint;
        [SerializeField]
        [Tooltip("プレイヤーのY座標がこの値より低くなると復帰する境界（m）です。大きいほど浅い落下で復帰し、小さいほど深く落ちるまで待ちます。地面より低く設定してください。")]
        private float killHeight = -5f;
        [SerializeField]
        [Tooltip("復帰後にプレイヤー位置へすぐ合わせる三人称カメラです。未設定の場合は復帰直後のカメラ補正だけ行いません。")]
        private ThirdPersonOrbitCamera orbitCamera;
        private PrototypePlayerMotor motor;
        private FallTracker falls;
        public Transform StartPoint => startPoint;
        public int RespawnCount { get; private set; }
        public event Action Respawned;
        private void Awake() { motor = GetComponent<PrototypePlayerMotor>(); falls = GetComponent<FallTracker>(); }
        private void Update() { if (transform.position.y < killHeight) Respawn(); }
        // Deliberately does not raise Respawned: manual return adds no new autosave trigger.
        public bool TryManualReturn(out string error)
        {
            error = null;
            if (!startPoint) { error = "既存のスタート地点が設定されていません。"; return false; }
            var body = motor.Controller;
            float sy = Mathf.Abs(transform.lossyScale.y);
            Vector3 offset = startPoint.rotation * Vector3.Scale(body.center, transform.lossyScale);
            float footOffset = offset.y - body.height * sy * .5f;
            var foot = startPoint.position + Vector3.up * footOffset;
            RaycastHit? support = null;
            foreach (var hit in Physics.RaycastAll(foot + Vector3.up, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform) && Vector3.Angle(hit.normal, Vector3.up) <= body.slopeLimit && (!support.HasValue || hit.distance < support.Value.distance)) support = hit;
            if (!support.HasValue) { error = "スタート地点の安全な床を確認できません。"; return false; }
            Vector3 position = startPoint.position;
            position.y = support.Value.point.y - footOffset + body.skinWidth;
            float radius = body.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
            float half = Mathf.Max(0, body.height * sy * .5f - radius);
            Vector3 center = position + offset;
            foreach (var collider in Physics.OverlapCapsule(center + Vector3.up * half, center - Vector3.up * half, radius * .95f, ~0, QueryTriggerInteraction.Ignore))
                if (!collider.transform.IsChildOf(transform) && collider != support.Value.collider) { error = "スタート地点が障害物で塞がれています。"; return false; }
            var likes = GetComponent<GirlsFall.LikesSystem>();
            if (likes) likes.CancelUnconfirmedFallForManualReturn();
            motor.RestoreRuntimeState(position, startPoint.rotation, Vector3.zero, -2f, true);
            body.Move(Vector3.down * .03f);
            falls.ResetTracking();
            var motion = GetComponent<CandyKingdom.Motion.CandyMotionDriver>();
            if (motion) motion.ResetTracking();
            if (orbitCamera) orbitCamera.SnapToTarget();
            return true;
        }
        public void Respawn()
        {
            if (!startPoint) return;
            falls.FinishForRespawn();
            motor.Teleport(startPoint.position, startPoint.rotation);
            falls.ResetTracking();
            if (orbitCamera) orbitCamera.SnapToTarget();
            RespawnCount++;
            Respawned?.Invoke();
        }
    }
}
