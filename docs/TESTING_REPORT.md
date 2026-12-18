# Testing report

Unity Editor was **not available**, so nothing below was run inside Unity.

## Executed
- `SlotLogicTests.cs` (rules only: RNG, win evaluation, payouts, balance, RTP, `SpinSession`) compiled with Mono against small stand-ins for Unity types and run: **27 passed, 0 failed**. Includes: Wild matching, Seven+2 Wild = x80, triple-Wild jackpot strictly above every other line, payout calculation, insufficient balance, duplicate-spin prevention, resolve-state lock, refund on abort, bet locking, reset, filler weights, simulated RTP vs exact RTP (1M spins).
- Python simulation of reel motion (acceleration, pin, ease-out, settle) at 20/30/60/144 fps with frame jitter: all runs land exactly on the integer position; targets are pinned outside the visible window; reels finish strictly left to right (0 violations in 1,600 runs).
- Python/PIL geometry mock-up of the 1920x1080 layout: no overlapping UI boxes, symbols (78 px, 8 px gap) no longer overlap. This is a mock-up, not a Unity screenshot.

## Written but not executed
- `WinCelebrationTests.cs` (banner stays active when hidden) needs the Unity Test Runner.
- Everything needing the Unity runtime: compilation of the UI/reel/editor code, scene generation, Play Mode, audio, animations, responsive scaling, WebGL build.

## Play Mode checklist
1. Console has no errors after scene generation. 2. Spin x20: reels stop left to right, aligned. 3. Force Seven+2 Wild and Jackpot: banner appears and fades, payout x80 / x200. 4. Force Loss. 5. Spam Space and Enter: one spin per press, bet changes by one step. 6. Auto-spin: paytable/reset/bet locked, stops after N or at no credits. 7. Bet 100 with 60 G: message, bet lowers. 8. Resize window, 16:9 / 4:3 / portrait. 9. WebGL build in browser.
