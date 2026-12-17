using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>All tunable game settings in one asset (create via Assets > Create > Slot Game > Config).</summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Slot Game/Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Economy")]
        [SerializeField, Min(1)] private int startingBalance = 1000;
        [SerializeField] private int[] betOptions = { 10, 50, 100 };
        [Tooltip("A win of at least this multiple of the bet triggers the Big Win celebration.")]
        [SerializeField, Min(1)] private int bigWinMultiplier = 20;
        [Tooltip("Each Wild in a winning line multiplies the win by this factor.")]
        [SerializeField, Min(1)] private int wildMultiplier = 2;
        [SerializeField] private int[] autoSpinOptions = { 5, 10, 25 };

        [Header("Reel Timing (seconds)")]
        [SerializeField, Min(0.2f)] private float accelerationTime = 0.45f;
        [Tooltip("How long the first reel spins at full speed before it starts to stop.")]
        [SerializeField, Min(0.3f)] private float firstReelSpinTime = 1.2f;
        [Tooltip("Extra spin time added for each following reel so they stop one after another.")]
        [SerializeField, Min(0.1f)] private float reelStopStagger = 0.55f;

        [Header("Reel Motion")]
        [Tooltip("Spin speed in symbols per second at full speed.")]
        [SerializeField, Min(1f)] private float maxSpinSpeed = 16f;
        [Tooltip("Minimum number of symbols the reel travels while slowing down.")]
        [SerializeField, Min(3f)] private float decelerationSymbols = 4.5f;
        [SerializeField, Range(0f, 0.3f)] private float landingOvershoot = 0.1f;
        [SerializeField, Min(0.05f)] private float settleTime = 0.2f;

        public int StartingBalance => startingBalance;
        public int[] BetOptions => betOptions;
        public int BigWinMultiplier => bigWinMultiplier;
        public int WildMultiplier => wildMultiplier;
        public int[] AutoSpinOptions => autoSpinOptions;
        public float AccelerationTime => accelerationTime;
        public float FirstReelSpinTime => firstReelSpinTime;
        public float ReelStopStagger => reelStopStagger;
        public float MaxSpinSpeed => maxSpinSpeed;
        public float DecelerationSymbols => decelerationSymbols;
        public float LandingOvershoot => landingOvershoot;
        public float SettleTime => settleTime;
    }
}
