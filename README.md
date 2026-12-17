# Jackpot Slot Machine (Unity 2D)

A 3-reel 2D slot machine built in Unity for the Underpin Technology Unity assignment. It uses the supplied cabinet, symbol, button and popup art, adds a Wild symbol, win multipliers, auto-spin, a paytable and reset, and is structured as a small, testable C# codebase.

> **Status, read this first.** The game code, scene builder and unit tests are written and the pure game maths is verified (see [docs/TESTING_REPORT.md](docs/TESTING_REPORT.md)). The Unity-side code (reels, UI, scene generation) was **written without access to a Unity Editor and has not been compiled or played yet**, and `Build/WebGL/` does **not** contain a build yet. Section 10 gives the exact one-time steps to produce it.

## 1. Game overview
Pull the lever (or press **SPIN**) to spin three reels. The reels accelerate, cruise, then stop one after another with a small mechanical bounce. If the symbols on the payline match, you win `bet x symbol multiplier`.

## 2. Features
- 3 independent reels, staggered stops, smooth acceleration/deceleration, exact symbol alignment
- Outcome decided first by a weighted RNG; reels animate *to* that result (display always equals outcome)
- Balance, selectable bet (10 / 50 / 100 G, as in the design reference), win display
- Bet deducted on spin, insufficient-balance handling, out-of-credits restart prompt
- Win highlighting (pulsing symbols), small-win and big-win celebrations with coin/sparkle confetti
- Generated sound effects: lever, spin loop, reel stops, win/big win, lose, coins, button clicks, error
- Responsive layout that letterboxes the 1920x1080 design to any window size
- Bonus: Wild symbol, win multiplier, auto-spin (5/10/25), paytable, reset, mute, keyboard shortcuts

## 3. How to play / controls
| Action | Mouse / touch | Keyboard |
|---|---|---|
| Spin | SPIN button or click the lever | Space / Enter |
| Change bet | arrows on the BET panel, MAX BET | Up / Down (or Left / Right) |
| Auto-spin | `xN` picks 5/10/25, AUTO starts and stops | - |
| Paytable | PAYTABLE | P (Esc closes) |
| Sound | SOUND button | M |
| Reset | RESET then YES | - |

## 4. Winning and payout rules
The payline is the middle row. Three matching symbols win; a **Wild substitutes for any symbol**.

| Symbol | Weight | 3-of-a-kind pays |
|---|---|---|
| Cherry | 30 | x3 |
| Bell | 24 | x5 |
| BAR | 20 | x10 |
| Seven | 12 | x20 |
| Wild (jackpot) | 4 | x50 |

- Each Wild inside a winning line **doubles** the win (2 Wilds = x4). Three Wilds pay the jackpot value without stacking.
- A win of x20 the bet or more triggers the **Big Win** celebration.
- Exact theoretical figures (computed by `RtpCalculator`, asserted by a unit test): **hit rate 10.8%, return-to-player 94.89%**.

## 5. Architecture
```
GameManager (flow) --- UIManager (view, events only)
   |  \                     WinCelebration, PaytablePanel, ConfettiBurst, LeverView, ButtonFeedback
   |   +-- AutoSpinController (via IAutoSpinHost)
   +-- SlotMachineController --- ReelController x3 --- SlotSymbol (pooled views)
   |        +-- SlotRNG (IRandomSource)      <- decides outcome, no visuals
   |        +-- WinEvaluator (pure)
   +-- PayoutManager (pure), PlayerBalance, AudioManager, GameConfig / SlotSymbolData (ScriptableObjects)
```
Key decisions: RNG, win evaluation, payouts and balance are plain C# with no visual dependencies (unit-tested). The UI raises events and contains no rules. Symbols and tuning live in ScriptableObjects. There are no per-frame `Update` loops except an optional keyboard poll; reels and effects run in coroutines that exist only while active. Reel cells are pooled (7 per reel), nothing is allocated while spinning.

## 6. Folder structure
```
Assets/
  Art/ (Background, Machine, Symbols, Buttons, Popup, Effects)   Audio/Sfx   Fonts   Prefabs   Scenes   Settings   UI   Animations   Materials
  Scripts/ Core (GameManager, GameConfig)  Gameplay (reels, RNG, win logic)  UI  Systems (balance, payout, audio, auto-spin)  Editor (scene + build tooling)
  Tests/EditMode (logic tests)
Build/WebGL        .github/workflows/webgl-build.yml        docs/
```
`Animations/`, `Materials/` and `UI/` are present for structure; motion is code-driven, and UI art lives in `Art/`.

## 7. Open the project
1. Unity Hub -> Add -> select this folder. Editor **2022.3 LTS** (project file says 2022.3.62f1; newer versions will offer to upgrade). Add the **WebGL Build Support** module.
2. On first open the project generates the symbol assets, prefab and `Assets/Scenes/Main.unity` automatically. If that does not happen: menu **Slot Game > Build Scene and Assets**.
3. Open `Main.unity` and press Play.
4. Run the tests: Window > General > Test Runner > EditMode.

## 8. WebGL build and running it
Build: menu **Slot Game > Build WebGL** (or `Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SlotGame.Editor.BuildScript.BuildWebGL`). Output: `Build/WebGL/`.
Run: browsers block WebGL from `file://`, so serve the folder: `cd Build/WebGL && python3 -m http.server 8000` then open http://localhost:8000. Compression is disabled so any static host works. A GitHub Actions workflow (`.github/workflows/webgl-build.yml`) can build and publish to GitHub Pages once Unity license secrets are added.

## 9. Bonus features
Wild symbol (original art in the supplied palette, since none was provided), per-Wild win multiplier, small and big win celebrations, auto-spin with limited spins, paytable, reset, mute, keyboard shortcuts, lever interaction.

## 10. Thought process
Outcome-first design makes "what you see is what was generated" true by construction: `SlotRNG` picks the three payline symbols, then each reel is pinned to land on its target. Reel motion uses a virtual infinite strip; the stop is an ease-out with an integer end position, so alignment is exact at any frame rate (checked in a simulation). Payouts were tuned by enumerating all 125 combinations to land near 95% RTP instead of guessing.

## 11. Assets and credits
Cabinet, lever, reels, symbols, HUD panel, buttons and popup frame are the supplied official assets (renamed, content unchanged; blank gold buttons are derived from the supplied YES/NO buttons with the label removed). Wild symbol, glow/coin/sparkle sprites and all sound effects are original and generated for this project. Font: DejaVu Sans Condensed Bold (free licence, `Assets/Fonts/DejaVu-LICENSE.txt`).

## 12. Known limitations
- Not yet compiled/played in Unity, and no WebGL build is committed (see status above).
- Scene is generated by an editor script rather than hand-authored, so it needs that script run once on a fresh clone.
- Only 4 symbols were supplied; the Wild is the only additional symbol. No dedicated "Bonus/Scatter" symbol.
- Single payline (middle row). Portrait phones are letterboxed rather than re-laid-out. Keyboard shortcuts need the legacy Input Manager.
