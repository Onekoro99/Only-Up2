using UnityEngine;

namespace OnlyUpPrototype
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CharacterController), typeof(Animator))]
    public sealed class PrototypePlayerMotor : MonoBehaviour
    {
        [SerializeField]
        [Header("移動の基準と操作性能")]
        [Tooltip("WASDの移動方向を決めるカメラです。カメラの前方を水平面に投影してWの向きにします。未設定の場合は開始時にMain Cameraを探します。")]
        private Transform movementCamera;
        [SerializeField, Min(0f), InspectorName("WalkSpeed")]
        [Tooltip("地上での移動速度（m/秒）です。大きいほど速く、小さいほどゆっくり移動します。初期値3.5です。ジャンプ中の横移動にも影響します。")]
        private float moveSpeed = 3.5f;
        [SerializeField, Min(0f)]
        [Tooltip("移動方向へキャラクターが向き直る速さ（度/秒）です。大きいほど素早く、小さいほどゆっくり回転します。初期値540です。")]
        private float rotationSpeed = 540f;
        [SerializeField, Min(0f)]
        [Tooltip("ジャンプ直後の上向き速度（m/秒）です。大きいほど高く跳び、小さいほど低くなります。実際の高さはGravityとの組み合わせで決まります。初期値7です。")]
        private float jumpSpeed = 7f;
        [SerializeField]
        [Tooltip("上下速度へ加える重力加速度（m/秒²）です。負の値で、−30のように絶対値を大きくすると速く落ち、同じJump Speedでは低くなります。初期値−20です。")]
        private float gravity = -20f;
        [SerializeField, Range(0f, 1f)]
        [Tooltip("空中で横移動速度を切り替える強さ（0〜1）です。大きいほど方向変更に素早く反応し、小さいほど空中で横速度を変えにくくなります。初期値0.75です。")]
        private float airControl = 0.75f;

        [Header("ダッシュ")]
        [SerializeField, InspectorName("EnableDash")]
        [Tooltip("有効なら左Shiftを押しながら移動すると地上で加速します。無効なら従来の通常移動だけになります。空中で押しても加速しません。")]
        private bool enableDash = true;
        [SerializeField, Min(1f), InspectorName("DashSpeedMultiplier")]
        [Tooltip("通常速度に対する地上ダッシュの倍率です。大きいほど速くなり、1で通常速度と同じになります。初期値1.5で、WalkSpeedが3.5m/秒なら最高5.25m/秒です。")]
        private float dashSpeedMultiplier = 1.5f;
        [SerializeField, Min(0.01f), InspectorName("DashAcceleration")]
        [Tooltip("ダッシュによる追加速度を増やす加速度（m/秒²）です。大きいほど素早く、小さいほどゆっくり加速します。初期値8.75で、3.5→5.25m/秒には約0.2秒かかります。通常移動の開始には影響しません。")]
        private float dashAcceleration = 8.75f;
        [SerializeField, Min(0.01f), InspectorName("DashDeceleration")]
        [Tooltip("地上でShiftを離したとき、追加速度を減らす減速度（m/秒²）です。大きいほど素早く通常速度へ戻ります。初期値12で、5.25→3.5m/秒には約0.15秒です。移動入力を離すと従来どおり停止します。")]
        private float dashDeceleration = 12f;
        [SerializeField, InspectorName("AllowDashJump")]
        [Tooltip("有効ならダッシュ中もジャンプできます。無効ならダッシュの追加速度が残っている間はジャンプを受け付けません。ジャンプ高度自体は変わりません。初期値は有効です。")]
        private bool allowDashJump = true;
        private float dashSpeedBonus;
        private float airborneSpeedLimit;
        // CharacterController retains collision flags when it is toggled during teleport.
        private bool refreshGroundedAfterTeleport;
        // 回転床が運んだ直後だけ使う。通常の地面では常に無効・ゼロ。
        private bool carriedByGround;
        private Vector3 carriedVelocity;
        public bool IsDashing { get; private set; }
        public float WalkSpeed => moveSpeed;
        private CharacterController controller;
        private Animator animator;
        private Vector3 horizontalVelocity;
        private LedgeClimbController ledge;
        public bool IsLedgeClimbing => ledge && ledge.IsActive;
        public bool JumpHasIntent { get; private set; }
        public float JumpStartHeight { get; private set; }
        public float JumpElapsed { get; private set; }
        public bool IsGrounded { get; private set; }
        public float VerticalSpeed { get; private set; }
        public Vector3 HorizontalVelocity => horizontalVelocity;
        public CharacterController Controller => controller;
        // Optional surface interaction hook; no receiver means unchanged movement.
        public event System.Action<ControllerColliderHit,float> GroundContact;
        private ControllerColliderHit floorContact;
        public float NormalJumpHeight => jumpSpeed * jumpSpeed / (2f * Mathf.Abs(gravity));
        private void OnControllerColliderHit(ControllerColliderHit hit) { if(hit.normal.y > .5f) floorContact = hit; }
        public bool LaunchToHeight(float height, float simulationDeltaTime) {
            if (!IsGrounded || IsLedgeClimbing || float.IsNaN(height) || float.IsInfinity(height) || height <= 0) return false;
            // Half-step compensation for the existing semi-implicit gravity integrator.
            VerticalSpeed = Mathf.Sqrt(2f * Mathf.Abs(gravity) * height) + .5f * Mathf.Abs(gravity) * Mathf.Clamp(simulationDeltaTime,0,.1f);
            airborneSpeedLimit = Mathf.Max(moveSpeed, horizontalVelocity.magnitude);
            JumpHasIntent = false; JumpElapsed = 0; IsGrounded = false;
            animator.SetBool(GroundedId,false);
            return true;
        }
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int GroundedId = Animator.StringToHash("IsGrounded");

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            ledge = GetComponent<LedgeClimbController>();
            animator = GetComponent<Animator>();
            if (!movementCamera && Camera.main) movementCamera = Camera.main.transform;
            animator.SetBool(GroundedId, true);
            ResetDashMotion();
        }

        private void Update()
        {
            Simulate(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
                Input.GetButtonDown("Jump"), Time.deltaTime, Input.GetKey(KeyCode.LeftShift));
        }

        // Also usable by a deterministic input driver without generating keyboard events.

        // The three-argument entry point keeps existing deterministic drivers compatible.
        public void Simulate(Vector2 input, bool jump, float deltaTime)
        {
            Simulate(input, jump, deltaTime, false);
        }

        // Dash input is explicit so tests and existing movement drivers cannot conflict.
        public void Simulate(Vector2 input, bool jump, float deltaTime, bool dashHeld)
        {
            if (deltaTime <= 0f || !controller.enabled || IsExternallyDriven) return;
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = movementCamera ? Vector3.ProjectOnPlane(movementCamera.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 direction = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            bool groundedBeforeMove = (controller.isGrounded || carriedByGround) && !refreshGroundedAfterTeleport;
            bool hasInput = input.sqrMagnitude > 0.001f;
            if (groundedBeforeMove)
            {
                float targetBonus = enableDash && dashHeld && hasInput
                    ? moveSpeed * (Mathf.Max(1f, dashSpeedMultiplier) - 1f) : 0f;
                float rate = targetBonus > dashSpeedBonus ? dashAcceleration : dashDeceleration;
                dashSpeedBonus = !enableDash || !hasInput ? 0f
                    : Mathf.MoveTowards(dashSpeedBonus, targetBonus, Mathf.Max(0.01f, rate) * deltaTime);
                airborneSpeedLimit = moveSpeed + dashSpeedBonus;
            }
            IsDashing = enableDash && hasInput && (groundedBeforeMove ? dashSpeedBonus > 0.001f : airborneSpeedLimit > moveSpeed + 0.001f);
            if (groundedBeforeMove && VerticalSpeed < 0f) VerticalSpeed = -2f;
            if (groundedBeforeMove && jump && (allowDashJump || !IsDashing)) { VerticalSpeed = jumpSpeed; JumpHasIntent = true; JumpStartHeight = transform.position.y + controller.center.y - controller.height / 2; JumpElapsed = 0; }
            if (JumpHasIntent) JumpElapsed += deltaTime;
            if (ledge && ledge.enabled && ledge.Drive(direction, input.magnitude, deltaTime))
            {
                ResetDashMotion();
                return;
            }
            VerticalSpeed += gravity * deltaTime;
            // Shift never raises this limit in midair. Existing air steering/braking is unchanged.
            float speed = groundedBeforeMove ? moveSpeed + dashSpeedBonus
                : enableDash ? Mathf.Max(moveSpeed, airborneSpeedLimit) : moveSpeed;
            Vector3 desired = direction * speed;
            // 動く床を離れた最初の1回だけ床の速度を引き継ぐ。以後は従来の空中制御がそのまま減衰させる。
            if (!groundedBeforeMove) { horizontalVelocity += carriedVelocity; carriedVelocity = Vector3.zero; }
            else if (!carriedByGround) carriedVelocity = Vector3.zero;
            carriedByGround = false;
            horizontalVelocity = groundedBeforeMove ? desired : Vector3.MoveTowards(horizontalVelocity, desired, moveSpeed * airControl * 8f * deltaTime);
            floorContact = null;
            CollisionFlags flags = controller.Move((horizontalVelocity + Vector3.up * VerticalSpeed) * deltaTime);
            refreshGroundedAfterTeleport = false;
            if ((flags & CollisionFlags.Above) != 0 && VerticalSpeed > 0f) VerticalSpeed = 0f;
            IsGrounded = (flags & CollisionFlags.Below) != 0 && VerticalSpeed <= 0f;
            if (IsGrounded) { VerticalSpeed = -2f; JumpHasIntent = false; if(!groundedBeforeMove && floorContact != null) GroundContact?.Invoke(floorContact,deltaTime); }
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * deltaTime);
            animator.SetFloat(SpeedId, horizontalVelocity.magnitude);
            animator.SetBool(GroundedId, IsGrounded);
        }

        private void ResetDashMotion()
        {
            dashSpeedBonus = 0f;
            airborneSpeedLimit = moveSpeed;
            IsDashing = false;
        }

        // 接地中のプレイヤーを、動く床と同じ分だけ運ぶ。入力・速度・カメラには触れない。
        public void CarryWithGround(Vector3 delta, Vector3 groundVelocity, float yaw)
        {
            if (!IsGrounded || IsLedgeClimbing || IsExternallyDriven || !controller.enabled) return;
            controller.Move(delta + Vector3.down * 0.02f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f) * transform.rotation;
            carriedByGround = true; carriedVelocity = groundVelocity;
        }

        public event System.Action PositionDiscontinuity;
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            PositionDiscontinuity?.Invoke();
            IsExternallyDriven = false;
            if (ledge) ledge.Cancel(false);
            ResetDashMotion();
            carriedByGround = false; carriedVelocity = Vector3.zero;
            JumpHasIntent = false;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            Physics.SyncTransforms();
            horizontalVelocity = Vector3.zero;
            VerticalSpeed = 0f;
            IsGrounded = false;
            refreshGroundedAfterTeleport = true;
            animator.SetFloat(SpeedId, 0f);
            animator.SetBool(GroundedId, true);
        }

        // Imported Generic clips contain root curves; movement belongs to the motor.
        public void RestoreRuntimeState(Vector3 position, Quaternion rotation, Vector3 horizontal, float vertical, bool grounded)
        {
            Teleport(position, rotation);
            horizontalVelocity = horizontal;
            airborneSpeedLimit = Mathf.Max(moveSpeed, horizontal.magnitude);
            VerticalSpeed = vertical;
            IsGrounded = grounded;
            animator.SetFloat(SpeedId, horizontal.magnitude);
            animator.SetBool(GroundedId, grounded);
        }

        public void RestoreJumpIntent(bool intended, float height, float elapsed)
        {
            JumpHasIntent = intended && !IsGrounded; JumpStartHeight = height; JumpElapsed = Mathf.Max(0,elapsed);
        }
        // 大砲など、通常移動とは別の処理がプレイヤーを運ぶ間だけ使う。通常時の性能には関わらない。
        public bool IsExternallyDriven { get; private set; }
        public void BeginExternalDrive()
        {
            if (ledge) ledge.Cancel(false);
            ResetDashMotion(); JumpHasIntent = false; IsExternallyDriven = true;
            horizontalVelocity = Vector3.zero; VerticalSpeed = 0f; animator.SetFloat(SpeedId, 0f);
        }
        public void SetExternalPose(Vector3 position, Quaternion rotation)
        {
            if (!IsExternallyDriven) return;
            controller.enabled = false; transform.SetPositionAndRotation(position, rotation);
        }
        public CollisionFlags MoveExternal(Vector3 delta, Vector3 velocity)
        {
            if (!IsExternallyDriven) return CollisionFlags.None;
            if (!controller.enabled) { controller.enabled = true; Physics.SyncTransforms(); }
            floorContact = null; var flags = controller.Move(delta);
            horizontalVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up); VerticalSpeed = velocity.y; IsGrounded = false;
            animator.SetFloat(SpeedId, 0f); animator.SetBool(GroundedId, false);
            return flags;
        }
        public void EndExternalDrive(bool grounded, float deltaTime)
        {
            if (!IsExternallyDriven) return;
            IsExternallyDriven = false; controller.enabled = true; ResetDashMotion(); JumpHasIntent = false;
            horizontalVelocity = Vector3.zero; VerticalSpeed = grounded ? -2f : Mathf.Min(0f, VerticalSpeed); IsGrounded = grounded; refreshGroundedAfterTeleport = !grounded;
            animator.SetFloat(SpeedId, 0f); animator.SetBool(GroundedId, grounded);
            if (grounded && floorContact != null) GroundContact?.Invoke(floorContact, deltaTime);
        }
        internal void MoveForLedge(Vector3 delta, float dt)
        {
            var flags = controller.Move(delta);
            refreshGroundedAfterTeleport = false;
            horizontalVelocity = Vector3.ProjectOnPlane(delta / Mathf.Max(.001f,dt), Vector3.up);
            VerticalSpeed = delta.y / Mathf.Max(.001f,dt);
            IsGrounded = (flags & CollisionFlags.Below) != 0 && delta.y <= 0;
            animator.SetFloat(SpeedId, 0); animator.SetBool(GroundedId, IsGrounded);
        }
        internal void EndLedge(Vector3 velocity, bool grounded)
        {
            ResetDashMotion();
            horizontalVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            VerticalSpeed = grounded ? -2 : velocity.y; IsGrounded = grounded; JumpHasIntent = false;
            animator.SetFloat(SpeedId, horizontalVelocity.magnitude); animator.SetBool(GroundedId,grounded);
        }
        private void OnAnimatorMove() { }
        private void OnValidate()
        {
            gravity = -Mathf.Max(0.01f, Mathf.Abs(gravity));
            moveSpeed = Mathf.Max(0f, moveSpeed);
            jumpSpeed = Mathf.Max(0f, jumpSpeed);
            rotationSpeed = Mathf.Max(0f, rotationSpeed);
            dashSpeedMultiplier = Mathf.Max(1f, dashSpeedMultiplier);
            dashAcceleration = Mathf.Max(0.01f, dashAcceleration);
            dashDeceleration = Mathf.Max(0.01f, dashDeceleration);
        }
    }
}
