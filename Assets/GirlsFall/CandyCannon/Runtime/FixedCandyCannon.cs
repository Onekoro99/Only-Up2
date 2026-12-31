using UnityEngine;

namespace GirlsFall.Cannon
{
    // ステージ設置型。無料・無制限で、必ず同じ場所へ飛ぶ。
    [DisallowMultipleComponent]
    public sealed class FixedCandyCannon : CandyCannon
    {
        [Header("固定された着地点")]
        [Tooltip("着地する足元の位置です。このTransformを動かすと、発射筒の向きと飛ぶ速さが自動で合います。途中に建物がないことを確認してください。")]
        public Transform Target;
        [Min(1f), Tooltip("発射口と着地点の高い方から、さらに何m上を最高点にするかです。大きいほど高く長く飛び、小さいほど低い軌道になります。")]
        public float ApexAboveTarget = 30f;
        [Tooltip("操作案内に表示する行き先の名前です。")]
        public string DestinationName = "キャンディ立体迷宮";

        public override bool CanBoard { get { return isActiveAndEnabled && Target && Barrel && Muzzle && Seat; } }
        public override string FireHint { get { return "行き先：" + DestinationName; } }
        protected override void Awake() { base.Awake(); AlignBarrel(); }
        public override Vector3 LaunchVelocity() { float time; return Solve(out time); }
        public Vector3 Solve(out float time)
        {
            return CannonTrajectory.SolveToTarget(Muzzle.position, Target.position, ApexAboveTarget, Flight.Gravity, out time);
        }
        // 発射口は筒の向きで動くため、数回そろえると軌道と向きが一致する。
        public void AlignBarrel()
        {
            if (!Target || !Barrel || !Muzzle) return;
            for (int i = 0; i < 6; i++) PointBarrel(LaunchVelocity());
        }
#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (!Target || !Muzzle) return;
            float time; Vector3 v = Solve(out time), a = Muzzle.position; Gizmos.color = new Color(1f, .2f, .6f);
            for (int i = 1; i <= 60; i++) { Vector3 b = CannonTrajectory.PointAt(Muzzle.position, v, Flight.Gravity, time * i / 60f); Gizmos.DrawLine(a, b); a = b; }
            Gizmos.DrawWireSphere(Target.position, .5f);
        }
#endif
    }
}
