using OnlyUpPrototype;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GirlsFall
{
    [DefaultExecutionOrder(40)]
    [RequireComponent(typeof(PrototypePlayerMotor), typeof(FallTracker))]
    public sealed class AutoSaveController : MonoBehaviour
    {
        [SerializeField, Min(0.5f)]
        [Header("自動保存の間隔")]
        [Tooltip("地上でのオートセーブ間隔（秒）です。大きいほど保存回数が減り、強制終了時に戻る可能性のある時間が長くなります。小さいほど頻繁に保存します。初期値3秒です。")]
        private float saveInterval = 3f;
        [SerializeField, Range(0.05f, 1f)]
        [Tooltip("空中・落下中のオートセーブ間隔（秒）です。小さいほど最新の位置・速度を細かく残せますが、保存負荷が増えます。初期値0.15秒です。")]
        private float airborneSaveInterval = 0.15f;
        [SerializeField]
        [Header("進行とゴール")]
        [Tooltip("新規開始時のステージ番号です。ロード時はセーブされた番号に置き換わります。番号だけを変えても別Sceneへは移動しません。初期値1です。")]
        private int stage = 1;
        [SerializeField]
        [Tooltip("突破を保存するゴール判定コンポーネントです。このゴールの到達イベントでステージ完了状態を保存します。")]
        private PrototypeGoal goal;
        private PrototypePlayerMotor motor;
        private FallTracker falls;
        private LedgeClimbController ledge;
        private StageRespawn respawn;
        private double playSeconds;
        private LikesSystem likes;
        private CandyExchangeController exchange;
        private float elapsed;
        private bool initialized, quitting, restoring;
        public bool OpeningDialogueCompleted { get; private set; }
        public bool DialoguePaused { get; set; }
        public bool CanSave { get; private set; }
        public string Error { get; private set; }
        public bool StageCompleted { get; private set; }
        public PlayerSaveState LoadedState { get; private set; }

        private void Awake()
        {
            likes = GetComponent<LikesSystem>(); if (!likes) likes = gameObject.AddComponent<LikesSystem>();
            exchange = GetComponent<CandyExchangeController>(); if (!exchange) exchange = gameObject.AddComponent<CandyExchangeController>();
            motor = GetComponent<PrototypePlayerMotor>(); falls = GetComponent<FallTracker>();
            ledge = GetComponent<LedgeClimbController>();
            respawn = GetComponent<StageRespawn>();
        }
        private void Start()
        {
            bool fresh = GameSession.NewGameRequested;
            PlayerSaveState state = GameSession.PendingState;
            if (!fresh && state == null && SaveDataManager.Instance.HasSave)
            {
                if (!SaveDataManager.Instance.TryLoad(out state, out string error))
                {
                    Error = error; CanSave = false; initialized = true; GameSession.Ready(); return;
                }
            }
            if (state != null) Restore(state);
            CanSave = initialized = true;
            if (ledge) ledge.StateChanged += OnTraversalChanged;
            falls.FallStarted += OnFallStarted;
            falls.FallCompleted += OnLanded;
            if (respawn) respawn.Respawned += OnRespawned;
            if (goal) goal.Reached += OnGoal;
            GameSession.Ready();
            GameSettingsManager.Instance.Apply(false);
            // This is a new slot only after successful scene loading, never on the title screen.
            if (fresh || state == null) SaveNow();
        }
        private void LateUpdate()
        {
            if (!initialized || !CanSave || DialoguePaused || Time.timeScale <= 0f || GameSession.IsTransitioning) return;
            playSeconds += Time.deltaTime;
            elapsed += Time.unscaledDeltaTime;
            float interval = !motor.IsGrounded ? airborneSaveInterval : saveInterval;
            if (elapsed >= interval) { elapsed = 0; SaveDataManager.Instance.Save(Capture(), false); }
            Error = SaveDataManager.Instance.LastError;
        }
        public PlayerSaveState Capture()
        {
            var flight = GirlsFall.Cannon.CannonFlight.For(motor);
            var state = new PlayerSaveState
            {
                sceneName = gameObject.scene.name, stage = stage, pv = likes.Balance, pendingLikes = likes.PendingReward, playSeconds = playSeconds,
                exchangeItems = exchange ? exchange.Capture() : null,
                position = transform.position, rotation = transform.rotation,
                horizontalVelocity = motor.HorizontalVelocity, verticalVelocity = motor.VerticalSpeed,
                jumpIntent = motor.JumpHasIntent && !motor.IsLedgeClimbing, jumpTakeoffHeight = motor.JumpStartHeight, jumpIntentElapsed = motor.JumpElapsed,
                grounded = motor.IsGrounded,
                airborne = !motor.IsGrounded || falls.Airborne,
                falling = !motor.IsLedgeClimbing && (falls.IsFalling || (!motor.IsGrounded && motor.VerticalSpeed < 0f)),
                departureHeight = falls.DepartureHeight, peakHeight = falls.PeakHeight,
                stageCompleted = StageCompleted, openingDialogueCompleted = OpeningDialogueCompleted,
                ledgeTraversal = ledge ? ledge.Capture() : null,
                cannonFlight = flight.Capture(),
                rotatingFloor = GirlsFall.RotatingCakes.RotatingCakeField.Capture(motor),
                mapLayout = GirlsFall.MapLayout.MapLayoutMigration.VersionFor(gameObject)
            };
            // 大砲に乗っているだけなら、乗る前に立っていた場所を保存する。
            if (flight.TryGetSavePose(out Vector3 boardPosition, out Quaternion boardRotation))
            {
                state.position = boardPosition; state.rotation = boardRotation; state.horizontalVelocity = Vector3.zero; state.verticalVelocity = 0f;
                state.grounded = true; state.airborne = state.falling = state.jumpIntent = false; state.departureHeight = state.peakHeight = boardPosition.y;
            }
            else if (flight.IsFlying) state.falling = false;
            return state;
        }
        public void Restore(PlayerSaveState state)
        {
            restoring = true;
            likes.RestoreBalance(0);
            try {
            OpeningDialogueCompleted = state.openingDialogueCompleted;
            LoadedState = JsonUtility.FromJson<PlayerSaveState>(JsonUtility.ToJson(state));
            // 配置変更前のセーブだけ、同じ足場の新しい位置へ読み替える。配置を変えていないシーンでは何もしない。
            GirlsFall.MapLayout.MapLayoutMigration.Upgrade(state, gameObject);
            if (exchange) exchange.Restore(state.exchangeItems);
            // 回転床の向きを先に戻し、床の上の同じ場所から再開する。回転床が無いシーンでは何もしない。
            state.position = GirlsFall.RotatingCakes.RotatingCakeField.Restore(state.rotatingFloor, state.position);
            motor.RestoreRuntimeState(state.position, state.rotation, state.horizontalVelocity, state.verticalVelocity, state.grounded && !state.falling);
            motor.RestoreJumpIntent(state.jumpIntent, state.jumpTakeoffHeight, state.jumpIntentElapsed);
            falls.RestoreRuntimeState(state.airborne || state.falling, state.falling, state.departureHeight, state.peakHeight);
            if (state.ledgeTraversal != null && state.ledgeTraversal.active) {
                if (ledge && ledge.enabled) ledge.Restore(state.ledgeTraversal);
                else if (exchange) exchange.Restore(state.exchangeItems);
            motor.RestoreRuntimeState(state.position,state.rotation,state.horizontalVelocity,Mathf.Min(-.5f,state.verticalVelocity),false);
            }
            GirlsFall.Cannon.CannonFlight.For(motor).Resume(state.cannonFlight);
            likes.RestoreBalance(state.pv, state.pendingLikes);
            stage = state.stage; playSeconds = state.playSeconds; StageCompleted = state.stageCompleted;
            if (goal) goal.RestoreReached(state.stageCompleted);
            var camera = UnityEngine.Object.FindFirstObjectByType<ThirdPersonOrbitCamera>();
            if (camera) camera.SnapToTarget();
            } finally { restoring = false; }
        }
        public bool TryCompleteOpeningDialogue()
        {
            bool previous = OpeningDialogueCompleted;
            OpeningDialogueCompleted = true;
            if (SaveNow()) return true;
            OpeningDialogueCompleted = previous;
            return false;
        }
        public bool SaveNow()
        {
            if (!initialized || !CanSave) return false;
            elapsed = 0;
            bool saved = SaveDataManager.Instance.Save(Capture(), true);
            Error = SaveDataManager.Instance.LastError;
            return saved;
        }
        private void OnTraversalChanged() { if (!restoring && !quitting && !GameSession.IsTransitioning) SaveNow(); }
        private void OnFallStarted(float height) { SaveNow(); }
        private void OnLanded(FallReport report) { likes.AcceptLanding(report); SaveNow(); }
        private void OnRespawned() { SaveNow(); }
        private void OnGoal() { StageCompleted = true; SaveNow(); }
        private void OnApplicationPause(bool paused) { if (paused && !GameSession.IsTransitioning) SaveNow(); }
        private void OnApplicationFocus(bool focused) { if (!focused && !GameSession.IsTransitioning) SaveNow(); }
        private void OnApplicationQuit() { if (!GameSession.IsTransitioning) { SaveNow(); SaveDataManager.Instance.Flush(); } quitting = true; }
        private void OnDestroy()
        {
            if (!quitting && initialized && CanSave && !GameSession.IsTransitioning) SaveNow();
            if (ledge) ledge.StateChanged -= OnTraversalChanged;
            if (falls) { falls.FallStarted -= OnFallStarted; falls.FallCompleted -= OnLanded; }
            if (respawn) respawn.Respawned -= OnRespawned;
            if (goal) goal.Reached -= OnGoal;
        }
    }
}
