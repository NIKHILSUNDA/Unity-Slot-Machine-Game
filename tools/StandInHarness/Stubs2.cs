using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    public static class Engine
    {
        public sealed class Routine { public MonoBehaviour Owner; public Stack<IEnumerator> Stack = new(); public float Wait; public bool Dead; public Coroutine Handle; }
        public static List<GameObject> All = new();
        public static List<Routine> Routines = new();
        public static bool Playing;
        public static int FailedCoroutineStarts;
        static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static Dictionary<(Type, string), MethodInfo> mc = new();
        static void Call(Component c, string m) { var k = (c.GetType(), m); if (!mc.TryGetValue(k, out var mi)) mc[k] = mi = c.GetType().GetMethod(m, BF); mi?.Invoke(c, null); }
        static IEnumerable<GameObject> Subtree(GameObject g) { yield return g; foreach (var ch in g.transform.children.ToList()) foreach (var x in Subtree(ch.gameObject)) yield return x; }

        public static void OnComponentAdded(GameObject g, Component c)
        {
            if (Playing && c is MonoBehaviour mb && g.activeInHierarchy) { Awake(mb); if (mb.enabled) Call(mb, "OnEnable"); }
        }
        static HashSet<Component> awoken = new();
        static void Awake(Component c) { if (awoken.Add(c)) Call(c, "Awake"); }
        static HashSet<Component> started = new();

        public static void Boot()
        {
            Playing = true;
            foreach (var g in All.ToList())
                if (g.activeInHierarchy)
                    foreach (var c in g.components.ToList())
                        if (c is MonoBehaviour mb) { Awake(mb); if (mb.enabled) Call(mb, "OnEnable"); }
        }

        public static void SetActive(GameObject g, bool v)
        {
            if (g.activeSelf == v) return;
            bool wasActive = g.activeInHierarchy;
            g.activeSelf = v;
            if (!Playing) return;
            bool now = g.activeInHierarchy;
            if (wasActive && !now)
                foreach (var x in Subtree(g)) foreach (var c in x.components.OfType<MonoBehaviour>().ToList())
                { if (c.enabled) Call(c, "OnDisable"); StopAll(c); }
            else if (!wasActive && now)
                foreach (var x in Subtree(g).Where(s => s.activeInHierarchy)) foreach (var c in x.components.OfType<MonoBehaviour>().ToList())
                { Awake(c); if (c.enabled) Call(c, "OnEnable"); }
        }

        public static Coroutine StartRoutine(MonoBehaviour owner, IEnumerator e)
        {
            if (!owner.gameObject.activeInHierarchy || !owner.enabled)
            {
                FailedCoroutineStarts++;
                Debug.LogError($"Coroutine couldn't be started because the the game object '{owner.gameObject.name}' is inactive!");
                return null;
            }
            var r = new Routine { Owner = owner }; r.Stack.Push(e); r.Handle = new Coroutine { R = r };
            Routines.Add(r); Step(r, 0);
            return r.Handle;
        }
        public static void StopRoutine(Coroutine c) { if (c?.R != null) c.R.Dead = true; }
        public static void StopAll(MonoBehaviour o) { foreach (var r in Routines) if (r.Owner == o) r.Dead = true; }

        static void Step(Routine r, float dt)
        {
            if (r.Dead) return;
            if (r.Wait > 0) { r.Wait -= dt; if (r.Wait > 0) return; r.Wait = 0; }
            while (!r.Dead)
            {
                var top = r.Stack.Peek();
                if (!top.MoveNext()) { r.Stack.Pop(); if (r.Stack.Count == 0) { r.Dead = true; return; } continue; }
                var y = top.Current;
                if (y is WaitForSeconds w) { r.Wait = w.Seconds; return; }
                if (y is IEnumerator nested) { r.Stack.Push(nested); continue; }
                return; // null => next frame
            }
        }

        public static int Frame;
        public static void Tick(float dt)
        {
            Time.deltaTime = dt; Time.unscaledDeltaTime = dt; Frame++;
            foreach (var g in All.ToList()) if (g.activeInHierarchy)
                foreach (var c in g.components.OfType<MonoBehaviour>().ToList())
                    if (c.enabled && started.Add(c)) Call(c, "Start");
            foreach (var g in All.ToList()) if (g.activeInHierarchy)
                foreach (var c in g.components.OfType<MonoBehaviour>().ToList())
                    if (c.enabled && !c.destroyed) Call(c, "Update");
            foreach (var r in Routines.ToList()) { if (!r.Owner.gameObject.activeInHierarchy && !r.Dead) r.Dead = true; Step(r, dt); }
            Routines.RemoveAll(r => r.Dead);
        }
        public static void Run(float seconds, float dt = 1f / 60f) { for (float t = 0; t < seconds; t += dt) Tick(dt); }

        public static IEnumerable<T> FindAll<T>() where T : class => All.Where(g => !g.destroyed).SelectMany(g => g.components).OfType<T>();
        public static GameObject Find(string name) => All.FirstOrDefault(g => g.name == name && !g.destroyed);

        public static void DestroyObj(Object o)
        {
            if (o is GameObject g)
            {
                foreach (var x in Subtree(g).ToList()) { foreach (var c in x.components.OfType<MonoBehaviour>().ToList()) { if (Playing && x.activeInHierarchy && c.enabled) Call(c, "OnDisable"); if (Playing) Call(c, "OnDestroy"); StopAll(c); c.destroyed = true; } x.destroyed = true; All.Remove(x); }
                g.transform.parent?.children.Remove(g.transform);
            }
            else if (o is Component c) { c.destroyed = true; c.gameObject.components.Remove(c); }
        }

        public static Object Clone(Object original, Transform parent)
        {
            GameObject src = original is GameObject go ? go : ((Component)original).gameObject;
            var map = new Dictionary<Object, Object>();
            var cloneRoot = CloneGo(src, parent, map);
            // remap intra-prefab references (e.g. SlotSymbol.image -> the cloned Image)
            foreach (var kv in map.ToList()) if (kv.Value is Component nc)
                foreach (var f in nc.GetType().GetFields(BF))
                {
                    var v = f.GetValue(nc) as Object;
                    if (v != null && map.TryGetValue(v, out var repl)) f.SetValue(nc, repl);
                }
            if (Playing && cloneRoot.activeInHierarchy)
                foreach (var x in Subtree(cloneRoot)) foreach (var c in x.components.OfType<MonoBehaviour>().ToList()) { Awake(c); if (c.enabled) Call(c, "OnEnable"); }
            return original is GameObject ? cloneRoot : map[original];
        }
        static GameObject CloneGo(GameObject src, Transform parent, Dictionary<Object, Object> map)
        {
            var g = new GameObject(src.name, src.transform is RectTransform ? new[] { typeof(RectTransform) } : new Type[0]);
            g.activeSelf = src.activeSelf; g.tag = src.tag;
            map[src] = g; map[src.transform] = g.transform;
            CopyFields(src.transform, g.transform);
            if (parent != null) g.transform.SetParent(parent, false);
            foreach (var c in src.components.Skip(1))
            {
                var nc = g.AddComponent(c.GetType()); map[c] = nc; CopyFields(c, nc);
            }
            foreach (var ch in src.transform.children) CloneGo(ch.gameObject, g.transform, map);
            return g;
        }
        static void CopyFields(Component a, Component b)
        {
            for (var t = a.GetType(); t != null && t != typeof(Object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.Name == "gameObject" || f.Name == "parent" || f.Name == "children" || f.Name == "components") continue;
                    f.SetValue(b, f.GetValue(a));
                }
        }
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public class UnityEvent
    {
        List<UnityAction> l = new();
        public void AddListener(UnityAction a) { l.Add(a); }
        public void RemoveListener(UnityAction a) { l.Remove(a); }
        public void Invoke() { foreach (var a in l.ToList()) a(); }
    }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { protected virtual void OnEnable() { } protected virtual void OnRectTransformDimensionsChange() { } }
    public class EventSystem : MonoBehaviour
    {
        public static EventSystem current; public GameObject selected;
        public void SetSelectedGameObject(GameObject g) { selected = g; }
        void Awake() { current = this; }
    }
    public class StandaloneInputModule : MonoBehaviour { }
    public class PointerEventData { }
    public interface IPointerEnterHandler { void OnPointerEnter(PointerEventData e); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;
    public class Graphic : Behaviour { public Color color = Color.white; public bool raycastTarget = true; public RectTransform rectTransform => (RectTransform)transform; }
    public class Image : Graphic { public Sprite sprite; public bool preserveAspect; }
    public class Text : Graphic
    {
        public Font font; public string text = ""; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment;
        public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow;
        public bool resizeTextForBestFit; public int resizeTextMinSize, resizeTextMaxSize;
    }
    public class Shadow : Behaviour { public Color effectColor; public Vector2 effectDistance; }
    public class Outline : Shadow { }
    public struct SpriteState { public Sprite highlightedSprite, pressedSprite, selectedSprite, disabledSprite; }
    public struct Navigation { public enum Mode { None, Automatic } public Mode mode; }
    public class Selectable : Behaviour
    {
        public enum Transition { None, ColorTint, SpriteSwap }
        public bool interactable = true; public Graphic targetGraphic; public Transition transition; public SpriteState spriteState; public Navigation navigation;
        public bool IsInteractable() => interactable;
    }
    public class Button : Selectable { public UnityEvent onClick = new(); }
    public class CanvasScaler : Behaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight; }
    public class GraphicRaycaster : Behaviour { }
    public class RectMask2D : Behaviour { }
    public class LayoutElement : Behaviour { public float preferredHeight; }
    public class HorizontalOrVerticalLayoutGroup : Behaviour
    {
        public float spacing; public TextAnchor childAlignment; public bool childControlWidth, childControlHeight, childForceExpandWidth, childForceExpandHeight;
    }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class AspectRatioFitter : Behaviour { public enum AspectMode { None, EnvelopeParent } public AspectMode aspectMode; public float aspectRatio; }
}
