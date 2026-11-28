using System.Collections.Generic;

/// <summary>
/// Strategy-map grid with terrain costs and 8-directional movement.
/// Terrain: 0 = grass (cost 1), 1 = sand (2), 2 = swamp (5), 3 = water (impassable).
/// Costs and neighbour lists are prepared once (data preparation) so the search loop only reads arrays.
/// </summary>
public sealed class TerrainGrid
{
    public readonly int W, H;
    public readonly byte[] Terrain;
    public readonly float[] Cost;              // movement cost to ENTER a cell (precomputed)
    public int[][] Neighbours;                 // up to 8 passable neighbours per cell
    public float[][] StepCost;                 // matching step costs (diagonal = sqrt(2) * cost)
    static readonly float[] TerrainCost = { 1f, 2f, 5f, float.PositiveInfinity };

    public TerrainGrid(int w, int h, int seed)
    {
        W = w; H = h; Terrain = new byte[w * h]; Cost = new float[w * h];
        var rnd = new System.Random(seed);
        // value-noise style blobs: lakes, swamps, deserts
        for (int i = 0; i < w * h; i++) Terrain[i] = 0;
        int blobs = w * h / 180;
        for (int b = 0; b < blobs; b++)
        {
            int cx = rnd.Next(w), cy = rnd.Next(h), r = rnd.Next(2, 7); byte t = (byte)(1 + rnd.Next(3));
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (x >= 0 && y >= 0 && x < w && y < h && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Terrain[y * w + x] = t;
        }
        Terrain[0] = 0; Terrain[w * h - 1] = 0;
        for (int i = 0; i < w * h; i++) Cost[i] = TerrainCost[Terrain[i]];
    }

    public bool Passable(int i) => Terrain[i] != 3;

    public void Prepare()
    {
        Neighbours = new int[W * H][]; StepCost = new float[W * H][];
        var n = new List<int>(8); var c = new List<float>(8);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                n.Clear(); c.Clear(); int i = y * W + x;
                if (Passable(i))
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                            int j = ny * W + nx; if (!Passable(j)) continue;
                            // no corner cutting through water
                            if (dx != 0 && dy != 0 && (!Passable(y * W + nx) || !Passable(ny * W + x))) continue;
                            n.Add(j); c.Add(Cost[j] * (dx != 0 && dy != 0 ? 1.41421356f : 1f));
                        }
                Neighbours[i] = n.ToArray(); StepCost[i] = c.ToArray();
            }
    }

    /// Octile distance: admissible heuristic for 8-directional movement with minimum cell cost 1.
    public float Octile(int a, int b)
    {
        int dx = System.Math.Abs(a % W - b % W), dy = System.Math.Abs(a / W - b / W);
        return (dx + dy) + (1.41421356f - 2f) * System.Math.Min(dx, dy);
    }
}
