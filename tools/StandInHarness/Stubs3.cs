using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnityEngine
{
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum BuildTarget { WebGL }
    public enum BuildTargetGroup { WebGL }
}

namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string s) { } }
    public class InitializeOnLoadAttribute : Attribute { }
    public enum ImportAssetOptions { Default, ForceUpdate }
    public enum TextureImporterType { Default, Sprite }
    public enum SpriteImportMode { Single }
    public enum TextureImporterCompression { Uncompressed }
    public class AssetImporter { }
    public class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType; public SpriteImportMode spriteImportMode; public float spritePixelsPerUnit; public bool mipmapEnabled, alphaIsTransparency;
        public int maxTextureSize; public TextureImporterCompression textureCompression; public TextureWrapMode wrapMode; public FilterMode filterMode;
    }
    public class AssetPostprocessor { public string assetPath = ""; public AssetImporter assetImporter; }
    public static class EditorApplication
    {
        public static Action delayCall; public static bool isPlayingOrWillChangePlaymode, isCompiling, isUpdating;
        public static void Exit(int c) { }
    }
    public static class SessionState { static Dictionary<string, bool> d = new(); public static bool GetBool(string k, bool def) => d.TryGetValue(k, out var v) ? v : def; public static void SetBool(string k, bool v) { d[k] = v; } }
    public static class EditorUtility
    {
        public static bool DialogReturns = true; public static int DialogCalls;
        public static void SetDirty(Object o) { }
        public static bool DisplayDialog(string t, string m, string ok, string cancel) { DialogCalls++; return DialogReturns; }
    }

    public static class AssetDatabase
    {
        public static readonly string Root = (Environment.GetEnvironmentVariable("SLOT_PROJECT_ROOT") ?? Path.GetFullPath("../..")).TrimEnd('/') + "/";
        public static Dictionary<string, Object> Created = new();
        public static HashSet<string> VirtualFolders = new();
        public static List<string> MissingLoads = new();
        static Dictionary<string, Object> cache = new();
        public static bool IsValidFolder(string p) => Directory.Exists(Root + p) || VirtualFolders.Contains(p);
        public static string CreateFolder(string parent, string name)
        {
            if (!IsValidFolder(parent)) throw new Exception($"CreateFolder: parent '{parent}' is not a valid folder");
            VirtualFolders.Add(parent + "/" + name); return parent + "/" + name;
        }
        public static T LoadAssetAtPath<T>(string path) where T : Object
        {
            if (Created.TryGetValue(path, out var o)) return o as T;
            if (typeof(T) == typeof(GameObject)) return null;
            if (!File.Exists(Root + path)) { MissingLoads.Add(path); return null; }
            if (cache.TryGetValue(path, out var c)) return c as T;
            Object made = typeof(T) == typeof(Sprite) ? new Sprite { Path = path, name = System.IO.Path.GetFileNameWithoutExtension(path) }
                : typeof(T) == typeof(AudioClip) ? new AudioClip { Path = path, name = System.IO.Path.GetFileNameWithoutExtension(path) }
                : typeof(T) == typeof(Font) ? new Font { name = path } : null;
            if (made == null) return null;
            cache[path] = made; return (T)made;
        }
        public static void CreateAsset(Object o, string path)
        {
            string dir = path.Substring(0, path.LastIndexOf('/'));
            if (!IsValidFolder(dir)) throw new Exception($"CreateAsset: parent directory '{dir}' does not exist (Unity would fail here)");
            Created[path] = o;
        }
        public static string[] FindAssets(string filter, string[] folders) =>
            folders.SelectMany(f => Directory.Exists(Root + f) ? Directory.GetFiles(Root + f, "*.png", SearchOption.AllDirectories) : new string[0]).Select(p => p.Substring(Root.Length)).ToArray();
        public static string GUIDToAssetPath(string g) => g;
        public static void ImportAsset(string p, ImportAssetOptions o) { }
        public static void SaveAssets() { }
        public static void Refresh() { }
    }

    public class SerializedProperty
    {
        internal Func<object> Get; internal Action<object> Set; internal Type Type; internal string Name;
        public Object objectReferenceValue
        {
            get => Get() as Object;
            set
            {
                if (value != null && !Type.IsAssignableFrom(value.GetType())) throw new InvalidOperationException($"'{Name}' expects {Type.Name} but got {value.GetType().Name}");
                Set(value);
            }
        }
        public float floatValue { get => (float)Get(); set => Set(value); }
        public int arraySize
        {
            get => ((System.Collections.IList)Get()).Count;
            set { var elem = Type.IsArray ? Type.GetElementType() : Type.GetGenericArguments()[0]; var a = Array.CreateInstance(elem, value); var old = (Array)Get(); if (old != null) Array.Copy(old, a, Math.Min(old.Length, value)); Set(a); }
        }
        public SerializedProperty GetArrayElementAtIndex(int i)
        {
            var arr = (Array)Get(); var elem = arr.GetType().GetElementType();
            return new SerializedProperty { Name = Name + "[" + i + "]", Type = elem, Get = () => arr.GetValue(i), Set = v => arr.SetValue(v, i) };
        }
    }
    public class SerializedObject
    {
        readonly Object target; public SerializedObject(Object t) { target = t; }
        public Object targetObject => target;
        public SerializedProperty FindProperty(string name)
        {
            for (var t = target.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f == null) continue;
                bool serialized = f.IsPublic || f.GetCustomAttribute<SerializeField>() != null;
                if (!serialized) return null; // Unity would not expose a non-serialized field
                return new SerializedProperty { Name = name, Type = f.FieldType, Get = () => f.GetValue(target), Set = v => f.SetValue(target, v) };
            }
            return null;
        }
        public void ApplyModifiedPropertiesWithoutUndo() { }
    }
    public static class PrefabUtility
    {
        public static GameObject SaveAsPrefabAsset(GameObject go, string path)
        {
            if (!AssetDatabase.IsValidFolder(path.Substring(0, path.LastIndexOf('/')))) throw new Exception("Prefab folder missing: " + path);
            var clone = (GameObject)Engine.Clone(go, null);
            foreach (var g in Engine.All.ToList()) { for (var t = g.transform; t != null; t = t.parent) if (t.gameObject == clone) { Engine.All.Remove(g); break; } }
            AssetDatabase.Created[path] = clone; return clone;
        }
    }
}
namespace UnityEditor.SceneManagement
{
    using UnityEngine; using System.Collections.Generic;
    public enum NewSceneSetup { EmptyScene } public enum NewSceneMode { Single }
    public struct Scene { public string path; }
    public static class EditorSceneManager
    {
        public static List<string> Saved = new();
        public static Scene NewScene(NewSceneSetup s, NewSceneMode m) { Engine.All.Clear(); return new Scene(); }
        public static bool SaveScene(Scene s, string path) { Saved.Add(path); return true; }
        public static Scene OpenScene(string p) => new Scene { path = p };
    }
}
namespace UnityEditor
{
    using UnityEngine;
    public class EditorBuildSettingsScene { public string path; public bool enabled; public EditorBuildSettingsScene(string p, bool e) { path = p; enabled = e; } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget = BuildTarget.WebGL; public static bool SwitchActiveBuildTarget(BuildTargetGroup g, BuildTarget t) => true; }
    public enum WebGLCompressionFormat { Gzip, Brotli, Disabled }
    public enum WebGLExceptionSupport { None, ExplicitlyThrownExceptionsOnly, FullWithoutStacktrace, FullWithStacktrace }
    public enum ManagedStrippingLevel { Disabled, Low, Medium, High }
    public static class PlayerSettings
    {
        public static string companyName, productName; public static int defaultWebScreenWidth, defaultWebScreenHeight; public static bool runInBackground;
        public static void SetManagedStrippingLevel(BuildTargetGroup g, ManagedStrippingLevel l) { }
        public static class WebGL { public static WebGLCompressionFormat compressionFormat; public static bool decompressionFallback, dataCaching; public static WebGLExceptionSupport exceptionSupport; }
    }
}
namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Succeeded, Failed }
    public class BuildSummary { public BuildResult result; public ulong totalSize; }
    public class BuildReport { public BuildSummary summary = new(); }
}
namespace UnityEditor
{
    using UnityEditor.Build.Reporting;
    [Flags] public enum BuildOptions { None = 0 }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildOptions options; }
    public static class BuildPipeline { public static BuildReport BuildPlayer(BuildPlayerOptions o) => new BuildReport(); }
}
