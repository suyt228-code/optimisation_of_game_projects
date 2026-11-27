using System.Collections.Generic;

public struct SearchResult { public int PathLength; public int Expanded; public bool Found; }

public static class Pathfinders
{
    // ---------------- Baseline: naive A* / Dijkstra (List open set, linear min search, Dictionary/HashSet) ----------------
    public static SearchResult Naive(GridMap m, int start, int goal, bool useHeuristic, List<int> path = null)
    {
        var open = new List<int> { start };
        var g = new Dictionary<int, float> { [start] = 0 };
        var came = new Dictionary<int, int>();
        var closed = new HashSet<int>();
        int expanded = 0;
        while (open.Count > 0)
        {
            int bi = 0; float bf = float.MaxValue;                       // O(n) scan for the best node
            for (int i = 0; i < open.Count; i++)
            {
                float f = g[open[i]] + (useHeuristic ? H(m, open[i], goal) : 0f);
                if (f < bf) { bf = f; bi = i; }
            }
            int cur = open[bi]; open.RemoveAt(bi);
            if (closed.Contains(cur)) continue;
            closed.Add(cur); expanded++;
            if (cur == goal) return Done(came, start, goal, expanded, path);
            int cx = cur % m.Width, cy = cur / m.Width;
            int[] dx = { -1, 1, 0, 0 }, dy = { 0, 0, -1, 1 };
            for (int k = 0; k < 4; k++)
            {
                int nx = cx + dx[k], ny = cy + dy[k];
                if (nx < 0 || ny < 0 || nx >= m.Width || ny >= m.Height) continue;
                int n = m.Index(nx, ny);
                if (!m.Walkable(n) || closed.Contains(n)) continue;
                float ng = g[cur] + 1;
                if (!g.TryGetValue(n, out var old) || ng < old) { g[n] = ng; came[n] = cur; open.Add(n); }
            }
        }
        return new SearchResult();
    }

    // ---------------- Optimised: binary heap + flat arrays + precomputed neighbours + generation stamps ----------------
    static float[] gArr; static int[] cameArr; static int[] stamp; static int[] closedStamp; static int gen;
    static readonly MinHeap heap = new MinHeap();

    public static SearchResult Fast(GridMap m, int start, int goal, bool useHeuristic, List<int> path = null)
    {
        int n = m.Width * m.Height;
        if (gArr == null || gArr.Length < n) { gArr = new float[n]; cameArr = new int[n]; stamp = new int[n]; closedStamp = new int[n]; gen = 0; }
        gen++;                                    // "clears" all arrays in O(1)
        heap.Clear();
        gArr[start] = 0; stamp[start] = gen; cameArr[start] = -1;
        heap.Push(start, useHeuristic ? H(m, start, goal) : 0);
        int expanded = 0; int gx = goal % m.Width, gy = goal / m.Width; int w = m.Width;
        while (heap.Count > 0)
        {
            int cur = heap.Pop();
            if (closedStamp[cur] == gen) continue;
            closedStamp[cur] = gen; expanded++;
            if (cur == goal)
            {
                int len = 0; for (int c = goal; c != -1; c = cameArr[c]) { len++; path?.Add(c); }
                path?.Reverse();
                return new SearchResult { Found = true, PathLength = len, Expanded = expanded };
            }
            float ng = gArr[cur] + 1;
            var nb = m.Neighbours[cur];
            for (int k = 0; k < nb.Length; k++)
            {
                int x = nb[k];
                if (closedStamp[x] == gen) continue;
                if (stamp[x] != gen || ng < gArr[x])
                {
                    stamp[x] = gen; gArr[x] = ng; cameArr[x] = cur;
                    float h = 0; if (useHeuristic) { h = System.Math.Abs(x % w - gx) + System.Math.Abs(x / w - gy); h *= 1.001f; } // tie-breaking
                    heap.Push(x, ng + h);
                }
            }
        }
        return new SearchResult();
    }

    static float H(GridMap m, int a, int b) => System.Math.Abs(a % m.Width - b % m.Width) + System.Math.Abs(a / m.Width - b / m.Width);

    static SearchResult Done(Dictionary<int, int> came, int start, int goal, int expanded, List<int> path)
    {
        int len = 1; int c = goal; path?.Add(c);
        while (c != start) { c = came[c]; len++; path?.Add(c); }
        path?.Reverse();
        return new SearchResult { Found = true, PathLength = len, Expanded = expanded };
    }
}

/// <summary>Path cache: many agents requesting the same (start, goal) pair reuse a stored path.</summary>
public class PathCache
{
    readonly Dictionary<long, List<int>> cache = new Dictionary<long, List<int>>();
    public int Hits, Misses;
    public List<int> Get(GridMap m, int s, int g)
    {
        long key = ((long)s << 32) | (uint)g;
        if (cache.TryGetValue(key, out var p)) { Hits++; return p; }
        Misses++; p = new List<int>(); Pathfinders.Fast(m, s, g, true, p); cache[key] = p; return p;
    }
    public void Invalidate() { cache.Clear(); }   // call when obstacles change
}
