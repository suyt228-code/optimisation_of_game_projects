using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Maze prototype: an agent walks along an A* path; then a benchmark compares algorithms on several map sizes.</summary>
public class Lab4Benchmark : MonoBehaviour
{
    public string outputDir;
    public Transform agent;
    public GridMap demoMap;
    static string F(double d) => d.ToString("F4", CultureInfo.InvariantCulture);

    IEnumerator Start()
    {
        Directory.CreateDirectory(outputDir);
        // ---- visual prototype: agent follows A* path through the 32x32 maze ----
        var demo = GridMap.CreateSolvable(32, 0.22f, 7);
        var path = new List<int>(); Pathfinders.Fast(demo, 0, 32 * 32 - 1, true, path);
        foreach (var c in path)
        {
            agent.position = new Vector3(c % 32, 0.5f, c / 32);
            yield return null;
        }
        Capture(Path.Combine(outputDir, "maze_prototype.png"));

        // ---- benchmark 1: algorithms vs map size ----
        var sb = new StringBuilder("size,algorithm,avg_ms,avg_expanded,avg_path,queries\n");
        int[] sizes = { 32, 64, 128, 256, 512 };
        foreach (int size in sizes)
        {
            var map = new GridMap(size, size, 0.22f, size);
            var swPre = Stopwatch.StartNew(); map.Precompute(); swPre.Stop();
            var rnd = new System.Random(123);
            var pairs = new List<(int, int)>();
            while (pairs.Count < 20)
            {
                int s = rnd.Next(size * size), g = rnd.Next(size * size);
                if (map.Walkable(s) && map.Walkable(g) && Pathfinders.Fast(map, s, g, true).Found) pairs.Add((s, g));
            }
            string[] algs = { "Dijkstra_naive", "AStar_naive", "Dijkstra_heap", "AStar_heap" };
            foreach (var alg in algs)
            {
                if (alg.EndsWith("naive") && size > 128) { continue; }   // naive version takes minutes on big maps
                double tot = 0; long exp = 0, len = 0;
                foreach (var (s, g) in pairs)
                {
                    var sw = Stopwatch.StartNew();
                    SearchResult r = alg switch
                    {
                        "Dijkstra_naive" => Pathfinders.Naive(map, s, g, false),
                        "AStar_naive" => Pathfinders.Naive(map, s, g, true),
                        "Dijkstra_heap" => Pathfinders.Fast(map, s, g, false),
                        _ => Pathfinders.Fast(map, s, g, true),
                    };
                    sw.Stop(); tot += sw.Elapsed.TotalMilliseconds; exp += r.Expanded; len += r.PathLength;
                }
                sb.AppendLine($"{size},{alg},{F(tot / pairs.Count)},{exp / pairs.Count},{len / pairs.Count},{pairs.Count}");
            }
            sb.AppendLine($"{size},precompute_neighbours,{F(swPre.Elapsed.TotalMilliseconds)},0,0,1");
            yield return null;
        }
        File.WriteAllText(Path.Combine(outputDir, "algorithms.csv"), sb.ToString());

        // ---- benchmark 2: number of agents, with/without path cache (256x256 map, 8 shared goals) ----
        var sb2 = new StringBuilder("agents,variant,total_ms,cache_hits,cache_misses\n");
        var big = new GridMap(256, 256, 0.22f, 99); big.Precompute();
        var r2 = new System.Random(5);
        var goals = new List<int>(); while (goals.Count < 8) { int g = r2.Next(256 * 256); if (big.Walkable(g)) goals.Add(g); }
        var spawns = new List<int>(); while (spawns.Count < 16) { int s = r2.Next(256 * 256); if (big.Walkable(s)) spawns.Add(s); }
        foreach (int agents in new[] { 10, 50, 100, 500 })
        {
            var sw = Stopwatch.StartNew();
            for (int a = 0; a < agents; a++) Pathfinders.Fast(big, spawns[a % spawns.Count], goals[a % goals.Count], true, new List<int>());
            sw.Stop();
            sb2.AppendLine($"{agents},AStar_no_cache,{F(sw.Elapsed.TotalMilliseconds)},0,{agents}");
            var cache = new PathCache();
            sw.Restart();
            for (int a = 0; a < agents; a++) cache.Get(big, spawns[a % spawns.Count], goals[a % goals.Count]);
            sw.Stop();
            sb2.AppendLine($"{agents},AStar_path_cache,{F(sw.Elapsed.TotalMilliseconds)},{cache.Hits},{cache.Misses}");
            yield return null;
        }
        File.WriteAllText(Path.Combine(outputDir, "agents.csv"), sb2.ToString());
        UnityEngine.Debug.Log("LAB4 DONE\n" + sb + "\n" + sb2);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    static void Capture(string file)
    {
        var cam = Camera.main; var rt = new RenderTexture(800, 800, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(800, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 800, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null;
    }
}
