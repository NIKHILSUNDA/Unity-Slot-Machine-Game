using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotGame.Editor
{
    /// <summary>
    /// One-click / command-line WebGL build.
    ///   Menu:        Slot Game > Build WebGL
    ///   Batch mode:  Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SlotGame.Editor.BuildScript.BuildWebGL
    /// Output goes to Build/WebGL (or the folder passed with -customBuildPath, which GameCI uses).
    /// </summary>
    public static class BuildScript
    {
        private const string DefaultOutput = "Build/WebGL";

        /// <summary>
        /// Batch entry point that only generates the scene, prefab and settings assets (so Unity also writes their .meta files).
        /// Used by CI before the WebGL build:  -executeMethod SlotGame.Editor.BuildScript.GenerateProject
        /// </summary>
        public static void GenerateProject()
        {
            AssetDatabase.Refresh();
            if (!File.Exists(SlotGameBuilder.ScenePath)) SlotGameBuilder.BuildAll();
            else Debug.Log("[SlotGame] Main.unity already exists; skipping generation.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (!File.Exists(SlotGameBuilder.ScenePath))
            {
                Debug.LogError("[SlotGame] Scene generation did not produce " + SlotGameBuilder.ScenePath);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        [MenuItem("Slot Game/Build WebGL")]
        public static void BuildWebGL()
        {
            AssetDatabase.Refresh();
            if (!File.Exists(SlotGameBuilder.ScenePath)) SlotGameBuilder.BuildAll(); // fresh clone / CI: generate the scene first
            AssetDatabase.SaveAssets();

            string output = GetArg("-customBuildPath") ?? DefaultOutput;
            Directory.CreateDirectory(output);
            ConfigurePlayerSettings();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SlotGameBuilder.ScenePath },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[SlotGame] WebGL build failed: {report.summary.result}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            MakeCanvasFillWindow(Path.Combine(output, "index.html"));
            Debug.Log($"[SlotGame] WebGL build complete: {output} ({report.summary.totalSize / 1024 / 1024} MB)");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Nikhil Sunda";
            PlayerSettings.productName = "Jackpot Slot Machine";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            // Compression disabled so the build runs from any static host (GitHub Pages, python -m http.server...)
            // without special Content-Encoding headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.Medium);
            // Switching target triggers a domain reload that would abort this method, so only do it when needed
            // (CI passes -buildTarget WebGL, so it is already active there).
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        }

        /// <summary>
        /// The default Unity template shows a fixed-size canvas. Inject a style block so it fills the browser window;
        /// Unity then matches the render resolution to the canvas size.
        /// </summary>
        private static void MakeCanvasFillWindow(string indexPath)
        {
            if (!File.Exists(indexPath)) return;
            const string marker = "/* slotgame-fullscreen */";
            string html = File.ReadAllText(indexPath);
            if (html.Contains(marker)) return;

            string style = "<style>" + marker +
                "html,body{margin:0;height:100%;background:#0a0420;overflow:hidden}" +
                "#unity-container{position:fixed!important;left:0!important;top:0!important;width:100%!important;height:100%!important;transform:none!important}" +
                "#unity-canvas{width:100%!important;height:100%!important;background:#0a0420!important}" +
                "#unity-footer{display:none!important}" +
                "</style>";
            File.WriteAllText(indexPath, html.Replace("</head>", style + "</head>"));
        }

        private static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
