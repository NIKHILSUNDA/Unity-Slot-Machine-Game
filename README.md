# Jackpot Slot Machine (Unity 2D)

A 3-reel 2D slot machine for the Underpin Technology Unity assignment, built on the supplied cabinet, symbol, button and popup art.

> **Current status (please read).** All scripts compile and 125 checks pass in a stand-in harness (`tools/StandInHarness`), which runs the unit tests, the scene generator and full gameplay flows against hand-written stand-ins for the Unity API. **That is not Unity.** The project has never been opened in the Unity Editor, so real Unity compilation, Play Mode behaviour and rendering are unverified. There is **no WebGL build in `Build/WebGL/`, no committed scene and no `.meta` files yet**; they can be produced without a local Unity install through the included GitHub Actions workflow (`docs/CI_SETUP.md`) or locally (sections 7 and 8).

## 1. Overview
Pull the lever (or press SPIN). Three reels accelerate, cruise, then stop one after another with a small bounce. Matching symbols on the payline win `bet x multiplier`.

## 2. Features
- 3 independent reels, staggered left-to-right stops, smooth acceleration and deceleration, exact alignment
- Outcome decided first by a weighted RNG (`SlotRNG`); reels are then animated to land on it
- Decorative filler symbols use the same weights but a separate RNG instance and random source
- Balance, selectable bet (10 / 50 / 100 G), win display, insufficient-balance handling, out-of-credits prompt
- Win highlighting, small and big win celebrations, sound effects, button feedback

## 3. Controls
| Action | Mouse / touch | Keyboard |
|---|---|---|
| Spin | SPIN button or lever | Space / Enter |
| Bet | arrows, MAX BET | Up / Down |
| Auto-spin | `xN` cycles 5/10/25, AUTO starts/stops | - |
| Paytable | PAYTABLE (not available during auto-spin) | P, Esc closes |
| Sound | SOUND | M |
| Reset | RESET then YES | - |

## 4. Payout rules
The payline is the middle row. Three matching symbols win; **Wild substitutes for any symbol**.

| Symbol | Weight | 3 of a kind |
|---|---|---|
| Cherry | 30 | x3 |
| Bell | 24 | x5 |
| BAR | 20 | x10 |
| Seven | 12 | x20 |
| Wild | 4 | x200 (all three Wild = jackpot) |

Each Wild inside a winning line doubles the win (Seven + 1 Wild = x40, Seven + 2 Wild = x80). The best non-jackpot line is therefore x80, and the triple-Wild jackpot (x200) is strictly higher; a unit test enforces this. A win of x20 or more shows the Big Win celebration.

Theoretical figures from exact enumeration of all 125 combinations (`RtpCalculator`): hit rate 10.84%, RTP 96.20%. These are calculated values, not measured in a running game.

## 5. Architecture
`GameManager` (flow) drives `SpinSession` (pure rules: state machine, bet, balance, payout), `SlotMachineController` (-> 3 `ReelController`, `SlotRNG`, `WinEvaluator`), `UIManager` (view only, raises events), `AudioManager`, `AutoSpinController`. Symbols and tuning live in ScriptableObjects (`SlotSymbolData`, `GameConfig`). No per-frame polling except `KeyboardShortcuts`.

## 6. Folder structure
```
Assets/ Scripts/{Core,Gameplay,UI,Systems,Editor}  Prefabs  Scenes  Animations  UI (buttons, popup)  Sounds  Art  Fonts  Settings  Tests/EditMode
Build/WebGL   docs/ (CI setup, testing report, design reference)   tools/StandInHarness   .github/workflows/
```
`Animations/` is required by the brief but intentionally holds only a `.gitkeep`: all motion is code-driven, so there are no animation clips. `Prefabs/`, `Scenes/` and `Settings/` are filled when the scene is generated.

## 7. Open the project (Windows)
1. Install **Unity Hub** and **Unity 2022.3 LTS** (project file: 2022.3.62f1) with the **WebGL Build Support** module.
2. Unity Hub -> Add -> this folder. Wait for the first import.
3. The project generates the symbol assets, the `SlotSymbol` prefab and `Assets/Scenes/Main.unity` automatically on first open. If it does not, run **Slot Game > Build Scene and Assets**. Fix any compile errors the Console reports.
4. Open `Assets/Scenes/Main.unity`, press Play.
5. Run tests: Window > General > Test Runner > EditMode > Run All.
6. QA helper (Play Mode): **Slot Game > Debug > Force Next Spin ...** forces a chosen result for the next spin.
7. Commit the generated `.meta` files, `Main.unity`, prefab and `Assets/Settings` (do not delete `.meta` files).

## 8. WebGL build (Windows)
In Unity: **Slot Game > Build WebGL**, or from PowerShell:
```
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SlotGame.Editor.BuildScript.BuildWebGL -logFile build.log
```
Output: `Build/WebGL/` (`index.html`, `Build/*.loader.js`, `.data`, `.framework.js`, `.wasm`). **No Unity install?** Use the GitHub Actions route in `docs/CI_SETUP.md`; it generates the scene, builds WebGL and commits the results. Test it locally from `Build\WebGL`: `py -m http.server 8000`, open http://localhost:8000. A GitHub Actions workflow (`.github/workflows/webgl-build.yml`, branch `main`) can build and publish to GitHub Pages after adding Unity license secrets; it has not been run.

## 9. Bonus features
Wild symbol (original art; none was supplied), Wild win multiplier, auto-spin, paytable, reset, mute, small and big win celebrations, lever interaction, keyboard shortcuts.

## 10. Development approach
Outcome-first: the RNG decides the line, the reel strip pins that symbol a few cells ahead and lands on an integer position, so the picture always equals the result. Rules are Unity-free so they can be tested. Payouts were tuned by enumerating every combination.

## 11. Assets
Cabinet, lever, reels, symbols, HUD panel, buttons and popup are the supplied assets (renamed, unchanged; blank gold buttons derived from the supplied YES/NO buttons). Wild symbol, effect sprites and sound effects are original. Font: DejaVu Sans Condensed Bold (free licence in `Assets/Fonts`).

## 12. Known limitations
- Not yet compiled or played in Unity; no WebGL build, scene or `.meta` files committed yet (steps above).
- Single payline, 4 supplied symbols plus Wild. Portrait screens are letterboxed.
- Keyboard shortcuts need the legacy Input Manager (default in 2022.3).
- Layout was checked only with a 2D mock-up, not a real screenshot.
- The GitHub Actions workflow has not been run; the first run may need small fixes.
- Git commits use a placeholder author email; set yours with `git config user.email` before pushing (or rewrite authors).
