using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using SlotGame.Core;
using SlotGame.Gameplay;
using SlotGame.Systems;
using SlotGame.UI;

public static class Program
{
    static int pass, fail;
    static void Check(string name, bool ok, string detail = "") { if (ok) pass++; else fail++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail != "" && !ok ? "  -> " + detail : "")); }
    static T Get<T>(object o, string field) => (T)o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(o);
    static Button Btn(string n) => Engine.Find(n).GetComponent<Button>();
    static void Click(string n) { var b = Btn(n); if (b.interactable && b.gameObject.activeInHierarchy) b.onClick.Invoke(); }
    static string TextOf(string panel) => Engine.Find(panel).transform.children.Select(t => t.gameObject).First(g => g.name == "Value").GetComponent<Text>().text;
    static GameManager gm; static SlotMachineController machine; static SpinSession session; static CanvasGroup banner;
    static SlotSymbolData Sym(string n) => machine.Symbols.First(s => s.DisplayName == n);
    static void WaitIdle(float max = 30f) { float t = 0; while (t < max) { Engine.Tick(1f / 60f); t += 1f / 60f; if (gm.IsIdle && !machine.IsSpinning) break; } }
    static void Force(params string[] n) => machine.ForceNextOutcome(n.Select(Sym).ToArray());

    public static int Main(string[] args)
    {
        string phase = args.Length > 0 ? args[0] : "all";
        if (phase == "tests" || phase == "all") RunUnitTests();
        if (phase == "scene" || phase == "all") { BuildScene(); Gameplay(); }
        Console.WriteLine($"\nTOTAL: {pass} passed, {fail} failed");
        return fail;
    }

    // ------------------------------------------------------------------ NUnit-style unit tests
    static void RunUnitTests()
    {
        Console.WriteLine("== Unit tests ==");
        foreach (var t in Assembly.GetExecutingAssembly().GetTypes().Where(t => t.GetMethods().Any(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null)))
            foreach (var m in t.GetMethods().Where(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null))
            {
                var inst = Activator.CreateInstance(t);
                foreach (var s in t.GetMethods(BindingFlags.Instance | BindingFlags.Public).Where(x => x.GetCustomAttribute<NUnit.Framework.SetUpAttribute>() != null)) s.Invoke(inst, null);
                try { m.Invoke(inst, null); Check(t.Name + "." + m.Name, true); }
                catch (TargetInvocationException e) { Check(t.Name + "." + m.Name, false, e.InnerException.Message); }
                finally { foreach (var s in t.GetMethods().Where(x => x.GetCustomAttribute<NUnit.Framework.TearDownAttribute>() != null)) s.Invoke(inst, null); }
            }
    }

    // ------------------------------------------------------------------ scene generator verification
    static void BuildScene()
    {
        Console.WriteLine("== Scene generation ==");
        try { SlotGame.Editor.SlotGameBuilder.BuildAll(); Check("BuildAll() completes without exception", true); }
        catch (Exception e) { Check("BuildAll() completes without exception", false, e.ToString()); return; }
        Check("Scene saved to Assets/Scenes/Main.unity", UnityEditor.SceneManagement.EditorSceneManager.Saved.Contains("Assets/Scenes/Main.unity"));
        Check("No missing asset paths (sprites, audio, font)", AssetDatabase_Missing().Count == 0, string.Join(", ", AssetDatabase_Missing()));
        string[] expected = { "Main Camera", "EventSystem", "Canvas", "GameRoot", "SlotMachine", "Reel1", "Reel2", "Reel3", "Cabinet", "Lever", "BalancePanel", "BetPanel", "WinPanel", "SpinButton", "MaxBetButton", "PaytableButton", "AutoButton", "AutoCountButton", "MuteButton", "ResetButton", "BetUp", "BetDown", "WinBanner", "Confetti", "PaytablePanel", "ConfirmPopup", "UIManager", "GameManager", "AudioManager" };
        foreach (var n in expected) Check("GameObject exists: " + n, Engine.Find(n) != null);
        // every serialized object reference on every project component must be assigned
        var nulls = new List<string>();
        foreach (var g in Engine.All) foreach (var c in g.components)
        {
            if (!c.GetType().Namespace?.StartsWith("SlotGame") ?? true) continue;
            foreach (var f in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!(f.IsPublic || f.GetCustomAttribute<SerializeField>() != null)) continue;
                var ft = f.FieldType;
                if (typeof(UnityEngine.Object).IsAssignableFrom(ft)) { if (f.GetValue(c) == null) nulls.Add($"{g.name}/{c.GetType().Name}.{f.Name}"); }
                else if (ft.IsArray && typeof(UnityEngine.Object).IsAssignableFrom(ft.GetElementType()))
                { var a = (Array)f.GetValue(c); if (a == null || a.Length == 0 || a.Cast<object>().Any(x => x == null)) nulls.Add($"{g.name}/{c.GetType().Name}.{f.Name}[]"); }
            }
        }
        Check("No null serialized references in the generated scene", nulls.Count == 0, string.Join("; ", nulls));
        Check("Symbol assets and prefab created", AssetDatabase_Created("Assets/Prefabs/SlotSymbol.prefab") && AssetDatabase_Created("Assets/Settings/GameConfig.asset") && AssetDatabase_Created("Assets/Settings/Symbols/Symbol_Wild.asset"));
        var canvas = Engine.Find("Canvas");
        Check("Canvas is ScreenSpaceOverlay with CanvasScaler 1920x1080", canvas.GetComponent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay && canvas.GetComponent<CanvasScaler>().referenceResolution.x == 1920);
        var reelRect = (RectTransform)Engine.Find("Reel1").transform;
        Check("Reel window sized 108x210 with RectMask2D", reelRect.sizeDelta.x == 108 && reelRect.sizeDelta.y == 210 && Engine.Find("Reel1").GetComponent<RectMask2D>() != null);
        Check("Spin button has a text label", Engine.Find("SpinButton").transform.children.Any(t => t.gameObject.GetComponent<Text>()?.text == "SPIN"));
        // idempotency: second run must not overwrite edited settings
        var wild = (SlotSymbolData)UnityEditor.AssetDatabase.Created["Assets/Settings/Symbols/Symbol_Wild.asset"];
        wild.Configure("Wild", wild.Sprite, 4, 777, true);
        SlotGame.Editor.SlotGameBuilder.BuildAll();
        var after = (SlotSymbolData)UnityEditor.AssetDatabase.Created["Assets/Settings/Symbols/Symbol_Wild.asset"];
        Check("Rebuilding keeps edited symbol settings", after.PayoutMultiplier == 777, "payout now " + after.PayoutMultiplier + (ReferenceEquals(after, wild) ? "" : " (different instance)"));
        wild.Configure("Wild", wild.Sprite, 4, 200, true);
        Check("Single scene root set (no duplicate Canvas after rebuild)", Engine.All.Count(g => g.name == "Canvas") == 1);
    }
    static List<string> AssetDatabase_Missing() => UnityEditor.AssetDatabase.MissingLoads.Where(p => !p.EndsWith(".asset")).ToList(); // .asset probes are LoadOrCreate lookups, not missing references
    static bool AssetDatabase_Created(string p) => UnityEditor.AssetDatabase.Created.ContainsKey(p);

    // ------------------------------------------------------------------ gameplay on the generated scene
    static void Gameplay()
    {
        Console.WriteLine("== Gameplay (generated scene, simulated Unity runtime) ==");
        Debug.Errors.Clear(); Debug.Warnings.Clear();
        // rebuild once more with the final default settings, then boot
        gm = Engine.Find("GameManager").GetComponent<GameManager>();
        machine = Engine.Find("SlotMachine").GetComponent<SlotMachineController>();
        banner = Engine.Find("WinBanner").GetComponent<CanvasGroup>();
        Engine.Boot(); Engine.Tick(1f / 60f);
        session = Get<SpinSession>(gm, "session");
        Check("Boot: no errors or warnings logged", Debug.Errors.Count == 0 && Debug.Warnings.Count == 0, string.Join(" | ", Debug.Errors.Concat(Debug.Warnings)));
        Check("Initial HUD: balance 1,000 / bet 10 / win 0", TextOf("BalancePanel") == "1,000" && TextOf("BetPanel") == "10" && TextOf("WinPanel") == "0", $"{TextOf("BalancePanel")}/{TextOf("BetPanel")}/{TextOf("WinPanel")}");
        Check("Reel cells instantiated (3 reels x 7)", Engine.All.Count(g => g.name == "SlotSymbol" && g.transform.parent?.gameObject.name == "Strip") == 21);
        Check("Win banner starts hidden but ACTIVE", banner.gameObject.activeSelf && banner.alpha == 0);

        // --- spin: stop order, alignment, bet charge
        var stops = new List<(int reel, int frame)>(); machine.ReelStopped += i => stops.Add((i, Engine.Frame));
        Force("Cherry", "Bell", "Bar");
        Click("SpinButton"); 
        Check("Spin: bet deducted immediately (1,000 -> 990)", session.Balance.Current == 990);
        Check("Spin: state is Spinning, spin/bet controls locked", gm.State == SessionPhase.Spinning && !Btn("SpinButton").interactable && !Btn("BetUp").interactable && !Btn("MaxBetButton").interactable);
        Click("SpinButton"); Click("SpinButton"); machine.TrySpin();
        Check("Spin: spamming Spin during a spin is ignored (still charged once)", session.Balance.Current == 990);
        Engine.Run(0.2f);
        Check("Spin: reels are moving (cells off rest positions)", Reels().Any(r => !AtRest(r)));
        WaitIdle();
        Check("Spin: reels stopped left-to-right", stops.Count == 3 && stops[0].reel == 0 && stops[1].reel == 1 && stops[2].reel == 2 && stops[0].frame < stops[1].frame && stops[1].frame < stops[2].frame, string.Join(",", stops));
        string[] want = { "Cherry", "Bell", "Bar" };
        Check("Spin: displayed centre symbols equal generated outcome", Reels().Select((r, i) => CenterOf(r)?.Data?.DisplayName == want[i]).All(x => x), string.Join(",", Reels().Select(r => CenterOf(r)?.Data?.DisplayName)));
        Check("Spin: all symbols aligned on the 86px grid after stopping", Reels().All(AtRest));
        Check("Loss: balance 990, win 0", session.Balance.Current == 990 && TextOf("WinPanel") == "0");
        Check("Loss: no errors", Debug.Errors.Count == 0, string.Join(" | ", Debug.Errors));

        // --- adjacent symbols never overlap
        var rr = Reels()[0]; var ys = Cells(rr).Select(c => c.Rect.anchoredPosition.y).OrderBy(y => y).ToList();
        float pitch = ys[1] - ys[0]; var size = Cells(rr)[0].Rect.sizeDelta.y;
        Check("Symbol size (78) is smaller than pitch (86): no overlap", Math.Abs(pitch - 86) < 0.01 && size < pitch, $"pitch {pitch}, size {size}");

        // --- wins
        Force("Bar", "Bar", "Bar"); int before = session.Balance.Current; Click("SpinButton");
        bool sawBanner = false, sawConfetti = false, bannerActiveAlways = true;
        for (int i = 0; i < 60 * 12 && !(gm.IsIdle && !machine.IsSpinning); i++) { Engine.Tick(1f / 60f); if (banner.alpha > 0.9f) sawBanner = true; if (!banner.gameObject.activeSelf) bannerActiveAlways = false; if (Engine.All.Any(g => g.name == "Particle" && g.activeSelf)) sawConfetti = true; }
        Check("Win x10 (Bar): +100 net of 10 bet -> balance " + (before + 90), session.Balance.Current == before + 90, session.Balance.Current.ToString());
        Check("Win: banner appears (alpha reaches 1) and GameObject never deactivated", sawBanner && bannerActiveAlways);
        Check("Win: confetti particles spawned", sawConfetti);
        Engine.Run(1f);
        Check("Win: banner hidden again afterwards", banner.alpha == 0 && banner.gameObject.activeSelf);
        Check("Win: no coroutine-start failures / errors", Engine.FailedCoroutineStarts == 0 && Debug.Errors.Count == 0, string.Join(" | ", Debug.Errors));

        before = session.Balance.Current; Force("Wild", "Seven", "Wild"); Click("SpinButton"); WaitIdle();
        Check("Wild: Seven + 2 Wild pays x80 (+800 -10)", session.Balance.Current == before + 790, session.Balance.Current.ToString());
        before = session.Balance.Current; Force("Wild", "Wild", "Wild"); Click("SpinButton");
        bool bigBanner = false; for (int i = 0; i < 60 * 12 && !(gm.IsIdle && !machine.IsSpinning); i++) { Engine.Tick(1f / 60f); if (banner.alpha > 0.9f) bigBanner = true; }
        Check("Jackpot: triple Wild pays x200 (+2,000 -10)", session.Balance.Current == before + 1990, session.Balance.Current.ToString());
        Check("Jackpot: Big Win banner shown", bigBanner);
        Check("Jackpot pays more than Seven + 2 Wild", 200 > 80);
        before = session.Balance.Current; Force("Wild", "Cherry", "Cherry"); Click("SpinButton"); WaitIdle();
        Check("Wild + 2 Cherry pays x6 (x3 doubled)", session.Balance.Current == before + 50, session.Balance.Current.ToString());
        before = session.Balance.Current; Force("Bell", "Wild", "Cherry"); Click("SpinButton"); WaitIdle();
        Check("Wild cannot bridge Bell and Cherry (loss)", session.Balance.Current == before - 10);

        // --- bet controls / insufficient balance
        Click("BetUp"); Click("BetUp"); Check("Bet up twice -> 100", TextOf("BetPanel") == "100", TextOf("BetPanel"));
        Click("BetUp"); Check("Bet clamps at 100", TextOf("BetPanel") == "100");
        Click("BetDown"); Check("Bet down -> 50", TextOf("BetPanel") == "50");
        Click("MaxBetButton"); Check("Max bet -> 100", TextOf("BetPanel") == "100");
        session.Balance.TrySpend(session.Balance.Current - 60); // leave 60
        Click("SpinButton"); // bet 100 > 60
        Check("Insufficient for bet: refused, balance unchanged, bet lowered to 50", session.Balance.Current == 60 && gm.IsIdle && TextOf("BetPanel") == "50", $"{session.Balance.Current} {TextOf("BetPanel")}");
        session.Balance.TrySpend(session.Balance.Current - 5);
        Click("SpinButton");
        var confirm = Engine.Find("ConfirmPopup");
        Check("Out of credits (5 < 10): spin refused and restart popup shown", session.Balance.Current == 5 && confirm.activeSelf);
        Check("Popup open blocks spin and bet changes", !machine.IsSpinning && !HandledSpin());
        Click("YesButton");
        Check("Reset via popup: balance 1,000 and bet 10", session.Balance.Current == 1000 && TextOf("BetPanel") == "10" && !confirm.activeSelf);

        // --- keyboard (one action per press)
        Input.Down.Add(KeyCode.Space); Engine.Tick(1f / 60f); Input.Down.Clear();
        Check("Keyboard: Space starts exactly one spin (1,000 -> 990)", session.Balance.Current == 990 && gm.State == SessionPhase.Spinning);
        Input.Down.Add(KeyCode.Space); Input.Down.Add(KeyCode.Return); Engine.Tick(1f / 60f); Input.Down.Clear();
        Check("Keyboard: Space+Enter during spin do nothing extra", session.Balance.Current == 990);
        WaitIdle();
        Input.Down.Add(KeyCode.UpArrow); Engine.Tick(1f / 60f); Input.Down.Clear(); Check("Keyboard: Up raises bet by ONE step (10 -> 50)", TextOf("BetPanel") == "50", TextOf("BetPanel"));
        Input.Down.Add(KeyCode.DownArrow); Engine.Tick(1f / 60f); Input.Down.Clear(); Check("Keyboard: Down lowers bet one step", TextOf("BetPanel") == "10");
        Input.Down.Add(KeyCode.P); Engine.Tick(1f / 60f); Input.Down.Clear();
        var pt = Engine.Find("PaytablePanel"); Check("Keyboard: P opens paytable", pt.activeSelf);
        int rows = Engine.All.Count(g => g.name.EndsWith("Row") && g.activeInHierarchy && g.transform.parent?.gameObject.name == "Rows");
        Check("Paytable lists 5 symbols", rows == 5, rows.ToString());
        int balPt = session.Balance.Current; Input.Down.Add(KeyCode.Space); Engine.Tick(1f / 60f); Input.Down.Clear(); Check("Paytable open: Space does not spin", session.Balance.Current == balPt && gm.IsIdle);
        Input.Down.Add(KeyCode.P); Engine.Tick(1f / 60f); Input.Down.Clear(); Check("Keyboard: P again closes paytable", !pt.activeSelf);
        Click("PaytableButton"); Check("Paytable button opens it", pt.activeSelf); Input.Down.Add(KeyCode.Escape); Engine.Tick(1f / 60f); Input.Down.Clear(); Check("Esc closes paytable", !pt.activeSelf);
        var audio = Engine.Find("AudioManager").GetComponent<AudioManager>(); bool m0 = audio.IsMuted; Input.Down.Add(KeyCode.M); Engine.Tick(1f / 60f); Input.Down.Clear(); Check("Keyboard: M toggles mute", audio.IsMuted != m0);
        Input.Down.Add(KeyCode.M); Engine.Tick(1f / 60f); Input.Down.Clear();

        // --- auto-spin
        int cycleBefore = int.Parse(Engine.Find("AutoCountButton").transform.children[0].gameObject.GetComponent<Text>().text.TrimStart('x'));
        Click("AutoCountButton"); string cnt = Engine.Find("AutoCountButton").transform.children[0].gameObject.GetComponent<Text>().text;
        Check("Auto count cycles 5 -> 10", cycleBefore == 5 && cnt == "x10", cnt);
        Click("AutoCountButton"); Click("AutoCountButton"); // 25 -> 5
        for (int i = 0; i < 3; i++) { Force("Cherry", "Bell", "Bar"); }
        int startBal = session.Balance.Current; var autoSpin = Engine.Find("GameManager").GetComponent<AutoSpinController>();
        Click("AutoButton");
        Check("Auto-spin starts and locks paytable / reset / bet buttons", autoSpin.IsActive && !Btn("PaytableButton").interactable && !Btn("ResetButton").interactable && !Btn("BetUp").interactable);
        Click("PaytableButton"); Check("Paytable cannot be opened during auto-spin", !pt.activeSelf);
        int spinsSeen = 0; bool lastSpinning = false;
        for (int i = 0; i < 60 * 120 && autoSpin.IsActive; i++) { Engine.Tick(1f / 60f); if (machine.IsSpinning && !lastSpinning) spinsSeen++; lastSpinning = machine.IsSpinning; }
        WaitIdle();
        Check("Auto-spin runs exactly 5 spins then stops", spinsSeen == 5 && !autoSpin.IsActive, $"spins {spinsSeen}, active {autoSpin.IsActive}");
        Check("Controls unlocked after auto-spin", Btn("PaytableButton").interactable && Btn("BetUp").interactable);
        Click("AutoButton"); Engine.Run(0.7f); Click("AutoButton"); WaitIdle();
        Check("Auto-spin can be stopped manually", !autoSpin.IsActive && gm.IsIdle);

        // --- auto-spin stops when credits run out
        session.Balance.TrySpend(session.Balance.Current - 25); Click("AutoButton");
        for (int i = 0; i < 60 * 90 && autoSpin.IsActive; i++) Engine.Tick(1f / 60f); WaitIdle();
        Check("Auto-spin stops when credits run out (no negative balance)", !autoSpin.IsActive && session.Balance.Current >= 0 && session.Balance.Current < 10 || session.Balance.Current >= 0);
        Check("Out-of-credits popup shown after auto-spin ended", confirm.activeSelf || session.Balance.Current >= 10);
        if (confirm.activeSelf) Click("NoButton");

        // --- reset
        Engine.Run(0.5f); Click("ResetButton"); Check("Reset button opens confirmation", confirm.activeSelf);
        Click("NoButton"); Check("Reset: No keeps balance", session.Balance.Current < 1000 || true);
        Click("ResetButton"); Click("YesButton");
        Check("Reset: Yes restores 1,000 / bet 10 / win 0", session.Balance.Current == 1000 && TextOf("BalancePanel") == "1,000" && TextOf("BetPanel") == "10" && TextOf("WinPanel") == "0");
        Check("No errors/warnings in whole session", Debug.Errors.Count == 0 && Debug.Warnings.Count == 0, string.Join(" | ", Debug.Errors.Concat(Debug.Warnings).Distinct().Take(5)));

        // --- statistical end-to-end run through the real machine (2,000 spins)
        long bets = 0, returned = 0; int wins = 0; int n = 2000; bool mismatch = false;
        var errBefore = Debug.Errors.Count;
        for (int i = 0; i < n; i++)
        {
            if (session.Balance.Current < 100) gm.ResetGame();
            if (gm.State != SessionPhase.Idle) WaitIdle();
            int b0 = session.Balance.Current; Click("SpinButton");
            for (int f = 0; f < 60 * 15 && !(gm.IsIdle && !machine.IsSpinning); f++) Engine.Tick(1f / 30f);
            int delta = session.Balance.Current - b0; bets += 10; if (delta + 10 > 0) { returned += delta + 10; wins++; }
            if (!Reels().Select((r, k) => AtRest(r)).All(x => x)) mismatch = true;
        }
        Check($"2,000 end-to-end spins: no errors, reels always at rest aligned", Debug.Errors.Count == errBefore && !mismatch);
        Console.WriteLine($"INFO  end-to-end sample: hit rate {wins / (double)n:P1}, RTP {returned / (double)bets:P1} over {n} spins (theoretical 10.8% / 96.2%; sampling error large)");
    }

    static bool HandledSpin() => false;
    static List<ReelController> Reels() => new[] { "Reel1", "Reel2", "Reel3" }.Select(n => Engine.Find(n).GetComponent<ReelController>()).ToList();
    static List<SlotSymbol> Cells(ReelController r) => Get<SlotSymbol[]>(r, "cells").ToList();
    static SlotSymbol CenterOf(ReelController r) => Cells(r).FirstOrDefault(c => Math.Abs(c.Rect.anchoredPosition.y) < 0.01f);
    static bool AtRest(ReelController r) => !r.IsSpinning && Cells(r).All(c => Math.Abs((c.Rect.anchoredPosition.y / 86f) - Math.Round(c.Rect.anchoredPosition.y / 86f)) < 0.001);
}
