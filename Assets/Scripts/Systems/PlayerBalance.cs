using System;

namespace SlotGame.Systems
{
    /// <summary>Owns the player's credits. All mutations go through here so the balance can never go negative.</summary>
    public sealed class PlayerBalance
    {
        private readonly int startingBalance;

        public int Current { get; private set; }

        /// <summary>Raised after every change with the new balance.</summary>
        public event Action<int> Changed;

        public PlayerBalance(int startingBalance)
        {
            this.startingBalance = Math.Max(0, startingBalance);
            Current = this.startingBalance;
        }

        public bool CanAfford(int amount) => amount > 0 && Current >= amount;

        /// <summary>Deducts the amount if affordable. Returns false (and changes nothing) otherwise.</summary>
        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) return false;
            Current -= amount;
            Changed?.Invoke(Current);
            return true;
        }

        public void Credit(int amount)
        {
            if (amount <= 0) return;
            Current = (int)Math.Min((long)Current + amount, int.MaxValue);
            Changed?.Invoke(Current);
        }

        public void Reset()
        {
            Current = startingBalance;
            Changed?.Invoke(Current);
        }
    }
}
