using System.Collections.Generic;
using UnityEngine;

namespace GirlsFall.Cannon
{
    // 固定式と設置式に共通する大砲本体。見た目・乗る位置・演出を受け持ち、飛翔はCannonFlightが行う。
    public abstract class CandyCannon : MonoBehaviour
    {
        static readonly List<CandyCannon> active = new List<CandyCannon>();
        public static IReadOnlyList<CandyCannon> Active { get { return active; } }

        [Header("飛び方")]
        [Tooltip("この大砲だけに使う重力・操作性・溜め時間です。ほかの大砲やプレイヤーの通常性能には影響しません。")]
        public CannonFlightSettings Flight = new CannonFlightSettings();

        [Header("乗り込み")]
        [Min(.5f), Tooltip("操作案内が出て乗り込める水平距離（m）です。大きいほど離れた場所から乗れます。")]
        public float BoardDistance = 2.6f;
        [Tooltip("上下に回転する発射筒です。青い軸（Z）が発射方向になります。")]
        public Transform Barrel;
        [Tooltip("乗ったときにプレイヤーの足が来る位置です。発射筒の子にします。")]
        public Transform Seat;
        [Tooltip("飛び出すときの足元の位置です。軌道はここから始まります。発射筒の子にします。")]
        public Transform Muzzle;

        [Header("演出")]
        [Tooltip("溜め・発射で伸び縮みさせる表示モデルです。当たり判定のある物は指定しないでください。")]
        public Transform BarrelVisual;
        [Tooltip("溜め中に出す砂糖の粒です。未設定なら省略します。")] public ParticleSystem ChargeEffect;
        [Tooltip("発射時に出すキャンディと星の粒です。未設定なら省略します。")] public ParticleSystem FireEffect;
        [Tooltip("飛翔中のプレイヤーに付ける粒のPrefabです。着地すると自動で消えます。未設定なら省略します。")] public GameObject TrailPrefab;
        [Tooltip("着地したときに出す粒のPrefabです。未設定なら省略します。")] public GameObject LandPrefab;
        [Tooltip("効果音を鳴らすAudioSourceです。未設定なら無音です。")] public AudioSource Audio;
        [Tooltip("溜め中の効果音です。")] public AudioClip ChargeSound;
        [Tooltip("発射時の効果音です。")] public AudioClip FireSound;
        [Tooltip("着地時の効果音です。")] public AudioClip LandSound;
        [Range(0f, 1f), Tooltip("大砲の効果音の音量です。0なら無音です。")] public float Volume = .5f;

        Vector3 visualScale; float recoil = -1f; Collider[] solids;
        public abstract bool CanBoard { get; }
        public abstract string FireHint { get; }
        public virtual bool CanAim { get { return false; } }
        public virtual void Aim(float yaw, float pitch) { }
        public abstract Vector3 LaunchVelocity();
        // 発射の確定。falseなら発射を取りやめる。
        public virtual bool ConfirmShot(CannonFlight rider, out string error) { error = null; return true; }
        public virtual void AfterShot() { }
        public Vector3 Forward { get { return Vector3.ProjectOnPlane(Barrel.forward, Vector3.up).normalized; } }

        protected virtual void Awake() { if (BarrelVisual) visualScale = BarrelVisual.localScale; }
        protected virtual void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        protected virtual void OnDisable() { active.Remove(this); }

        protected void PointBarrel(Vector3 direction)
        {
            if (Barrel && direction.sqrMagnitude > .0001f) Barrel.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
        public void IgnorePlayer(Collider player, bool ignore)
        {
            if (solids == null) solids = GetComponentsInChildren<Collider>(true);
            foreach (var c in solids) if (c && player) Physics.IgnoreCollision(player, c, ignore);
        }
        public void ShowCharge(float progress)
        {
            if (BarrelVisual) { float s = .16f * Mathf.Sin(progress * Mathf.PI * .5f), w = .015f * Mathf.Sin(progress * 60f) * progress; BarrelVisual.localScale = Vector3.Scale(visualScale, new Vector3(1f + s * .6f + w, 1f + s * .6f - w, 1f - s)); }
            if (progress <= 0f) { if (ChargeEffect) ChargeEffect.Play(true); Play(ChargeSound); }
        }
        public void ShowFire()
        {
            if (ChargeEffect) ChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (FireEffect) FireEffect.Play(true);
            Play(FireSound); recoil = 0f;
        }
        public void ResetVisual()
        {
            recoil = -1f; if (BarrelVisual) BarrelVisual.localScale = visualScale;
            if (ChargeEffect) ChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        void Play(AudioClip clip) { if (Audio && clip) { Audio.Stop(); Audio.PlayOneShot(clip, Volume); } }
        protected virtual void Update()
        {
            if (recoil < 0f || !BarrelVisual) return;
            recoil += Time.deltaTime;
            float wave = .22f * Mathf.Exp(-recoil * 5f) * Mathf.Cos(recoil * 22f);
            BarrelVisual.localScale = Vector3.Scale(visualScale, new Vector3(1f - wave * .5f, 1f - wave * .5f, 1f + wave));
            if (recoil > 1.2f) ResetVisual();
        }
    }
}
