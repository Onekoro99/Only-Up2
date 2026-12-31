using System;
using UnityEngine;

namespace GirlsFall
{
    [Serializable]
    public sealed class PlayerSaveState
    {
        public int schemaVersion = 1;
        public string sceneName = GameSession.GameplayScene;
        public int stage = 1;
        [Tooltip("購入済み個数と設置済み足場の記録です。旧セーブでは未設定となり空の状態として扱います。")] public ExchangeSaveState exchangeItems;
        public long pv; // Legacy storage key: current likes balance.
        [Tooltip("着地済みで接地安定待ちのいいね！です。残高と同じセーブに記録し、ロード時の消失・二重加算を防ぎます。")] public long pendingLikes;
        public double playSeconds;
        public string savedAtUtc;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 horizontalVelocity;
        public float verticalVelocity;
        [Tooltip("保存時に自分で開始したジャンプが続いているかです。単なる落下からの自動つかまりと区別します。")] public bool jumpIntent;
        [Tooltip("そのジャンプを開始した足元のワールド高度（m）です。ロード後も同じ到達上限を使います。")] public float jumpTakeoffHeight;
        [Tooltip("ジャンプ開始からの経過時間（秒）です。ロードで判定の有効時間を延長しません。")] public float jumpIntentElapsed;
        public bool grounded;
        public bool falling;
        public bool airborne;
        public float departureHeight;
        public float peakHeight;
        public bool stageCompleted;
        public bool openingDialogueCompleted;
        [Tooltip("よじ登り途中の状態です。古いセーブでは未設定となり通常状態として読み込みます。")]
        public OnlyUpPrototype.LedgeTraversalSnapshot ledgeTraversal;
        [Tooltip("大砲で飛翔中の状態です。古いセーブでは未設定となり通常状態として読み込みます。")]
        public GirlsFall.Cannon.CannonFlightSnapshot cannonFlight;
        [Tooltip("回転ケーキの時計と、乗っていた床の記録です。古いセーブでは未設定となり通常の座標で読み込みます。")]
        public GirlsFall.RotatingCakes.RotatingFloorSnapshot rotatingFloor;
        [Tooltip("保存したときのマップ配置の版です。古いセーブは0となり、配置を変えたシーンで読み込むと新しい足場の位置へ読み替えます。")]
        public int mapLayout;

        public bool IsValid()
        {
            return (exchangeItems == null || exchangeItems.Valid()) && schemaVersion == 1 && (sceneName == GameSession.GameplayScene || sceneName == GameSession.LegacyGameplayScene || sceneName == GameSession.CandyCliffScene) && stage >= 1 && pv >= 0 && pendingLikes >= 0 &&
                playSeconds >= 0 && !double.IsNaN(playSeconds) && !double.IsInfinity(playSeconds) &&
                Finite(position.x) && Finite(position.y) && Finite(position.z) &&
                Finite(rotation.x) && Finite(rotation.y) && Finite(rotation.z) && Finite(rotation.w) &&
                Finite(horizontalVelocity.x) && Finite(horizontalVelocity.y) && Finite(horizontalVelocity.z) &&
                Finite(jumpTakeoffHeight) && Finite(jumpIntentElapsed) && jumpIntentElapsed >= 0 && !(jumpIntent && grounded) && Finite(verticalVelocity) && Finite(departureHeight) && Finite(peakHeight) &&
                rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w > 0.5f &&
                (cannonFlight == null || (cannonFlight.Valid() && !(cannonFlight.active && grounded))) &&
                (rotatingFloor == null || rotatingFloor.Valid()) &&
                !(falling && grounded) && (ledgeTraversal == null || ledgeTraversal.Valid()) && !(ledgeTraversal != null && ledgeTraversal.active && grounded);
        }
        private static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }
}
