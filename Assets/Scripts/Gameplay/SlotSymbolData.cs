using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Designer-facing definition of one reel symbol. Everything that varies per symbol (art, rarity, payout)
    /// lives here so the math can be tuned without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "Symbol_New", menuName = "Slot Game/Symbol")]
    public sealed class SlotSymbolData : ScriptableObject
    {
        [SerializeField] private string displayName = "Symbol";
        [SerializeField] private Sprite sprite;

        [Tooltip("Relative chance of this symbol landing on a reel. Higher = more common.")]
        [SerializeField, Min(0)] private int weight = 1;

        [Tooltip("Win = bet x this value when three of this symbol land on the payline.")]
        [SerializeField, Min(0)] private int payoutMultiplier = 1;

        [Tooltip("Wild symbols substitute for any other symbol and double the payout per Wild in the line.")]
        [SerializeField] private bool isWild;

        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public int Weight => weight;
        public int PayoutMultiplier => payoutMultiplier;
        public bool IsWild => isWild;

        /// <summary>Used by the editor scene builder and unit tests to configure a symbol from code.</summary>
        public void Configure(string name, Sprite symbolSprite, int symbolWeight, int symbolPayout, bool wild)
        {
            displayName = name;
            sprite = symbolSprite;
            weight = Mathf.Max(0, symbolWeight);
            payoutMultiplier = Mathf.Max(0, symbolPayout);
            isWild = wild;
        }
    }
}
