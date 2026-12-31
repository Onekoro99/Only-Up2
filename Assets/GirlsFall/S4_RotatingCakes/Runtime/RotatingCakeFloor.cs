using System.Collections.Generic;
using UnityEngine;

namespace GirlsFall.RotatingCakes
{
    // 仮想ホールの中心（このオブジェクトの位置）を軸に回る足場。1ピースの扇形は頂点が原点に来るように作る。
    // 角度は共通の時計だけから決まるため、フレームレートや一時停止で互いの向きがずれない。
    [DisallowMultipleComponent]
    public sealed class RotatingCakeFloor : MonoBehaviour
    {
        public enum TurnDirection { 時計回り = 1, 反時計回り = -1 }

        [Header("識別")]
        [SerializeField, Tooltip("セーブで「どの床に乗っていたか」を記録する固定の名前です。同じシーン内で重複させないでください。変更すると、その床の上で保存したデータは床の相対位置ではなくワールド座標で再開します。")]
        private string floorId = "";

        [Header("回転")]
        [SerializeField, Min(2f), InspectorName("回転速度（1周の秒数）"), Tooltip("回転速度を、1周にかかる時間（秒）で指定します。大きいほどゆっくり、小さいほど速く回ります。隣の扇形と周期が違うと向き合うタイミングがずれるため、つながる扇形は同じ値にそろえてください。")]
        private float period = 12f;
        [SerializeField, InspectorName("回転方向"), Tooltip("上から見た回転方向です。隣り合う扇形を逆向きにすると、向き合ったときに縁が同じ方向へ動き、飛び移りやすくなります。")]
        private TurnDirection direction = TurnDirection.時計回り;
        [SerializeField, Range(0f, 360f), InspectorName("回転開始角度（度）"), Tooltip("時計が0秒のときの向き（度）です。北（+Z）が0で、時計回りに増えます。隣の扇形と向き合う瞬間を決める位相なので、変更後は飛び移れるか確認してください。")]
        private float startAngle;

        [Header("形（見た目と当たり判定を同時に作り直します）")]
        [SerializeField, Range(1.5f, 8f), InspectorName("回転半径（m）"), Tooltip("回転の中心から外側の縁までの長さ（m）です。大きいほど足場が長く、縁の動きも速くなります。広げると隣の床とぶつかることがあるので、変更後はメニューの「干渉を調べる」で確認してください。")]
        private float radius = 4f;
        [SerializeField, Range(15f, 120f), InspectorName("ケーキの角度（度）"), Tooltip("ケーキ1切れの角度（度）です。90で1/4、60で1/6、45で1/8、30で1/12、22.5で1/16ピースです。小さいほど細く、着地が難しくなります。円形の床では使いません。")]
        private float sliceAngle = 90f;
        [SerializeField, Range(.4f, 3f), InspectorName("足場の厚さ（m）"), Tooltip("上面から底までの厚さ（m）です。上面の高さは変わらず、大きいほど下へ伸びます。厚くすると、下の床に乗ったプレイヤーの頭や下の床に当たりやすくなります。")]
        private float thickness = 1.3f;

        [Header("形の元データ（制作用）")]
        [SerializeField, Tooltip("有効なら円形の床です。ケーキの角度は無視され、全周が足場になります。導入の円形マカロンだけで使います。")]
        private bool fullCircle;
        [SerializeField, Tooltip("見た目を表示しているMeshFilterです。形を変えると、ここへ変形後のメッシュが入ります。未設定なら見た目は変わりません。")]
        private MeshFilter visual;
        [SerializeField, Tooltip("変形の元になるお菓子のメッシュ（FBX）です。扇形の頂点が原点、中心線が+Z、上面が高さ0の形を指定します。")]
        private Mesh sourceMesh;
        [SerializeField, Tooltip("元メッシュの半径（m）です。元のモデルに合わせた記録値で、難易度の調整には使いません。")]
        private float sourceRadius = 4f;
        [SerializeField, Tooltip("元メッシュの角度（度）です。元のモデルに合わせた記録値で、難易度の調整には使いません。")]
        private float sourceAngle = 90f;
        [SerializeField, Tooltip("元メッシュの厚さ（m）です。元のモデルに合わせた記録値で、難易度の調整には使いません。")]
        private float sourceThickness = 1.3f;

        public string FloorId => floorId;
        public float Period => period;
        public int Sign => (int)direction;
        public float StartAngle => startAngle;
        private Collider shell;
        public Collider Shell { get { if (!shell) shell = GetComponent<Collider>(); return shell; } }
        public float Radius => radius;
        public float SliceAngle => fullCircle ? 360f : sliceAngle;
        public float Thickness => thickness;
        // 上から見て時計回りを正とする角速度（ラジアン/秒）。
        public float AngularSpeed => Sign * Mathf.PI * 2f / period;

