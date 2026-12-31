using OnlyUpPrototype;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall.Cannon
{
    // プレイヤー側の状態管理。乗車・溜め・飛翔・着地を受け持ち、終わると通常操作へ完全に戻す。
    [DefaultExecutionOrder(-90), DisallowMultipleComponent, RequireComponent(typeof(PrototypePlayerMotor))]
    public sealed class CannonFlight : MonoBehaviour
    {
        public enum Phase { Idle, Boarding, Ready, Charging, Flying }
        [Header("操作キー")]
        [Tooltip("大砲に乗る・発射前に降りるキーです。初期値Eです。")] public KeyCode BoardKey = KeyCode.E;
        [Tooltip("発射するキーです。乗っている間だけ働くため、通常のジャンプとは競合しません。初期値Spaceです。")] public KeyCode FireKey = KeyCode.Space;
        [Header("カメラ")]
        [Min(1.5f), Tooltip("乗車中と飛翔中のカメラ距離（m）です。大きいほど遠くから映します。着地すると元の距離へ戻ります。")] public float FlightCameraDistance = 6.5f;
        [Min(1f), Tooltip("乗ったときにカメラが発射方向へ向く速さ（度/秒）です。大きいほど素早く向きます。マウスを動かすと自動の回転は止まります。")] public float CameraTurnSpeed = 260f;

        public Phase State { get; private set; }
        public CandyCannon Current { get; private set; }
        public bool IsActive { get { return State != Phase.Idle; } }
        public bool IsFlying { get { return State == Phase.Flying; } }
        public Vector3 Velocity { get { return velocity + steer; } }
        public float FlightTime { get; private set; }
        public int LandedCount { get; private set; }
        public string Message { get; private set; }

        PrototypePlayerMotor motor; FallTracker falls; CandyKingdom.Motion.CandyMotionDriver motion; ThirdPersonOrbitCamera orbit; AutoSaveController saves; LikesSystem likes;
        Vector3 velocity, steer, boardPosition, seatFrom; Quaternion boardRotation; float gravity, steerAcceleration, maxSteer, timer, priorZoom = -1f, messageTime;
        bool turning, finishing; CandyCannon near; GameObject trail, landPrefab; AudioClip landSound; float landVolume; GUIStyle style;

        void Awake()
        {
            motor = GetComponent<PrototypePlayerMotor>(); falls = GetComponent<FallTracker>(); motion = GetComponent<CandyKingdom.Motion.CandyMotionDriver>();
            saves = GetComponent<AutoSaveController>(); likes = GetComponent<LikesSystem>();
        }
        void OnEnable() { motor.PositionDiscontinuity += Abort; }
        void OnDisable() { motor.PositionDiscontinuity -= Abort; if (IsActive) Abort(); }
        void Update()
        {
            if (Time.timeScale <= 0f) return;
            Tick(Time.deltaTime, new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), Input.GetKeyDown(BoardKey), Input.GetKeyDown(FireKey));
        }

        // 検証でも同じ処理を使えるよう、入力を引数で受け取る。
        public void Tick(float dt, Vector2 move, bool board, bool fire)
        {
            if (dt <= 0f) return;
            if (messageTime > 0f && (messageTime -= dt) <= 0f) Message = null;
            if (State != Phase.Idle && State != Phase.Flying && (!Current || !Current.isActiveAndEnabled)) { Leave(); return; }
            switch (State)
            {
                case Phase.Idle: near = CanInteract() ? FindNear() : null; if (near && board) Board(near); break;
                case Phase.Boarding:
                    timer += dt; float t = Mathf.Clamp01(timer / .35f); Vector3 seat; Quaternion pose; SeatPose(out seat, out pose);
                    motor.SetExternalPose(Vector3.Lerp(seatFrom, seat, t) + Vector3.up * (1.1f * Mathf.Sin(t * Mathf.PI)), Quaternion.Slerp(boardRotation, pose, t));
                    TurnCamera(dt); if (t >= 1f) State = Phase.Ready; break;
                case Phase.Ready:
                    if (board) { Leave(); return; }
                    if (Current.CanAim && move.sqrMagnitude > .01f) Aim(move, dt);
                    Sit(); TurnCamera(dt); ShowLine(true);
                    if (fire) { State = Phase.Charging; timer = 0f; Current.ShowCharge(0f); }
                    break;
                case Phase.Charging:
                    if (board) { Current.ResetVisual(); Leave(); return; }
                    timer += dt; Sit(); float length = Mathf.Max(.01f, Current.Flight.ChargeTime); Current.ShowCharge(Mathf.Clamp01(Mathf.Max(.001f, timer / length)));
                    if (timer >= length) Fire(); break;
                case Phase.Flying: Fly(dt, move); break;
            }
        }
        bool CanInteract() { return motor.enabled && motor.IsGrounded && !motor.IsLedgeClimbing && !GameSession.IsTransitioning && !(saves && saves.DialoguePaused); }
        CandyCannon FindNear()
        {
            CandyCannon best = null; float distance = float.MaxValue;
            foreach (var c in CandyCannon.Active)
            {
                Vector3 d = c.transform.position - transform.position; float flat = new Vector2(d.x, d.z).magnitude;
                if (!c.CanBoard || flat > c.BoardDistance || Mathf.Abs(d.y) > 1.5f || flat >= distance) continue;
                distance = flat; best = c;
            }
            return best;
        }
        void SeatPose(out Vector3 position, out Quaternion rotation) { position = Current.Seat.position; rotation = Quaternion.LookRotation(-Current.Barrel.up, Current.Barrel.forward); }
        void Sit() { Vector3 p; Quaternion r; SeatPose(out p, out r); motor.SetExternalPose(p, r); }

        public bool Board(CandyCannon cannon)
        {
            if (State != Phase.Idle || !cannon || !cannon.CanBoard || !CanInteract()) return false;
            Current = cannon; near = null; boardPosition = seatFrom = transform.position; boardRotation = transform.rotation; timer = 0f; Message = null;
            motor.BeginExternalDrive(); cannon.IgnorePlayer(motor.Controller, true); State = Phase.Boarding;
            FindCamera(); turning = orbit; ZoomOut(); return true;
        }
        void Aim(Vector2 move, float dt)
        {
            var placed = Current as PlacedCandyCannon; if (!placed) return;
            float yaw = move.x * placed.TurnSpeed * dt; Current.Aim(yaw, move.y * placed.PitchSpeed * dt);
            if (orbit) orbit.ApplyLook(new Vector2(yaw / Mathf.Max(.01f, orbit.Sensitivity), 0f));
        }
        void ShowLine(bool show) { var placed = Current as PlacedCandyCannon; if (placed) placed.ShowLine(show, transform); }

        // 発射前に降りる。乗る前に立っていた場所へ戻り、大砲は消費しない。
        public void Leave()
        {
            if (State == Phase.Idle || State == Phase.Flying) return;
            Vector3 p = boardPosition; Quaternion r = boardRotation; Finish(false, 0f); motor.Teleport(p, r); if (falls) falls.ResetTracking();
        }
        public bool Fire()
        {
            if (State != Phase.Ready && State != Phase.Charging) return false;
            Vector3 v = Current.LaunchVelocity(); var f = Current.Flight; string error;
            motor.SetExternalPose(Current.Muzzle.position, Quaternion.LookRotation(Current.Forward));
            Launch(v, Vector3.zero, f.Gravity, f.SteerAcceleration, f.MaxSteerSpeed, 0f);
            // 使用済みの記録と飛翔中の記録は、同じセーブへ一緒に書き込む。
            if (!Current.ConfirmShot(this, out error)) { State = Phase.Ready; Current.ResetVisual(); Sit(); Message = error; messageTime = 3f; return false; }
            ShowLine(false); Current.ShowFire(); Current.AfterShot();
            landPrefab = Current.LandPrefab; landSound = Current.LandSound; landVolume = Current.Volume;
            if (Current.TrailPrefab) trail = Instantiate(Current.TrailPrefab, transform.position + Vector3.up * .9f, Quaternion.identity, transform);
            return true;
        }
        void Launch(Vector3 v, Vector3 side, float g, float acceleration, float limit, float elapsed)
        {
            velocity = v; steer = side; gravity = g; steerAcceleration = acceleration; maxSteer = limit; FlightTime = elapsed; State = Phase.Flying;
            motor.MoveExternal(Vector3.zero, Velocity);
        }
        void Fly(float dt, Vector2 move)
        {
            FlightTime += dt;
            if (steerAcceleration > 0f && maxSteer > 0f && move.sqrMagnitude > .01f)
            {
                FindCamera(); Vector3 ahead = orbit ? Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized : transform.forward;
                Vector3 want = ahead * move.y + Vector3.Cross(Vector3.up, ahead) * move.x;
                steer = Vector3.ClampMagnitude(steer + Vector3.ClampMagnitude(want, 1f) * (steerAcceleration * dt), maxSteer);
            }
            // 加速度が一定なので、フレームの長さが変わっても同じ軌道になる。
            Vector3 delta = Velocity * dt + Vector3.down * (.5f * gravity * dt * dt), before = transform.position;
            velocity += Vector3.down * (gravity * dt);
            var flat = Vector3.ProjectOnPlane(Velocity, Vector3.up); if (flat.sqrMagnitude > 1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 540f * dt);
            CollisionFlags hit = motor.MoveExternal(delta, Velocity);
            if ((hit & CollisionFlags.Below) != 0 && velocity.y <= 0f) { Land(dt); return; }
            if ((hit & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
            Vector3 moved = Vector3.ProjectOnPlane(transform.position - before, Vector3.up), wanted = Vector3.ProjectOnPlane(delta, Vector3.up);
            if ((hit & CollisionFlags.Sides) != 0 && wanted.magnitude > .001f && Vector3.Dot(moved, wanted.normalized) < wanted.magnitude * .5f)
            { velocity = Vector3.up * Mathf.Min(0f, velocity.y); steer = Vector3.zero; } // 壁に当たったら勢いを失って落ちる。
            if (FlightTime > 40f) Finish(false, dt); // 挟まって着地できない場合の保険。いいね！は加算されない。
        }
        void Land(float dt)
        {
            Vector3 at = transform.position; if (falls) falls.ResetTracking(); LandedCount++;
            if (landPrefab) Destroy(Instantiate(landPrefab, at, Quaternion.identity), 2f);
            if (landSound) AudioSource.PlayClipAtPoint(landSound, at, landVolume);
            Finish(true, dt); if (saves && saves.CanSave) saves.SaveNow();
        }
        // 移動・重力・入力・カメラを通常へ戻す唯一の出口。
        void Finish(bool grounded, float dt)
        {
            if (finishing) return; finishing = true;
            ShowLine(false); if (Current) { Current.IgnorePlayer(motor.Controller, false); if (State != Phase.Flying) Current.ResetVisual(); }
            State = Phase.Idle; Current = null; velocity = steer = Vector3.zero; turning = false; landPrefab = null; landSound = null;
            if (trail && !gameObject.activeInHierarchy) { Destroy(trail); trail = null; } // シーンを閉じる途中は、親を付け替えずに消す。
            if (trail) { var ps = trail.GetComponentInChildren<ParticleSystem>(); trail.transform.SetParent(null); if (ps) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); Destroy(trail, 1.5f); trail = null; }
            Vector3 flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (flat.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(flat);
            if (falls) falls.ResetTracking(); if (motion) motion.ResetTracking();
            motor.EndExternalDrive(grounded, dt);
            if (orbit && priorZoom > 0f) orbit.SetZoomDistance(priorZoom); priorZoom = -1f; finishing = false;
        }
        // スタートへ戻る・ロード・ワープなど、ほかの処理が位置を変えるときに中断する。
        void Abort() { if (IsActive) Finish(false, 0f); }

        void FindCamera() { if (!orbit) orbit = FindFirstObjectByType<ThirdPersonOrbitCamera>(); }
        void ZoomOut() { if (!orbit) return; if (priorZoom < 0f) priorZoom = orbit.TargetDistance; orbit.SetZoomDistance(FlightCameraDistance); }
        void TurnCamera(float dt)
        {
            if (!turning || !orbit) return;
            if (Mathf.Abs(Input.GetAxis("Mouse X")) > .05f && State == Phase.Ready) { turning = false; return; }
            float left = Mathf.DeltaAngle(orbit.Yaw, Quaternion.LookRotation(Current.Forward).eulerAngles.y), step = Mathf.Clamp(left, -CameraTurnSpeed * dt, CameraTurnSpeed * dt);
            orbit.ApplyLook(new Vector2(step / Mathf.Max(.01f, orbit.Sensitivity), 0f)); if (Mathf.Abs(left) < .5f) turning = false;
        }

        // 乗車中に終了した場合は、乗る前に立っていた場所を保存する。
        public bool TryGetSavePose(out Vector3 position, out Quaternion rotation) { position = boardPosition; rotation = boardRotation; return IsActive && State != Phase.Flying; }
        public CannonFlightSnapshot Capture()
        {
            if (State != Phase.Flying) return null;
            return new CannonFlightSnapshot { active = true, velocity = velocity, steer = steer, gravity = gravity, steerAcceleration = steerAcceleration, maxSteerSpeed = maxSteer, elapsed = FlightTime };
        }
        public void Resume(CannonFlightSnapshot s)
        {
            if (s == null || !s.active) return;
            motor.BeginExternalDrive(); FindCamera(); ZoomOut();
            Launch(s.velocity, s.steer, s.gravity, s.steerAcceleration, s.maxSteerSpeed, Mathf.Min(s.elapsed, 30f));
            if (falls) falls.ResetTracking();
        }

        void OnGUI()
        {
            if (Time.timeScale <= 0f || GameSession.IsTransitioning) return;
            string text = Message;
            if (text == null && State == Phase.Idle && near) text = BoardKey + "：大砲に乗る";
            else if (text == null && State == Phase.Ready) text = FireKey + "：発射　　" + BoardKey + "：降りる\n" + Current.FireHint;
            else if (text == null && State == Phase.Charging) text = "発射準備中…　" + BoardKey + "：やめる";
            if (text == null) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 30 };
            if (likes) style.font = likes.HudFont; style.normal.textColor = new Color(.5f, .14f, .32f);
            var matrix = GUI.matrix; var color = GUI.color; float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f); GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = 640f, h = text.Contains("\n") ? 112f : 68f; var box = new Rect(Screen.width / scale * .5f - w * .5f, Screen.height / scale - 150f - h, w, h);
            GUI.color = new Color(1f, .42f, .66f, .95f); GUI.DrawTexture(new Rect(box.x - 4f, box.y - 4f, w + 8f, h + 8f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, .95f, .97f, .97f); GUI.DrawTexture(box, Texture2D.whiteTexture); GUI.color = Color.white; GUI.Label(box, text, style);
            GUI.matrix = matrix; GUI.color = color;
        }

        public static CannonFlight For(PrototypePlayerMotor target) { var f = target.GetComponent<CannonFlight>(); return f ? f : target.gameObject.AddComponent<CannonFlight>(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded -= Setup; SceneManager.sceneLoaded += Setup; }
        static void Setup(Scene scene, LoadSceneMode mode) { foreach (var root in scene.GetRootGameObjects()) foreach (var m in root.GetComponentsInChildren<PrototypePlayerMotor>(true)) For(m); }
    }
}
