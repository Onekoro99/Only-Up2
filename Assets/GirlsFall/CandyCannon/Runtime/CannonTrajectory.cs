using System.Collections.Generic;
using UnityEngine;

namespace GirlsFall.Cannon
{
    // 弾道の計算。発射・予測線・検証で同じ式を使う。
    public static class CannonTrajectory
    {
        // 最高点の高さを決めて、目標へ届く初速を求める。
        public static Vector3 SolveToTarget(Vector3 from, Vector3 to, float apexAboveTarget, float gravity, out float time)
        {
            float apex = Mathf.Max(from.y, to.y) + Mathf.Max(.5f, apexAboveTarget);
            float up = Mathf.Sqrt(2f * gravity * (apex - from.y));
            time = up / gravity + Mathf.Sqrt(2f * (apex - to.y) / gravity);
            Vector3 flat = Vector3.ProjectOnPlane(to - from, Vector3.up) / time;
            return flat + Vector3.up * up;
        }

        // 最大角度で上昇がmaxRise、最も遠くへ飛ぶ角度で水平距離がdistance（発射口と同じ高さまで）になる初速。
        public static Vector3 FromAngle(Vector3 forward, float pitch, float minPitch, float maxPitch, float maxRise, float distance, float gravity)
        {
            float top = Mathf.Max(1f, maxPitch) * Mathf.Deg2Rad, angle = pitch * Mathf.Deg2Rad;
            float vertical = Mathf.Sqrt(2f * gravity * Mathf.Max(.1f, maxRise));
            float best = Mathf.Clamp(45f, minPitch, maxPitch) * Mathf.Deg2Rad;
            float horizontal = distance * gravity * Mathf.Sin(top) / (2f * vertical * Mathf.Sin(best) * Mathf.Cos(best));
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            return flat * (horizontal * Mathf.Cos(angle)) + Vector3.up * (vertical * Mathf.Sin(angle) / Mathf.Sin(top));
        }

        public static Vector3 PointAt(Vector3 from, Vector3 velocity, float gravity, float time)
        {
            return from + velocity * time + Vector3.down * (.5f * gravity * time * time);
        }

        // 足元の軌道を並べる。何かに当たればそこで終わり、trueを返す。
        public static bool Trace(List<Vector3> points, Vector3 from, Vector3 velocity, float gravity, float maxTime, Transform ignoreA, Transform ignoreB, out RaycastHit hit)
        {
            const float step = .06f, radius = .26f;
            Vector3 body = Vector3.up * .95f;
            points.Clear(); points.Add(from); hit = default(RaycastHit);
            for (float t = step; t <= maxTime; t += step)
            {
                Vector3 a = points[points.Count - 1], b = PointAt(from, velocity, gravity, t), d = b - a;
                float nearest = float.MaxValue;
                foreach (var h in Physics.CapsuleCastAll(a + Vector3.up * radius, a + body * 2f - Vector3.up * radius, radius, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.distance >= nearest || h.distance <= 0f || Owned(h.collider, ignoreA) || Owned(h.collider, ignoreB)) continue;
                    nearest = h.distance; hit = h;
                }
                if (nearest < float.MaxValue) { points.Add(a + d.normalized * nearest); return true; }
                points.Add(b);
            }
            return false;
        }
        static bool Owned(Collider c, Transform owner) { return owner && c.transform.IsChildOf(owner); }
    }
}