        public float AngleAt(double time)
        {
            double turns = time / period; turns -= System.Math.Floor(turns);
            return Mathf.Repeat(startAngle + Sign * (float)(turns * 360.0), 360f);
        }
        public void Apply(double time) { transform.localRotation = Quaternion.Euler(0f, AngleAt(time), 0f); }
        public Vector3 VelocityAt(Vector3 worldPoint) { return Vector3.Cross(Vector3.up * AngularSpeed, Vector3.ProjectOnPlane(worldPoint - transform.position, Vector3.up)); }

        private void OnValidate()
        {
            if (float.IsNaN(period) || period < 2f) period = 2f;
            if (direction != TurnDirection.時計回り && direction != TurnDirection.反時計回り) direction = TurnDirection.時計回り;
            startAngle = float.IsNaN(startAngle) ? 0f : Mathf.Repeat(startAngle, 360f);
#if UNITY_EDITOR
            // OnValidateの中ではColliderを差し替えられないため、次の更新でまとめて作り直す（delayCallはUnityが背面にあると動かない）。
            UnityEditor.EditorApplication.update -= RebuildIfNeeded; UnityEditor.EditorApplication.update += RebuildIfNeeded;
#endif
        }
#if UNITY_EDITOR
        // 今付いている当たり判定の名前に形を書いておき、設定値と比べる。元に戻す（Undo）の後も実物とのずれが分かる。
        private string ShapeName { get { return "Collider_" + SliceAngle.ToString("0.###") + "度_" + radius.ToString("0.###") + "_" + thickness.ToString("0.###") + (sourceMesh ? "_" + sourceMesh.name : ""); } }
        private void RebuildIfNeeded()
        {
            UnityEditor.EditorApplication.update -= RebuildIfNeeded;
            if (!this || UnityEditor.EditorUtility.IsPersistent(this)) return;
            if (!Application.isPlaying) { var field = GetComponentInParent<RotatingCakeField>(); Apply(field ? field.StartClock : 0f); }
            var box = GetComponent<MeshCollider>(); if (box && (!box.sharedMesh || box.sharedMesh.name != ShapeName)) RebuildShape();
        }
        // 半径・角度・厚さから、当たり判定と見た目を同じ輪郭で作り直す。複製した床と共有しないよう毎回新しいメッシュにする。
        public void RebuildShape()
        {
            var box = GetComponent<MeshCollider>(); if (box) { var solid = Solid(radius, SliceAngle, thickness); solid.name = ShapeName; box.sharedMesh = null; box.sharedMesh = solid; box.convex = true; }
            if (visual && sourceMesh) visual.sharedMesh = Bend(sourceMesh);
            if (!Application.isPlaying) { UnityEditor.EditorUtility.SetDirty(this); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene); }
        }
        // お菓子のメッシュを扇のように開閉する。切り口は平らなまま、上の飾りの高さは変えない。
        private Mesh Bend(Mesh source)
        {
            float r = radius / sourceRadius, a = fullCircle ? 1f : sliceAngle / sourceAngle, h = thickness / sourceThickness;
            if (Mathf.Abs(r - 1f) < 1e-4f && Mathf.Abs(a - 1f) < 1e-4f && Mathf.Abs(h - 1f) < 1e-4f) return source;
            var m = Instantiate(source); m.name = source.name + "_調整"; var v = m.vertices;
            for (int i = 0; i < v.Length; i++) { float d = Mathf.Sqrt(v[i].x * v[i].x + v[i].z * v[i].z) * r, q = Mathf.Atan2(v[i].x, v[i].z) * a; v[i] = new Vector3(Mathf.Sin(q) * d, v[i].y < 0f ? v[i].y * h : v[i].y, Mathf.Cos(q) * d); }
            m.vertices = v; if (Mathf.Abs(a - 1f) > 1e-4f) m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        // 円なら32角柱、扇形なら頂点が原点の角柱。足りない部分に見えない床は作らない。
        private static Mesh Solid(float radius, float angle, float thickness)
        {
            bool full = angle >= 360f; int n = full ? 32 : Mathf.CeilToInt(angle / 9f); var rim = new List<Vector2>(); if (!full) rim.Add(Vector2.zero);
            for (int i = 0; i < (full ? n : n + 1); i++) { float a = (-angle / 2 + angle * i / n) * Mathf.Deg2Rad; rim.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius); }
            var v = new List<Vector3>(); var t = new List<int>(); int k = rim.Count; foreach (float y in new[] { 0f, -thickness }) foreach (var p in rim) v.Add(new Vector3(p.x, y, p.y));
            for (int i = 1; i + 1 < k; i++) { t.AddRange(new[] { 0, i, i + 1 }); t.AddRange(new[] { k, k + i + 1, k + i }); }
            for (int i = 0; i < k; i++) { int j = (i + 1) % k; t.AddRange(new[] { i, k + j, j, i, k + i, k + j }); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
#endif
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, .4f, .75f); Vector3 last = transform.position + Vector3.forward * radius;
            for (int i = 1; i <= 48; i++) { Vector3 next = transform.position + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.forward * radius; Gizmos.DrawLine(last, next); last = next; }
            Gizmos.color = Color.yellow; Gizmos.DrawLine(transform.position, transform.position + transform.forward * radius);
        }
    }
}
