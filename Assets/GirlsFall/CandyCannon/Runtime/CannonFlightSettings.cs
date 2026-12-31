using System;
using UnityEngine;

namespace GirlsFall.Cannon
{
    // 大砲1種類ぶんの飛び方。固定式と交換所用は、それぞれ自分の値を持つ。
    [Serializable]
    public sealed class CannonFlightSettings
    {
        [Min(1f), Tooltip("飛翔中だけに使う下向きの加速度（m/秒²）です。大きいほど速く飛んで短時間で着地し、小さいほどふわっと長く飛びます。通常のジャンプや落下の重力は変わりません。")]
        public float Gravity = 14f;
        [Min(0f), Tooltip("飛翔中に移動キーで軌道をずらす加速度（m/秒²）です。大きいほど素早く曲がり、0なら操作できません。")]
        public float SteerAcceleration;
        [Min(0f), Tooltip("移動キーで追加できる横速度の上限（m/秒）です。大きいほど着地点を大きくずらせます。0なら操作できません。")]
        public float MaxSteerSpeed;
        [Range(0f, 3f), Tooltip("発射を押してから飛び出すまでの溜め時間（秒）です。大きいほど長く溜めます。")]
        public float ChargeTime = .8f;
    }

    // 飛翔の途中で終了したときの記録。続きの軌道から再開し、撃ち直しはできない。
    [Serializable]
    public sealed class CannonFlightSnapshot
    {
        [Tooltip("保存時に大砲で飛翔中だったかの記録です。古いセーブでは無効として扱います。")] public bool active;
        [Tooltip("保存時の弾道速度（m/秒）の記録です。操作でずらした速度は含みません。")] public Vector3 velocity;
        [Tooltip("保存時に操作で追加していた横速度（m/秒）の記録です。")] public Vector3 steer;
        [Tooltip("その飛翔に使っていた重力（m/秒²）の記録です。")] public float gravity;
        [Tooltip("その飛翔の操作加速度（m/秒²）の記録です。")] public float steerAcceleration;
        [Tooltip("その飛翔の操作速度の上限（m/秒）の記録です。")] public float maxSteerSpeed;
        [Tooltip("発射からの経過時間（秒）の記録です。")] public float elapsed;

        public bool Valid()
        {
            return !active || (Finite(velocity.sqrMagnitude) && velocity.magnitude < 500f && Finite(steer.sqrMagnitude) && steer.magnitude < 500f &&
                Finite(gravity) && gravity > 0f && Finite(steerAcceleration) && steerAcceleration >= 0f &&
                Finite(maxSteerSpeed) && maxSteerSpeed >= 0f && Finite(elapsed) && elapsed >= 0f);
        }
        static bool Finite(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }
    }
}
