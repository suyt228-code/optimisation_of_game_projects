using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------- Singleton: generic persistent manager ----------
public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    static T instance;
    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<T>();                 // one-time search, then cached
                if (instance == null) instance = new GameObject(typeof(T).Name).AddComponent<T>();
            }
            return instance;
        }
    }
}

// ---------- Observer / event-driven: decoupled event bus ----------
public static class EventBus
{
    public static event Action<int> ScoreChanged;
    public static void RaiseScore(int s) { ScoreChanged?.Invoke(s); }
    public static void Clear() { ScoreChanged = null; }
}

// ---------- Object Pool: generic, grows on demand ----------
public class ObjectPool<T> where T : Component
{
    readonly Stack<T> free = new Stack<T>();
    readonly T prefab; readonly Transform parent;
    public int CreatedTotal { get; private set; }
    public ObjectPool(T prefab, int prewarm, Transform parent = null)
    {
        this.prefab = prefab; this.parent = parent;
        for (int i = 0; i < prewarm; i++) free.Push(Create());
    }
    T Create() { CreatedTotal++; var o = UnityEngine.Object.Instantiate(prefab, parent); o.gameObject.SetActive(false); return o; }
    public T Get() { var o = free.Count > 0 ? free.Pop() : Create(); o.gameObject.SetActive(true); return o; }
    public void Release(T o) { o.gameObject.SetActive(false); free.Push(o); }
}

// ---------- Singleton resource manager: cache + lazy load + async load ----------
public class ResourceManager : Singleton<ResourceManager>
{
    readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    /// Lazy loading: texture is loaded only on first request, then served from cache.
    public Texture2D GetLazy(string name)
    {
        if (!cache.TryGetValue(name, out var t)) { t = Resources.Load<Texture2D>("Sprites/" + name); cache[name] = t; }
        return t;
    }
    /// Async loading: spreads the cost over several frames (no big hitch).
    public IEnumerator LoadAsync(string name, Action<Texture2D> done)
    {
        if (cache.TryGetValue(name, out var c)) { done?.Invoke(c); yield break; }
        var req = Resources.LoadAsync<Texture2D>("Sprites/" + name);
        yield return req;
        cache[name] = (Texture2D)req.asset; done?.Invoke(cache[name]);
    }
    public int CachedCount => cache.Count;
    public void UnloadAll() { cache.Clear(); Resources.UnloadUnusedAssets(); }
}

public class GameManager : Singleton<GameManager>
{
    public int Score { get; private set; }
    public void AddScore(int v) { Score += v; EventBus.RaiseScore(Score); }
}

public class Bullet : MonoBehaviour { public Vector3 velocity; public int life; }
