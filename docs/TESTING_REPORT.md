# Testing report

**Unity was not available** (Unity download hosts and Docker are unreachable from the authoring sandbox, and Unity needs an account licence). Nothing below ran inside Unity.

## What was executed
`tools/StandInHarness` (run with `dotnet run -- all`, .NET 8) compiles every C# file under `Assets/` (runtime, editor, tests) with Roslyn against hand-written stand-ins for the Unity API, then runs:

| Category | Result |
|---|---|
| Unit tests (27 logic tests + 2 banner-lifecycle tests) | 29 passed, 0 failed |
| Scene generator (`SlotGameBuilder.BuildAll`) against a fake AssetDatabase/SerializedObject: runs, every referenced file exists on disk, every serialized field name/type resolves, no null references on any component, expected objects exist, rebuild keeps edited settings | 39 passed, 0 failed |
| Gameplay on the generated scene with a simulated frame loop (57 checks): spin, left-to-right stops, alignment, no overlap, loss/win/Wild/jackpot payouts, banner shown then hidden and never deactivated, balance, bet limits, insufficient balance, out-of-credits popup and reset, keyboard (Space/Enter/arrows/P/M/Esc), paytable, auto-spin (count, locks, stop, out of credits), 2,000 consecutive spins | 57 passed, 0 failed |

Total 125 passed, 0 failed. The 2,000-spin run also printed a sample hit rate/RTP (it varies per run, e.g. 87% to 107%) which is just sampling noise; the exact theoretical RTP is 96.20% (hit rate 10.84%) from enumeration, and a seeded 1,000,000-spin unit test agrees within 3%.

Defects this harness found and that were fixed: `SessionState` name clash with `UnityEditor.SessionState` (would have been a real compile error); the scene generator overwrote edited symbol settings (an earlier "fix" had not actually been applied).

## Automated tests vs gameplay testing
Everything above is automated (unit tests plus scripted scenarios). **No manual or real-Unity gameplay testing has been done.** The first real Unity compile and Play Mode run will happen in the GitHub Actions workflow and on your first open of the generated scene.

## What this does NOT prove
- Real Unity compilation: the stand-ins may differ from the real API; first open in Unity may still report errors.
- Rendering, layout, UI scaling, audio playback, animation smoothness, Input System behaviour (e.g. Submit key on a selected button), asset import, the WebGL build.
- The stand-in simulates Unity's rule that a coroutine cannot start on an inactive object, which is how the banner bug was reproduced and fixed, but it is still a simulation.
- The GitHub Actions workflow has not been run.

## Play Mode checklist (for the first real run)
1. No Console errors after scene generation. 2. Spin x20: left-to-right stops, aligned, no overlap. 3. Slot Game > Debug > Force Next Spin: Seven + 2 Wild (x80), Jackpot (x200), Loss. 4. Banner fades in and out. 5. Spam Space/Enter. 6. Auto-spin locks. 7. Resize the Game view (16:9, 4:3, portrait). 8. WebGL build in a browser.
