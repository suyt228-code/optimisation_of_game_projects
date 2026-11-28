using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Strategy-map prototype: draws the terrain as a texture, a unit follows the A* path; then runs the benchmarks.</summary>
public class StrategyMapLab : MonoBehaviour
{
    public string outDir;
    public Renderer mapQuad;
    public Transform unit;
    static string F(double d) => d.ToString("F4", CultureInfo.InvariantCulture);

    IEnumerator Start()
    {
        Directory.CreateDirectory(outDir);
        // ---------- visual prototype (64x64 map) ----------
        var demo = new TerrainGrid(64, 64, 11); demo.Prepare();
        var tex = new Texture2D(64, 64) { filterMode = FilterMode.Point };
        Color[] pal = { new Color(0.45f, 0.7f, 0.35f), new Color(0.9f, 0.82f, 0.55f), new Color(0.35f, 0.45f, 0.3f), new Color(0.25f, 0.45f, 0.85f) };
        for (int i = 0; i < 64 * 64; i++) tex.SetPixel(i % 64, i / 64, pal[demo.Terrain[i]]);
        var path = PathCells(demo, 0, 64 * 64 - 1);
        foreach (int c in path) tex.SetPixel(c % 64, c / 64, Color.red);
        tex.Apply(); mapQuad.material.mainTexture = tex;
        foreach (int c in path) { unit.position = new Vector3(c % 64 + 0.5f, 0.5f, c / 64 + 0.5f); yield return null; }
        Capture(Path.Combine(outDir, "strategy_map.png"));

        // ---------- 1. algorithms x map size, baseline vs optimised ----------
        var sb = new StringBuilder("size,algorithm,impl,avg_ms,avg_expanded,avg_cost,cost_vs_optimal\n");
        foreach (int size in new[] { 64, 128, 256, 512 })
        {
            var g = new TerrainGrid(size, size, size * 3); var prep = Stopwatch.StartNew(); g.Prepare(); prep.Stop();
            var rnd = new System.Random(77); var pairs = new List<(int, int)>();
            while (pairs.Count < 16)
            {
                int s = rnd.Next(size * size), t = rnd.Next(size * size);
                if (g.Passable(s) && g.Passable(t) && Search.Fast(g, s, t, Algo.AStar).Found) pairs.Add((s, t));
            }
            var optimal = new float[pairs.Count];
            for (int i = 0; i < pairs.Count; i++) optimal[i] = Search.Fast(g, pairs[i].Item1, pairs[i].Item2, Algo.Dijkstra).Cost;
            foreach (Algo a in new[] { Algo.Dijkstra, Algo.AStar, Algo.WeightedAStar, Algo.GreedyBestFirst, Algo.BFS })
                foreach (bool fast in new[] { false, true })
                {
                    if (!fast && size > 256) continue;                       // baseline is too slow on the largest map
                    double ms = 0; long exp = 0; double cost = 0, ratio = 0;
                    for (int i = 0; i < pairs.Count; i++)
                    {
                        var sw = Stopwatch.StartNew();
                        var r = fast ? Search.Fast(g, pairs[i].Item1, pairs[i].Item2, a) : Search.Baseline(g, pairs[i].Item1, pairs[i].Item2, a);
                        sw.Stop(); ms += sw.Elapsed.TotalMilliseconds; exp += r.Expanded;
                        // real terrain cost of the found path (BFS optimises step count, not cost)
                        float real = a == Algo.BFS ? TrueCost(g, PathCells(g, pairs[i].Item1, pairs[i].Item2, Algo.BFS)) : r.Cost;
                        cost += real; ratio += real / optimal[i];
                    }
                    int n = pairs.Count;
                    sb.AppendLine($"{size},{a},{(fast ? "optimised" : "baseline")},{F(ms / n)},{exp / n},{F(cost / n)},{F(ratio / n)}");
                }
            sb.AppendLine($"{size},Prepare,optimised,{F(prep.Elapsed.TotalMilliseconds)},0,0,0");
            yield return null;
        }
        File.WriteAllText(Path.Combine(outDir, "algorithms.csv"), sb.ToString());

        // ---------- 2. many units to one rally point: A* per unit vs one flow field ----------
        var sb2 = new StringBuilder("units,method,total_ms\n");
        var big = new TerrainGrid(256, 256, 5); big.Prepare();
        int goal = 128 * 256 + 200; while (!big.Passable(goal)) goal++;
        var r2 = new System.Random(9); var starts = new List<int>();
        while (starts.Count < 2000) { int s = r2.Next(256 * 256); if (big.Passable(s) && Search.Fast(big, s, goal, Algo.AStar).Found) starts.Add(s); }
        foreach (int units in new[] { 10, 100, 500, 2000 })
        {
            var sw = Stopwatch.StartNew();
            for (int u = 0; u < units; u++) Search.Fast(big, starts[u], goal, Algo.AStar);
            sw.Stop(); sb2.AppendLine($"{units},AStar_per_unit,{F(sw.Elapsed.TotalMilliseconds)}");
            sw.Restart();
            var field = Search.DistanceField(big, goal);
            for (int u = 0; u < units; u++) Search.WalkField(big, field, starts[u], goal);
            sw.Stop(); sb2.AppendLine($"{units},FlowField_shared,{F(sw.Elapsed.TotalMilliseconds)}");
            yield return null;
        }
        File.WriteAllText(Path.Combine(outDir, "crowd.csv"), sb2.ToString());
        UnityEngine.Debug.Log("LAB4 DONE\n" + sb + sb2);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    // reconstructs the path by re-running the search with parent tracking (only for drawing / BFS cost)
    static List<int> PathCells(TerrainGrid g, int s, int t, Algo a = Algo.AStar)
    {
        var parent = new Dictionary<int, int>(); var gs = new Dictionary<int, float> { [s] = 0 };
        var open = new SortedSet<(float, int)> { (0, s) }; var closed = new HashSet<int>();
        while (open.Count > 0)
        {
            var top = open.Min; open.Remove(top); int cur = top.Item2;
            if (!closed.Add(cur)) continue; if (cur == t) break;
            var nb = g.Neighbours[cur]; var sc = g.StepCost[cur];
            for (int k = 0; k < nb.Length; k++)
            {
                float ng = gs[cur] + (a == Algo.BFS ? 1f : sc[k]);
                if (!gs.TryGetValue(nb[k], out float o) || ng < o) { gs[nb[k]] = ng; parent[nb[k]] = cur; open.Add((ng + (a == Algo.BFS ? 0 : g.Octile(nb[k], t)), nb[k])); }
            }
        }
        var p = new List<int>(); if (!parent.ContainsKey(t) && s != t) return p;
        for (int c = t; c != s; c = parent[c]) p.Add(c); p.Add(s); p.Reverse(); return p;
    }

    static float TrueCost(TerrainGrid g, List<int> p)
    {
        float c = 0;
        for (int i = 1; i < p.Count; i++)
        {
            bool diag = p[i] % g.W != p[i - 1] % g.W && p[i] / g.W != p[i - 1] / g.W;
            c += g.Cost[p[i]] * (diag ? 1.41421356f : 1f);
        }
        return c;
    }

    static void Capture(string file)
    {
        var cam = Camera.main; var rt = new RenderTexture(900, 900, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var t = new Texture2D(900, 900, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); t.Apply();
        File.WriteAllBytes(file, t.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null;
    }
}
