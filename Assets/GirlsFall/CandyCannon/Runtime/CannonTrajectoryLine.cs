using System.Collections.Generic;
using UnityEngine;

namespace GirlsFall.Cannon
{
    // 予測線と着地点の輪。目安の表示だけで、当たり判定は持たない。
    public sealed class CannonTrajectoryLine : MonoBehaviour
    {
        LineRenderer path, ring; readonly List<Vector3> points = new List<Vector3>();
        public bool HasLanding { get; private set; }
        public Vector3 Landing { get; private set; }

        public static CannonTrajectoryLine Create(Material material)
        {
            var line = new GameObject("CannonTrajectoryLine").AddComponent<CannonTrajectoryLine>();
            line.path = line.Make("Path", material, .16f, false); line.ring = line.Make("Landing", material, .14f, true);
            return line;
        }
        LineRenderer Make(string label, Material material, float width, bool loop)
        {
            var g = new GameObject(label); g.transform.SetParent(transform, false);
            var r = g.AddComponent<LineRenderer>(); r.sharedMaterial = material; r.widthMultiplier = width; r.loop = loop; r.numCapVertices = 3;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        public void Show(Vector3 from, Vector3 velocity, float gravity, Transform cannon, Transform rider)
        {
            gameObject.SetActive(true); RaycastHit hit;
            HasLanding = CannonTrajectory.Trace(points, from, velocity, gravity, 14f, cannon, rider, out hit);
            Landing = points[points.Count - 1];
            path.positionCount = points.Count; for (int i = 0; i < points.Count; i++) path.SetPosition(i, points[i]);
            bool stand = HasLanding && hit.normal.y > .7f; // 立てる場所は緑、壁などに当たる場所はオレンジ。
            Color c = stand ? new Color(.35f, 1f, .6f) : new Color(1f, .6f, .2f);
            path.startColor = new Color(1f, .45f, .75f); path.endColor = c; ring.startColor = ring.endColor = c; ring.enabled = HasLanding;
            if (!HasLanding) return;
            var turn = Quaternion.FromToRotation(Vector3.up, hit.normal); ring.positionCount = 28;
            for (int i = 0; i < 28; i++) { float a = i / 28f * Mathf.PI * 2f; ring.SetPosition(i, hit.point + hit.normal * .08f + turn * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .9f); }
        }
        public void Hide() { gameObject.SetActive(false); }
    }
}
