using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------- Service Locator: global services registered once, looked up by type (no scene search) -------------
public static class Services
{
    static readonly Dictionary<Type, object> map = new Dictionary<Type, object>();
    public static void Register<T>(T service) where T : class => map[typeof(T)] = service;
    public static T Get<T>() where T : class => map.TryGetValue(typeof(T), out var s) ? (T)s : null;
    public static void Clear() => map.Clear();
}

// ---------------- State pattern for enemies -------------
public interface IEnemyState { void Tick(Enemy e, float dt); }
public sealed class WalkState : IEnemyState
{
    public static readonly WalkState I = new WalkState();
    public void Tick(Enemy e, float dt)
    {
        Vector2Int next = Services.Get<FlowField>().NextStep(e.Cell);
        e.MoveTowards(next, dt);
        if (e.Cell == Services.Get<FlowField>().Goal) e.SetState(ArrivedState.I);
    }
}
public sealed class ArrivedState : IEnemyState
{
    public static readonly ArrivedState I = new ArrivedState();
    public void Tick(Enemy e, float dt) { e.Release(); }
}

// ---------------- Factory: one place that knows how enemies of each type are configured -------------
public enum EnemyKind { Runner, Tank, Swarm }
public sealed class EnemyFactory
{
    readonly UnityEngine.Pool.ObjectPool<Enemy> pool;
    public int Created { get; private set; }
    public EnemyFactory(Enemy prefab, int prewarm)
    {
        pool = new UnityEngine.Pool.ObjectPool<Enemy>(
            () => { Created++; var e = UnityEngine.Object.Instantiate(prefab); e.Owner = this; return e; },
            e => e.gameObject.SetActive(true),
            e => e.gameObject.SetActive(false),
            e => UnityEngine.Object.Destroy(e.gameObject),
            collectionCheck: false, defaultCapacity: prewarm, maxSize: 4096);
    }
    public Enemy Spawn(EnemyKind kind, Vector2Int cell)
    {
        Enemy e = pool.Get();
        switch (kind)
        {
            case EnemyKind.Runner: e.Init(cell, 6f, 30); break;
            case EnemyKind.Tank:   e.Init(cell, 2f, 200); break;
            default:               e.Init(cell, 4f, 10); break;
        }
        return e;
    }
    public void Release(Enemy e) => pool.Release(e);
}

// ---------------- Cached flow field: BFS distances from the goal, recomputed only when the map changes -------------
public sealed class FlowField
{
    public readonly int W, H; public Vector2Int Goal;
    readonly bool[] blocked; readonly int[] dist; int version, builtVersion = -1;
    public int Rebuilds { get; private set; }
    public FlowField(int w, int h, Vector2Int goal) { W = w; H = h; Goal = goal; blocked = new bool[w * h]; dist = new int[w * h]; }
    public void SetBlocked(Vector2Int c, bool b) { blocked[c.y * W + c.x] = b; version++; }   // a tower was built: cache invalid

    void EnsureBuilt()
    {
        if (builtVersion == version) return;          // cached result is still valid
        Rebuilds++; builtVersion = version;
        for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
        var q = new Queue<int>(); int g = Goal.y * W + Goal.x; dist[g] = 0; q.Enqueue(g);
        while (q.Count > 0)
        {
            int c = q.Dequeue(); int cx = c % W, cy = c / W;
            Visit(cx + 1, cy, c); Visit(cx - 1, cy, c); Visit(cx, cy + 1, c); Visit(cx, cy - 1, c);
            void Visit(int x, int y, int from)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                int n = y * W + x; if (blocked[n] || dist[n] != int.MaxValue) return;
                dist[n] = dist[from] + 1; q.Enqueue(n);
            }
        }
    }
    public Vector2Int NextStep(Vector2Int c)
    {
        EnsureBuilt();
        Vector2Int best = c; int bd = Dist(c);
        foreach (var d in Dirs) { var n = c + d; int v = Dist(n); if (v < bd) { bd = v; best = n; } }
        return best;
    }
    int Dist(Vector2Int c) => (c.x < 0 || c.y < 0 || c.x >= W || c.y >= H) ? int.MaxValue : dist[c.y * W + c.x];
    static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    /// Uncached reference: BFS from the enemy to the goal on every call (what the naive version does).
    public Vector2Int NextStepUncached(Vector2Int c) { builtVersion = -1; return NextStep(c); }
}
