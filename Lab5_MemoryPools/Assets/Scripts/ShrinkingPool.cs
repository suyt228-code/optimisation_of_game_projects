using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Custom pool with automatic growth AND shrinking: after a burst, objects that stayed unused for
/// `idleFrames` frames are destroyed down to `minSize`, so the memory taken by a peak is returned.
/// </summary>
public sealed class ShrinkingPool<T> where T : Component
{
    readonly T prefab; readonly int minSize; readonly int idleFrames;
    readonly Stack<(T obj, int since)> free = new Stack<(T, int)>();
    public int Created { get; private set; }
    public int Destroyed { get; private set; }
    public int FreeCount => free.Count;

    public ShrinkingPool(T prefab, int prewarm, int minSize, int idleFrames)
    {
        this.prefab = prefab; this.minSize = minSize; this.idleFrames = idleFrames;
        for (int i = 0; i < prewarm; i++) free.Push((Make(), Time.frameCount));
    }
    T Make() { Created++; var o = Object.Instantiate(prefab); o.gameObject.SetActive(false); return o; }

    public T Get()
    {
        T o = free.Count > 0 ? free.Pop().obj : Make();
        o.gameObject.SetActive(true); return o;
    }
    public void Release(T o) { o.gameObject.SetActive(false); free.Push((o, Time.frameCount)); }

    /// Called periodically: destroys objects unused for too long (they lie at the bottom of the stack).
    public void Trim()
    {
        if (free.Count <= minSize) return;
        var items = new List<(T, int)>(free); items.Reverse(); free.Clear();   // oldest first
        int removable = items.Count - minSize;
        foreach (var item in items)
        {
            if (removable > 0 && Time.frameCount - item.Item2 > idleFrames) { Object.Destroy(item.Item1.gameObject); Destroyed++; removable--; }
            else free.Push(item);
        }
    }
}
