using System.Collections.Generic;

public struct PathResult { public bool Found; public float Cost; public int Expanded; public int Length; }

public enum Algo { Dijkstra, AStar, WeightedAStar, GreedyBestFirst, BFS }

/// <summary>Best-first search family on TerrainGrid. Priority f = g*wg + h*wh selects the algorithm.</summary>
public static class Search
{
    static void Weights(Algo a, out float wg, out float wh)
    {
        switch (a)
        {
            case Algo.Dijkstra: wg = 1; wh = 0; break;
            case Algo.AStar: wg = 1; wh = 1; break;
            case Algo.WeightedAStar: wg = 1; wh = 1.5f; break;        // faster, cost within 1.5x of optimal
            case Algo.GreedyBestFirst: wg = 0; wh = 1; break;         // fastest, no optimality guarantee
            default: wg = 1; wh = 0; break;
        }
    }

    // ------------------ baseline: SortedSet as priority queue + Dictionary bookkeeping (allocates per query) ------------------
    public static PathResult Baseline(TerrainGrid g, int start, int goal, Algo algo)
    {
        Weights(algo, out float wg, out float wh);
        var open = new SortedSet<(float f, int id)>();
        var gScore = new Dictionary<int, float> { [start] = 0 };
        var parent = new Dictionary<int, int>();
        var closed = new HashSet<int>();
        open.Add((g.Octile(start, goal) * wh, start));
        int expanded = 0;
        while (open.Count > 0)
        {
            var top = open.Min; open.Remove(top);
            int cur = top.id;
            if (!closed.Add(cur)) continue;
            expanded++;
            if (cur == goal) return Build(parent, start, goal, gScore[goal], expanded);
            int cx = cur % g.W, cy = cur / g.W;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)          // neighbours computed on the fly with all checks
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= g.W || ny >= g.H) continue;
                    int n = ny * g.W + nx; if (!g.Passable(n) || closed.Contains(n)) continue;
                    if (dx != 0 && dy != 0 && (!g.Passable(cy * g.W + nx) || !g.Passable(ny * g.W + cx))) continue;
                    float step = algo == Algo.BFS ? 1f : g.Cost[n] * (dx != 0 && dy != 0 ? 1.41421356f : 1f);
                    float ng = gScore[cur] + step;
                    if (!gScore.TryGetValue(n, out float old) || ng < old)
                    {
                        gScore[n] = ng; parent[n] = cur;
                        open.Add((ng * wg + g.Octile(n, goal) * wh, n));
                    }
                }
        }
        return new PathResult();
    }

    static PathResult Build(Dictionary<int, int> parent, int start, int goal, float cost, int expanded)
    {
        int len = 1; for (int c = goal; c != start; c = parent[c]) len++;
        return new PathResult { Found = true, Cost = cost, Expanded = expanded, Length = len };
    }

    // ------------------ optimised: array binary heap, flat arrays, generation stamps, precomputed neighbours ------------------
    static float[] gArr; static int[] parentArr, seen, done; static int gen;
    static int[] heapId = new int[1024]; static float[] heapKey = new float[1024]; static int heapN;

    static void Push(int id, float key)
    {
        if (heapN == heapId.Length) { System.Array.Resize(ref heapId, heapN * 2); System.Array.Resize(ref heapKey, heapN * 2); }
        int i = heapN++;
        while (i > 0) { int p = (i - 1) >> 1; if (heapKey[p] <= key) break; heapId[i] = heapId[p]; heapKey[i] = heapKey[p]; i = p; }
        heapId[i] = id; heapKey[i] = key;
    }
    static int Pop()
    {
        int top = heapId[0]; heapN--; int id = heapId[heapN]; float k = heapKey[heapN]; int i = 0;
        while (true)
        {
            int c = 2 * i + 1; if (c >= heapN) break;
            if (c + 1 < heapN && heapKey[c + 1] < heapKey[c]) c++;
            if (heapKey[c] >= k) break;
            heapId[i] = heapId[c]; heapKey[i] = heapKey[c]; i = c;
        }
        heapId[i] = id; heapKey[i] = k; return top;
    }

    public static PathResult Fast(TerrainGrid g, int start, int goal, Algo algo)
    {
        Weights(algo, out float wg, out float wh);
        int n = g.W * g.H;
        if (gArr == null || gArr.Length < n) { gArr = new float[n]; parentArr = new int[n]; seen = new int[n]; done = new int[n]; gen = 0; }
        gen++; heapN = 0;
        gArr[start] = 0; seen[start] = gen; parentArr[start] = -1;
        Push(start, g.Octile(start, goal) * wh);
        int expanded = 0;
        while (heapN > 0)
        {
            int cur = Pop();
            if (done[cur] == gen) continue;
            done[cur] = gen; expanded++;
            if (cur == goal)
            {
                int len = 0; for (int c = goal; c != -1; c = parentArr[c]) len++;
                return new PathResult { Found = true, Cost = gArr[goal], Expanded = expanded, Length = len };
            }
            var nb = g.Neighbours[cur]; var sc = g.StepCost[cur]; float gc = gArr[cur];
            for (int k = 0; k < nb.Length; k++)
            {
                int x = nb[k]; if (done[x] == gen) continue;
                float ng = gc + (algo == Algo.BFS ? 1f : sc[k]);
                if (seen[x] != gen || ng < gArr[x])
                {
                    seen[x] = gen; gArr[x] = ng; parentArr[x] = cur;
                    Push(x, ng * wg + g.Octile(x, goal) * wh);
                }
            }
        }
        return new PathResult();
    }

    // ------------------ flow field: one Dijkstra from the goal serves any number of units ------------------
    public static float[] DistanceField(TerrainGrid g, int goal)
    {
        int n = g.W * g.H; var dist = new float[n];
        for (int i = 0; i < n; i++) dist[i] = float.PositiveInfinity;
        heapN = 0; dist[goal] = 0; Push(goal, 0);
        while (heapN > 0)
        {
            float k = heapKey[0]; int cur = Pop(); if (k > dist[cur]) continue;
            var nb = g.Neighbours[cur]; var sc = g.StepCost[cur];
            for (int j = 0; j < nb.Length; j++) { float nd = dist[cur] + sc[j]; if (nd < dist[nb[j]]) { dist[nb[j]] = nd; Push(nb[j], nd); } }
        }
        return dist;
    }

    /// A unit walks downhill on the distance field: O(path length), no search per unit.
    public static int WalkField(TerrainGrid g, float[] dist, int start, int goal)
    {
        int cur = start, steps = 0;
        while (cur != goal && steps < g.W * g.H)
        {
            var nb = g.Neighbours[cur]; int best = cur; float bd = dist[cur];
            for (int k = 0; k < nb.Length; k++) if (dist[nb[k]] < bd) { bd = dist[nb[k]]; best = nb[k]; }
            if (best == cur) break; cur = best; steps++;
        }
        return steps;
    }
}
