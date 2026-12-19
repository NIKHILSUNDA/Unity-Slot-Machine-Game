// Hand-written stand-ins for the parts of the Unity API the project uses. They reproduce the semantics that matter for
// verification (inactive-object coroutine failure, activation order, serialized-field lookup), NOT Unity rendering.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    // ---- attributes ----
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class MinAttribute : Attribute { public MinAttribute(float f) { } }
    [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.All)] public class ExecuteAlways : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }

    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public enum CameraClearFlags { Skybox, Color, SolidColor, Depth, Nothing }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum KeyCode { Space, Return, KeypadEnter, UpArrow, DownArrow, LeftArrow, RightArrow, M, P, Escape }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 down => new Vector2(0, -1);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public override string ToString() => $"({x},{y})";
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t); }
    }
    public struct Quaternion { public static Quaternion Euler(float x, float y, float z) => default; }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
    }
    public static class Mathf
    {
        public const float PI = 3.14159265f; public const float Deg2Rad = PI / 180f;
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Max(float a, float b) => a > b ? a : b; public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Abs(float a) => Math.Abs(a); public static int Abs(int a) => Math.Abs(a);
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static int RoundToInt(float f) => (int)Math.Round(f, MidpointRounding.ToEven);
    }
    public static class Time { public static float deltaTime = 1f / 60f; public static float unscaledDeltaTime = 1f / 60f; }
    public static class Random
    {
        static System.Random r = new System.Random();
        public static void InitState(int s) { r = new System.Random(s); }
        public static int Range(int a, int b) => r.Next(a, b);
        public static float Range(float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
    public static class Debug
    {
        public static List<string> Errors = new(), Warnings = new(), Logs = new();
        public static void Log(object o) { Logs.Add(o?.ToString()); }
        public static void LogWarning(object o) { Warnings.Add(o?.ToString()); }
        public static void LogWarning(object o, Object c) { Warnings.Add(o?.ToString()); }
        public static void LogError(object o) { Errors.Add(o?.ToString()); }
        public static void LogError(object o, Object c) { Errors.Add(o?.ToString()); }
    }
    public static class Application { public static bool isPlaying = true; public static bool isBatchMode = false; }
    public static class PlayerPrefs
    {
        static Dictionary<string, int> d = new();
        public static int GetInt(string k, int def) => d.TryGetValue(k, out var v) ? v : def;
        public static void SetInt(string k, int v) { d[k] = v; }
        public static void Save() { }
    }
    public static class Input
    {
        public static HashSet<KeyCode> Down = new();
        public static bool GetKeyDown(KeyCode k) => Down.Contains(k);
    }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public float Seconds; public WaitForSeconds(float s) { Seconds = s; } }
    public sealed class Coroutine : YieldInstruction { internal Engine.Routine R; }

    public class Object
    {
        public string name = "";
        public static List<GameObject> AllRoots = new();
        public static T Instantiate<T>(T original, Transform parent) where T : Object => (T)Engine.Clone(original, parent);
        public static void Destroy(Object o) { Engine.DestroyObj(o); }
        public static void DestroyImmediate(Object o) { Engine.DestroyObj(o); }
        public static T FindObjectOfType<T>() where T : Object => Engine.FindAll<T>().FirstOrDefault();
        public bool destroyed;
    }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject => Activator.CreateInstance<T>(); }
    public class Sprite : Object { public string Path; }
    public class Texture2D : Object { }
    public class AudioClip : Object { public string Path; }
    public class Font : Object { }
    public static class Resources { public static T GetBuiltinResource<T>(string n) where T : Object, new() => new T { name = n }; }
    public class AudioListener : Behaviour { }
    public class Camera : Behaviour { public CameraClearFlags clearFlags; public Color backgroundColor; public bool orthographic; }
    public class AudioSource : Behaviour
    {
        public bool playOnAwake, loop, mute, isPlaying; public float volume = 1; public AudioClip clip;
        public List<string> Played = new();
        public void Play() { isPlaying = true; Played.Add("loop:" + clip?.name); }
        public void Stop() { isPlaying = false; }
        public void PlayOneShot(AudioClip c, float v) { Played.Add(c?.name ?? "null"); }
    }
    public class CanvasGroup : Behaviour { public float alpha = 1; public bool blocksRaycasts = true, interactable = true; }
    public class Canvas : Behaviour { public RenderMode renderMode; }

    // ---- Component model ----
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
    }
    public class Behaviour : Component { public bool enabled = true; public bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy; }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator e) => Engine.StartRoutine(this, e);
        public void StopCoroutine(Coroutine c) => Engine.StopRoutine(c);
        public void StopAllCoroutines() => Engine.StopAll(this);
    }
    public class Transform : Component
    {
        public Transform parent; public List<Transform> children = new();
        public Vector3 localScale = Vector3.one; public Quaternion localRotation;
        public void SetParent(Transform p, bool worldPositionStays) { parent?.children.Remove(this); parent = p; p?.children.Add(this); }
        public void SetAsLastSibling() { if (parent != null) { parent.children.Remove(this); parent.children.Add(this); } }
        public void Rotate(float x, float y, float z) { }
        public int childCount => children.Count;
    }
    public class RectTransform : Transform
    {
        public Vector2 anchoredPosition, sizeDelta, anchorMin, anchorMax, pivot;
        public Rect rect => new Rect(0, 0, sizeDelta.x, sizeDelta.y);
    }
    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } }

    public class GameObject : Object
    {
        public Transform transform; public string tag = "Untagged";
        public bool activeSelf = true; internal bool awoken;
        public List<Component> components = new();
        public GameObject(string name, params Type[] types)
        {
            this.name = name;
            bool rect = types.Any(t => t == typeof(RectTransform));
            transform = rect ? new RectTransform() : new Transform();
            transform.gameObject = this; components.Add(transform);
            Engine.All.Add(this);
            foreach (var t in types) if (t != typeof(RectTransform)) AddComponent(t);
        }
        public GameObject(string name) : this(name, new Type[0]) { }
        public bool activeInHierarchy { get { for (Transform t = transform; t != null; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
        public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
        public Component AddComponent(Type t)
        {
            var c = (Component)Activator.CreateInstance(t); c.gameObject = this; components.Add(c);
            // Unity: AddComponent on an active object in a playing scene runs Awake/OnEnable immediately; during editor construction it does not.
            Engine.OnComponentAdded(this, c);
            return c;
        }
        public T GetComponent<T>() where T : class => components.OfType<T>().FirstOrDefault();
        public void SetActive(bool v) { Engine.SetActive(this, v); }
    }
}
