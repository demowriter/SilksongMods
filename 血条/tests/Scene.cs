// Headless fakes for the data boundary. No game code or Unity player is needed for these tests.
using UnityEngine;
using TeamCherry.Localization;

namespace TeamCherry.Localization
{
    public enum LanguageCode { EN, ZH, ZH_CN, ZH_TW, ZH_HK, ZH_SG }
    public static class Language { public static LanguageCode CurrentLanguage() => LanguageCode.ZH_CN; }
    public record struct LocalisedString(string Value)
    {
        public bool Exists => !IsEmpty;
        public bool IsEmpty => string.IsNullOrEmpty(Value);
        public override string ToString() => Value;
    }
}

namespace UnityEngine
{
    public class Object
    {
        public static implicit operator bool(Object obj) => obj != null;
        public static void Destroy(Object obj) {}
    }
    public class Font : Object {}
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
    public static class Time { public static double unscaledTimeAsDouble; }
    public static class Mathf
    {
        public static int Max(int x, int y) => Math.Max(x, y);
        public static float Max(float x, float y) => Math.Max(x, y);
        public static int Min(int x, int y) => Math.Min(x, y);
        public static float Min(float x, float y) => Math.Min(x, y);
    }
    public record struct Rect(float xMin, float yMin, float width, float height)
    {
        public float xMax => xMin + width;
        public float yMax => yMin + height;
    }
    public struct Vector3 { public float x, y, z; }
    public struct Bounds { public Vector3 center, max; }
    public class Renderer : Object { public bool enabled; public Bounds bounds; }
    public class Collider2D : Renderer {}
    public class Camera { public Vector3 WorldToScreenPoint(Vector3 p) => p; }
    public class Transform : Object
    {
        public string name;
        public Transform parent;
        public Vector3 position;
        public Object gameObject => this;
        public Transform Child;
        public PlayMakerFSM[] Controllers = Array.Empty<PlayMakerFSM>();
        public PlayMakerFSM[] Children = Array.Empty<PlayMakerFSM>();
        public Transform Find(string id) => Child?.name == id ? Child : null;
        public T[] GetComponents<T>() => Controllers.Cast<T>().ToArray();
        public T[] GetComponentsInChildren<T>(bool inactive) => Children.Cast<T>().ToArray();
    }
}

class EnemyDeathEffects : UnityEngine.Object { public EnemyJournalRecord journalRecord; }
class EnemyJournalRecord : UnityEngine.Object { public LocalisedString DisplayName; }
class HealthManager : UnityEngine.Object
{
    internal enum EnemySize { Normal, Large }
    internal enum EnemyTypes { Normal, Armoured }
    internal static readonly List<HealthManager> Active = new();
    internal static IEnumerable<HealthManager> EnumerateActiveEnemies() => Active;
    readonly int id, initHp;
    readonly EnemySize enemySize;
    internal int hp;
    internal bool isDead { get; set; }
    internal bool IsPartOfSendToTarget { get; set; }
    internal bool isActiveAndEnabled = true;
    internal HealthManager SendDamageTo { get; set; }
    internal Transform transform;
    internal HealthManager gameObject => this;
    internal HealthManager scene => this;
    internal string name = "";
    internal EnemyTypes EnemyType { get; set; }
    internal EnemyDeathEffects enemyDeathEffects;
    internal event Action TookDamage;
    internal int Listeners => TookDamage?.GetInvocationList().Length ?? 0;

    internal HealthManager(int id, int hp, float x, float y, bool large = false)
    {
        this.id = id;
        this.hp = initHp = hp;
        enemySize = large ? EnemySize.Large : EnemySize.Normal;
        transform = new Transform { name = "Test", position = new Vector3 { x = x, y = y, z = 1 } };
        Active.Add(this);
    }
    internal void Hit(int amount) { hp -= amount; TookDamage?.Invoke(); }
    internal bool HasTakenDamage() => hp < initHp;
    internal int GetInstanceID() => id;
    internal T GetComponent<T>() where T : class => null;
    internal T GetComponentInChildren<T>() where T : class => null;
}

namespace SilkHealthBars
{
    internal sealed class BarCanvas : UnityEngine.Object
    {
        internal readonly Transform transform = new();
        internal static readonly List<object> Output = new();
        internal static BarCanvas Create() => new();
        internal void Begin(Rect screen, float scale, Font font) => Output.Clear();
        internal void End() {}
        internal void Hide() => Output.Clear();
        internal void Stamp(Rect src, float x, float y, float w, float h, float alpha, uint rgb = 0xffffff, float fraction = 1)
        {
            if (src.xMin < 0 || src.yMin < 0 || src.xMax > 1086 || src.yMax > 434 || fraction < 0 || fraction > 1)
                throw new Exception("Invalid atlas cut");
            if (fraction > 0 && w > 0 && h > 0) Output.Add(new {src,x,y,w,h,alpha,rgb,fraction});
        }
        internal void Caption(string text, float x, float y, float w, float size, TextAnchor align, float alpha, uint rgb) =>
            Output.Add(new {text,x,y,w,size,align,alpha,rgb});
    }
}

namespace UnityEngine.SceneManagement
{
    public class Scene
    {
        public string name;
        public Transform root;
        public GameObject[] GetRootGameObjects() => new[] { new GameObject { name = root.name, transform = root } };
    }
    public class GameObject { public string name; public Transform transform; }
}

namespace HutongGames.PlayMaker
{
    public class FsmInt { public int Value; }
    public class Variables : Dictionary<string, FsmInt>
    {
        public FsmInt FindFsmInt(string name) => this.GetValueOrDefault(name);
    }
}

public class PlayMakerFSM : UnityEngine.Object
{
    public string ActiveStateName, FsmName;
    public Transform transform;
    public bool isActiveAndEnabled = true;
    public HutongGames.PlayMaker.Variables FsmVariables = new();
}
