using System.Collections.Generic;
using UnityEngine;

/// <summary>Object pool (evolved from Lab 2): prewarm, automatic growth in steps, max size cap, statistics.</summary>
public class ObjectPool<T> where T : Component
{
    readonly Stack<T> free;
    readonly T prefab; readonly Transform parent;
    readonly int growStep, maxSize;
    public int Created { get; private set; }
    public int ActiveCount { get; private set; }
    public int Expansions { get; private set; }

    public ObjectPool(T prefab, int prewarm, int growStep = 16, int maxSize = 10000, Transform parent = null)
    {
        this.prefab = prefab; this.parent = parent; this.growStep = growStep; this.maxSize = maxSize;
        free = new Stack<T>(prewarm);
        Grow(prewarm);
    }

    void Grow(int n)
    {
        for (int i = 0; i < n && Created < maxSize; i++)
        {
            var o = Object.Instantiate(prefab, parent); o.gameObject.SetActive(false); free.Push(o); Created++;
        }
    }

    public T Get()
    {
        if (free.Count == 0) { Grow(growStep); Expansions++; }      // automatic expansion
        if (free.Count == 0) return null;                            // cap reached
        var o = free.Pop(); o.gameObject.SetActive(true); ActiveCount++; return o;
    }

    public void Release(T o) { o.gameObject.SetActive(false); free.Push(o); ActiveCount--; }
}

