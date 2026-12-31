using UnityEngine;
using GirlsFall.GummyBounce;

namespace GirlsFall.Cannon
{
    // 交換所で手に入る設置型。値は設置用Prefabで調整する。
    [DisallowMultipleComponent]
    public sealed class PlacedCandyCannon : CandyCannon
    {
        [Header("飛翔性能")]
        [Min(1f), Tooltip("発射角度を最大にしたときに、発射口から上昇する高さ（m）です。大きいほど高く飛びます。交換費用より大きくすると、飛び降りで元が取れてしまうため注意してください。")]
        public float MaxRise = 32f;
        [Min(1f), Tooltip("最も遠くへ飛ぶ角度で、発射口と同じ高さに着くまでの水平距離（m）です。大きいほど遠くへ飛びます。着地点が低いとさらに伸びます。")]
        public float HorizontalDistance = 65f;
        [Range(5f, 85f), Tooltip("発射角度の下限（度）です。小さいほど低く構えられます。")] public float MinPitch = 25f;
        [Range(5f, 85f), Tooltip("発射角度の上限（度）です。大きいほど真上に近く構えられます。")] public float MaxPitch = 75f;
        [Range(5f, 85f), Tooltip("設置を始めたときの発射角度（度）です。")] public float DefaultPitch = 55f;
        [Min(1), Tooltip("1台で発射できる回数です。使い切ると消えます。")] public int UseCount = 1;

        [Header("方向の調整")]
        [Min(1f), Tooltip("Q/Eキー、または乗車中のA/Dキーで向きを変える速さ（度/秒）です。大きいほど素早く回ります。")] public float TurnSpeed = 75f;
        [Min(1f), Tooltip("設置中のホイール1目盛りで変わる発射角度（度）です。大きいほど大きく変わります。")] public float PitchPerNotch = 4f;
        [Min(1f), Tooltip("乗車中のW/Sキーで発射角度を変える速さ（度/秒）です。大きいほど素早く動きます。")] public float PitchSpeed = 35f;
        [Tooltip("有効なら、設置した後も乗っている間に向きと角度を変えられます。無効なら設置時の向きで固定されます。")] public bool AllowAimWhileRiding = true;

        [Header("設置できる条件")]
        [Min(.5f), Tooltip("プレイヤーから設置位置までの距離の上限（m）です。大きいほど遠くへ置けます。")] public float MaxPlacementDistance = 5f;
        [Min(.1f), Tooltip("足場が必要な範囲の半径（m）です。大きいほど広い足場が必要になり、端に置けなくなります。")] public float FootprintRadius = .72f;
        [Range(0f, 30f), Tooltip("設置できる床の傾きの上限（度）です。大きいほど急な坂にも置けます。")] public float MaxSurfaceAngle = 8f;
        [Min(0f), Tooltip("足場の範囲内で許す凹凸（m）です。大きいほどデコボコした床にも置けます。")] public float MaxUnevenness = .16f;
        [Min(.5f), Tooltip("設置位置の上に必要な空間の高さ（m）です。大きいほど低い天井の下に置けなくなります。")] public float RequiredHeadroom = 2.6f;

        [Header("予測線")]
        [Tooltip("飛翔の予測線と着地点の輪に使うマテリアルです。未設定なら予測線を表示しません。")] public Material PreviewMaterial;

        public string InstanceId { get; private set; }
        public float Pitch { get; private set; }
        public bool Spent { get; private set; }
        CandyExchangeController owner; CannonTrajectoryLine line; float fade = -1f; Vector3 fullScale;
        public override bool CanBoard { get { return isActiveAndEnabled && !Spent && owner; } }
        public override string FireHint { get { return AllowAimWhileRiding ? "A・D：向き　W・S：角度" : "1回だけ使えます"; } }
        public override bool CanAim { get { return AllowAimWhileRiding; } }

