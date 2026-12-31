using System;
using System.Collections.Generic;
using OnlyUpPrototype;
using UnityEngine;

namespace GirlsFall.RotatingCakes
{
    [Serializable]
    public sealed class RotatingFloorSnapshot
    {
        [Tooltip("回転ケーキのあるシーンで保存されたかです。古いセーブでは無効として扱います。")] public bool active;
        [Tooltip("保存時の回転時計（秒）です。ロード時に全部の床を同じ向きへ戻します。")] public double clock;
        [Tooltip("保存時に乗っていた回転床の名前です。空なら回転床の上ではありません。")] public string floorId;
        [Tooltip("乗っていた床から見たプレイヤーの位置（m）です。床の上の同じ場所で再開するために使います。")] public Vector3 localPosition;
        public bool Valid()
        {
            return !active || (!double.IsNaN(clock) && !double.IsInfinity(clock) && clock >= 0 && Finite(localPosition.x) && Finite(localPosition.y) && Finite(localPosition.z));
        }
        private static bool Finite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }
    }

    // 全部の回転床を1つの時計で動かし、上に立っているプレイヤーを同じ分だけ運ぶ。
    // プレイヤーの移動処理(-100)より先に床を動かし、見た目・当たり判定・足元のずれをなくす。
    [DefaultExecutionOrder(-110)]
    [DisallowMultipleComponent]
    public sealed class RotatingCakeField : MonoBehaviour
    {
        [Header("回転の時計")]
        [SerializeField, Min(0f), Tooltip("シーン開始時の時計（秒）です。値を変えると、すべての床が互いの関係を保ったまま別の向きから始まります。セーブを読み込んだ場合は保存時の時計に置き換わります。初期値0秒です。")]
        private float startClock;

        private RotatingCakeFloor[] floors = new RotatingCakeFloor[0];
        private PrototypePlayerMotor motor;
        private LedgeClimbController ledge;
        private GroundContactProbe probe;
        public double Clock { get; private set; }
        public float StartClock => startClock;
        public IReadOnlyList<RotatingCakeFloor> Floors => floors;
        public RotatingCakeFloor Riding { get; private set; }

        private void Awake() { floors = GetComponentsInChildren<RotatingCakeFloor>(); SetClock(startClock); }
        private void Update() { Tick(Time.deltaTime); }

        public void SetClock(double time)
        {
            Clock = Math.Max(0, time); foreach (var f in floors) if (f) f.Apply(Clock); Physics.SyncTransforms();
        }

        private bool FindPlayer()
        {
            if (motor) return true;
            motor = FindFirstObjectByType<PrototypePlayerMotor>(); if (!motor) return false;
            ledge = motor.GetComponent<LedgeClimbController>();
            probe = motor.GetComponent<GroundContactProbe>(); if (!probe) probe = motor.gameObject.AddComponent<GroundContactProbe>();
            return true;
        }
        private static RotatingCakeFloor FloorOf(Collider c) { return c ? c.GetComponentInParent<RotatingCakeFloor>() : null; }

        // 検証では実時間を待たずに、決まった刻みで呼べる。
        public void Tick(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            bool player = FindPlayer(); bool climbing = player && ledge && ledge.IsActive;
            RotatingCakeFloor floor = null;
            if (climbing) floor = FloorOf(ledge.SupportCollider);
            else if (player && motor.IsGrounded && !motor.IsExternallyDriven && motor.Controller.enabled) floor = FloorOf(probe.Ground);
            if (player) probe.Clear();
            Quaternion before = floor ? floor.transform.rotation : Quaternion.identity;
            SetClock(Clock + dt); Riding = floor; if (player && !climbing) PushAside(floor); if (!floor) return;
            Quaternion turn = floor.transform.rotation * Quaternion.Inverse(before); Vector3 pivot = floor.transform.position;
            if (climbing) { ledge.FollowSupport(turn, pivot); return; }
            Vector3 position = motor.transform.position, moved = pivot + turn * (position - pivot); moved.y = position.y;
            motor.CarryWithGround(moved - position, floor.VelocityAt(moved), Mathf.DeltaAngle(0f, turn.eulerAngles.y));
            probe.Clear();
        }

        // 回ってきたケーキの側面が身体に入り込んだら、その分だけ外へ押し出してすり抜けを防ぐ。
        // 乗っている床と、上面・底面との接触は対象にしない（足場への乗り降りや移動性能は変えない）。
        private void PushAside(RotatingCakeFloor riding)
        {
            var body = motor.Controller; if (!body.enabled || motor.IsExternallyDriven) return;
            foreach (var f in floors)
            {
                if (!f || f == riding || !f.Shell || !f.Shell.bounds.Intersects(body.bounds)) continue;
                Vector3 away; float depth; if (!Physics.ComputePenetration(body, body.transform.position, body.transform.rotation, f.Shell, f.transform.position, f.transform.rotation, out away, out depth)) continue;
                if (depth < .005f || away.y > .7f) continue;
                // 底に頭が当たっている場合も、下ではなく横へ逃がすと床を抜けるため、求めた向きのまま押す。
                body.Move(away * (depth + .005f) + (motor.IsGrounded ? Vector3.down * .02f : Vector3.zero));
            }
        }

        public static RotatingFloorSnapshot Capture(PrototypePlayerMotor player)
        {
            var field = FindFirstObjectByType<RotatingCakeField>(); if (!field) return null;
            var s = new RotatingFloorSnapshot { active = true, clock = field.Clock, floorId = "" };
            if (player && player.IsGrounded && field.FindPlayer() && field.motor == player)
            {
                var floor = FloorOf(field.probe.Ground); if (floor) { s.floorId = floor.FloorId; s.localPosition = floor.transform.InverseTransformPoint(player.transform.position); }
            }
            return s;
        }
        // 床の向きを先に戻し、保存時に乗っていた床の上の位置を返す。
        public static Vector3 Restore(RotatingFloorSnapshot s, Vector3 savedPosition)
        {
            var field = FindFirstObjectByType<RotatingCakeField>(); if (!field || s == null || !s.active || !s.Valid()) return savedPosition;
            field.SetClock(s.clock); field.Riding = null;
            if (!string.IsNullOrEmpty(s.floorId)) foreach (var f in field.floors) if (f && f.FloorId == s.floorId) return f.transform.TransformPoint(s.localPosition);
            return savedPosition;
        }
    }

    // プレイヤーが直前の移動で踏んだ面だけを覚える。空中・壁・天井は対象にしない。実行時に自動で付く。
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class GroundContactProbe : MonoBehaviour
    {
        public Collider Ground { get; private set; }
        public void Clear() { Ground = null; }
        private void OnControllerColliderHit(ControllerColliderHit hit) { if (hit.normal.y > .5f) Ground = hit.collider; }
    }
}
