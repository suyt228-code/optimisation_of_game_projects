using System.Collections.Generic;

/// <summary>Grid-based storage of obstacles: flat bool array (cache friendly) + precomputed neighbour lists.</summary>
public class GridMap
{
    public readonly int Width, Height;
    public readonly bool[] Blocked;          // index = y * Width + x
    public int[][] Neighbours;               // precomputed adjacency (data preparation step)

    public GridMap(int w, int h, float density, int seed)
    {
        Width = w; Height = h; Blocked = new bool[w * h];
        var rnd = new System.Random(seed);
        for (int i = 0; i < Blocked.Length; i++) Blocked[i] = rnd.NextDouble() < density;
        // maze-like walls with gaps
        for (int x = 4; x < w; x += 8)
            for (int y = 0; y < h; y++) if (rnd.Next(10) != 0) Blocked[y * w + x] = true;
        Blocked[0] = false; Blocked[w * h - 1] = false;
    }

    /// Demo helper: picks the first seed whose corner-to-corner route exists.
    public static GridMap CreateSolvable(int size, float density, int seed)
    {
        while (true)
        {
            var m = new GridMap(size, size, density, seed++); m.Precompute();
            if (Pathfinders.Fast(m, 0, size * size - 1, true).Found) return m;
        }
    }

    public int Index(int x, int y) => y * Width + x;
    public bool Walkable(int i) => !Blocked[i];

    /// Preprocessing: build neighbour lists once so the search loop does no bounds/obstacle checks.
    public void Precompute()
    {
        Neighbours = new int[Width * Height][];
        var tmp = new List<int>(4);
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                tmp.Clear();
                if (Blocked[Index(x, y)]) { Neighbours[Index(x, y)] = new int[0]; continue; }
                if (x > 0 && !Blocked[Index(x - 1, y)]) tmp.Add(Index(x - 1, y));
                if (x < Width - 1 && !Blocked[Index(x + 1, y)]) tmp.Add(Index(x + 1, y));
                if (y > 0 && !Blocked[Index(x, y - 1)]) tmp.Add(Index(x, y - 1));
                if (y < Height - 1 && !Blocked[Index(x, y + 1)]) tmp.Add(Index(x, y + 1));
                Neighbours[Index(x, y)] = tmp.ToArray();
            }
    }
}

/// <summary>Binary min-heap keyed by float priority (O(log n) push/pop).</summary>
public class MinHeap
{
    int[] items = new int[256]; float[] keys = new float[256]; int count;
    public int Count => count;
    public void Clear() { count = 0; }
    public void Push(int item, float key)
    {
        if (count == items.Length) { System.Array.Resize(ref items, count * 2); System.Array.Resize(ref keys, count * 2); }
        int i = count++;
        while (i > 0) { int p = (i - 1) >> 1; if (keys[p] <= key) break; items[i] = items[p]; keys[i] = keys[p]; i = p; }
        items[i] = item; keys[i] = key;
    }
    public int Pop()
    {
        int top = items[0]; count--;
        int it = items[count]; float k = keys[count]; int i = 0;
        while (true)
        {
            int c = 2 * i + 1; if (c >= count) break;
            if (c + 1 < count && keys[c + 1] < keys[c]) c++;
            if (keys[c] >= k) break;
            items[i] = items[c]; keys[i] = keys[c]; i = c;
        }
        items[i] = it; keys[i] = k; return top;
    }
}