        public void Setup(CandyExchangeController controller, string id, float pitch) { owner = controller; InstanceId = id; fullScale = transform.localScale; SetPitch(pitch); }
        public void SetPitch(float value) { Pitch = Mathf.Clamp(value, MinPitch, MaxPitch); PointBarrel(Quaternion.AngleAxis(-Pitch, transform.right) * transform.forward); }
        public override void Aim(float yaw, float pitch)
        {
            transform.Rotate(0f, yaw, 0f, Space.World); SetPitch(Pitch + pitch);
            if (owner) owner.RememberCannonAim(InstanceId, transform.rotation, Pitch);
        }
        public override Vector3 LaunchVelocity() { return CannonTrajectory.FromAngle(transform.forward, Pitch, MinPitch, MaxPitch, MaxRise, HorizontalDistance, Flight.Gravity); }
        public override bool ConfirmShot(CannonFlight rider, out string error)
        {
            bool finished;
            if (!owner || !owner.TryUseCannon(InstanceId, UseCount, out finished)) { error = "保存できなかったため、発射を取りやめました。"; return false; }
            Spent = finished; error = null; return true;
        }
        public override void AfterShot() { if (Spent) fade = 0f; }

        public void ShowLine(bool show, Transform rider)
        {
            if (!show) { if (line) line.Hide(); return; }
            if (!PreviewMaterial) return;
            if (!line) line = CannonTrajectoryLine.Create(PreviewMaterial);
            line.Show(Muzzle.position, LaunchVelocity(), Flight.Gravity, transform, rider);
        }
        protected override void OnDisable() { base.OnDisable(); if (line) Destroy(line.gameObject); }
        protected override void Update()
        {
            base.Update();
            if (fade < 0f) return;
            fade += Time.deltaTime; // 使い終わった大砲は、少し残ってからしぼんで消える。
            if (fade > 1.5f) transform.localScale = fullScale * Mathf.Clamp01(1f - (fade - 1.5f) / .5f);
            if (fade > 2f) gameObject.SetActive(false);
        }

        // 設置できるかを調べる。ignorePreviewは仮表示、playerは設置する本人。
        public bool CheckPlacement(Vector3 position, Quaternion rotation, Transform player, Transform ignorePreview, out string reason)
        {
            if (Vector3.Distance(player.position, position) > MaxPlacementDistance) { reason = "プレイヤーから" + MaxPlacementDistance.ToString("F0") + "m以内に設置してください"; return false; }
            for (int i = 0; i <= 8; i++)
            {
                Vector3 at = position + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * FootprintRadius);
                RaycastHit floor; if (!Floor(at, player, ignorePreview, out floor)) { reason = i == 0 ? "足場の上に設置してください" : "足場の端に近すぎます"; return false; }
                if (Vector3.Angle(floor.normal, Vector3.up) > MaxSurfaceAngle) { reason = "床が傾いています"; return false; }
                if (Mathf.Abs(floor.point.y - position.y) > MaxUnevenness) { reason = i == 0 ? "足場の上に設置してください" : "足場の端か、段差があります"; return false; }
                if (floor.collider.GetComponentInParent<GummyBouncePad>() || floor.collider.attachedRigidbody) { reason = "はねる足場や動く足場には設置できません"; return false; }
                if (floor.collider.GetComponentInParent<CandyCannon>()) { reason = "ほかの大砲と重なっています"; return false; }
            }
            const float lift = .2f; float height = RequiredHeadroom - lift;
            var half = new Vector3(FootprintRadius, height * .5f, FootprintRadius * 1.15f);
            foreach (var c in Physics.OverlapBox(position + Vector3.up * (lift + height * .5f), half, rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (ignorePreview && c.transform.IsChildOf(ignorePreview)) continue;
                reason = c.transform.IsChildOf(player) ? "プレイヤーと重なっています" : c.GetComponentInParent<CandyCannon>() ? "ほかの大砲と重なっています" : "壁や天井、ほかの物と重なっています";
                return false;
            }
            reason = ""; return true;
        }
        static bool Floor(Vector3 at, Transform player, Transform preview, out RaycastHit best)
        {
            best = default(RaycastHit); float nearest = float.MaxValue;
            foreach (var h in Physics.RaycastAll(at + Vector3.up * .5f, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance >= nearest || h.collider.transform.IsChildOf(player) || (preview && h.collider.transform.IsChildOf(preview))) continue;
                nearest = h.distance; best = h;
            }
            return nearest < float.MaxValue;
        }
        void OnValidate() { MaxPitch = Mathf.Max(MinPitch, MaxPitch); DefaultPitch = Mathf.Clamp(DefaultPitch, MinPitch, MaxPitch); }
    }
}
