using System.Linq;
using UnityEditor;
using UnityEngine;
using SlotGame.Gameplay;

namespace SlotGame.Editor
{
    /// <summary>Play Mode QA helpers: force the next spin to a chosen line so win paths can be checked on demand.</summary>
    public static class DebugSpinMenu
    {
        [MenuItem("Slot Game/Debug/Force Next Spin - 3 x Seven")] private static void Seven() => Force("Seven", "Seven", "Seven");
        [MenuItem("Slot Game/Debug/Force Next Spin - 3 x Cherry")] private static void Cherry() => Force("Cherry", "Cherry", "Cherry");
        [MenuItem("Slot Game/Debug/Force Next Spin - Seven + 2 Wild (x80)")] private static void SevenWilds() => Force("Wild", "Seven", "Wild");
        [MenuItem("Slot Game/Debug/Force Next Spin - 3 x Wild jackpot")] private static void Jackpot() => Force("Wild", "Wild", "Wild");
        [MenuItem("Slot Game/Debug/Force Next Spin - Loss (Cherry Bell Bar)")] private static void Loss() => Force("Cherry", "Bell", "Bar");

        private static void Force(params string[] names)
        {
            var machine = Object.FindObjectOfType<SlotMachineController>();
            if (!Application.isPlaying || machine == null) { Debug.LogWarning("Enter Play Mode with the Main scene open first."); return; }
            var line = names.Select(n => machine.Symbols.FirstOrDefault(s => s != null && s.DisplayName == n)).ToArray();
            if (line.Any(s => s == null)) { Debug.LogWarning("A requested symbol is missing from the machine."); return; }
            machine.ForceNextOutcome(line);
            Debug.Log("[SlotGame] Next spin forced to: " + string.Join(", ", names));
        }
    }
}
