using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

/// <summary>
/// Streams terrain chunk textures on demand and keeps them in an LRU cache limited by a memory budget:
/// when the budget is exceeded, the least recently used chunk is unloaded.
/// </summary>
public sealed class BudgetStreamer
{
    readonly long budgetBytes;
    readonly LinkedList<string> lru = new LinkedList<string>();
    readonly Dictionary<string, (Texture2D tex, LinkedListNode<string> node, long size)> cache = new Dictionary<string, (Texture2D, LinkedListNode<string>, long)>();
    public long UsedBytes { get; private set; }
    public int Loads { get; private set; }
    public int Evictions { get; private set; }

    public BudgetStreamer(float budgetMb) { budgetBytes = (long)(budgetMb * 1048576); }

    public Texture2D Get(string path)
    {
        if (cache.TryGetValue(path, out var hit)) { lru.Remove(hit.node); lru.AddFirst(hit.node); return hit.tex; }
        var tex = Resources.Load<Texture2D>(path); Loads++;
        long size = Profiler.GetRuntimeMemorySizeLong(tex);
        cache[path] = (tex, lru.AddFirst(path), size); UsedBytes += size;
        while (UsedBytes > budgetBytes && lru.Count > 1)
        {
            string victim = lru.Last.Value; lru.RemoveLast();
            var v = cache[victim]; cache.Remove(victim); UsedBytes -= v.size; Evictions++;
            Resources.UnloadAsset(v.tex);
        }
        return tex;
    }
}
