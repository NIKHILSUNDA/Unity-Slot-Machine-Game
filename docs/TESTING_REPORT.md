# Testing report

Honest status of what was and was not verified. Unity was not available in the authoring environment.

## Verified (executed)
Pure logic (`SlotRNG`, `WinEvaluator`, `PayoutManager`, `RtpCalculator`, `PlayerBalance`) plus `Assets/Tests/EditMode/SlotLogicTests.cs` were compiled with Mono against small stand-ins for the Unity types and run: **14 / 14 tests passed.**
Covered: three-of-a-kind wins, mixed lines lose, Wild in each position, Wild cannot bridge two different symbols, triple Wild, null/empty line, payout = bet x multiplier, per-Wild doubling, losses pay 0, balance never negative or overspent, RNG frequencies match weights (200k draws), reels independent, simulated RTP (1M spins, seeded) within 3% of the exact 94.89%.

Reel motion maths was simulated in Python (24 runs at 20/30/60/144 fps with frame-time jitter): every run ended exactly on the integer landing position, and the pinned target symbols were always at least 3.5 symbol-heights outside the window when pinned (visibility limit 1.82), so they cannot pop in.

## Written but NOT yet run
Everything that needs the Unity runtime: reel rendering, UI layout, scene generation, audio playback, win animations, auto-spin flow, responsive scaling, and the WebGL build. Expect to fix minor compile or layout issues on first open. Checklist to run through in Play mode:
1. Scene builds without errors; reels show symbols aligned in the windows.
2. Spin: reels accelerate, stop left to right, no overlap of spins (spam Space).
3. Win and loss: balance, bet and win readouts update; payout = bet x multiplier.
4. Bet 100 with balance < 100: message shown, no spin. Balance < 10: out-of-credits prompt.
5. Auto-spin stops after N spins and when credits run out; paytable opens and closes; reset restores 1000.
6. Resize the Game view (16:9, 4:3, portrait): layout stays fully visible.
7. Build WebGL and play it from `python3 -m http.server`.
