using UnityEngine;

// Backup textures generated in code, used only if the PNGs in Resources/JIGOKU can't be loaded.
// Tileable (they wrap around seamlessly).
public static class JigokuProcTex
{
    const int N = 256;

    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / 4294967295f;
        }
    }

    // tileable value noise, 'cells' per texture
    static float Noise(float u, float v, int cells, int seed)
    {
        float x = u * cells, y = v * cells;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int X0 = ((x0 % cells) + cells) % cells, Y0 = ((y0 % cells) + cells) % cells;
        int X1 = (X0 + 1) % cells, Y1 = (Y0 + 1) % cells;
        float a = Mathf.Lerp(Hash(X0, Y0, seed), Hash(X1, Y0, seed), fx);
        float b = Mathf.Lerp(Hash(X0, Y1, seed), Hash(X1, Y1, seed), fx);
        return Mathf.Lerp(a, b, fy);
    }

    static float Fbm(float u, float v, int seed)
    {
        float s = 0, amp = 0.5f; int c = 4;
        for (int o = 0; o < 4; o++) { s += Noise(u, v, c, seed + o) * amp; amp *= 0.5f; c *= 2; }
        return s;
    }

    // distance to the nearest crack (Voronoi cell edge), tileable
    static float Crack(float u, float v, int cells, int seed)
    {
        float x = u * cells, y = v * cells;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        float d1 = 9, d2 = 9;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = ((gx % cells) + cells) % cells, wy = ((gy % cells) + cells) % cells;
                float px = gx + Hash(wx, wy, seed), py = gy + Hash(wx, wy, seed + 7);
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
            }
        return (d2 - d1) / cells;
    }

    public static Texture2D LavaRockAlbedo() => Make((u, v) =>
    {
        float c = Crack(u + Fbm(u, v, 3) * 0.04f, v + Fbm(v, u, 4) * 0.04f, 5, 11);
        float seam = Mathf.Clamp01(1 - c / 0.012f);
        float rock = 0.16f + 0.12f * Fbm(u, v, 1);
        Color dark = new Color(rock * 0.55f, rock * 0.36f, rock * 0.32f);
        return Color.Lerp(dark, new Color(0.45f, 0.1f, 0.02f), seam);
    }, "jigoku_lavarock_albedo (generated)");

    public static Texture2D LavaRockVeins() => Make((u, v) =>
    {
        float c = Crack(u + Fbm(u, v, 3) * 0.04f, v + Fbm(v, u, 4) * 0.04f, 5, 11);
        float g = Mathf.Clamp01(1 - c / 0.012f);
        return new Color(g, g, g);
    }, "jigoku_lavarock_veins (generated)");

    public static Texture2D LavaNoise() => Make((u, v) =>
    {
        float n = Mathf.Clamp01(Fbm(u, v, 41) * 1.3f - Mathf.Abs(Fbm(v, u, 42) - 0.5f) * 0.8f);
        return new Color(n, n, n);
    }, "jigoku_lava_noise (generated)");

    public static Texture2D MazeStoneAlbedo() => Make((u, v) =>
    {
        int rows = 8; float row = Mathf.Floor(v * rows);
        float off = (row % 2) * 0.125f;
        float bx = Mathf.Repeat(u + off, 0.25f) * 4f, by = Mathf.Repeat(v * rows, 1f);
        float mortar = Mathf.Clamp01(Mathf.Min(Mathf.Min(bx, 1 - bx) * 4f, Mathf.Min(by, 1 - by) * 4f) / 0.25f);
        float s = (0.18f + 0.08f * Fbm(u, v, 21) + 0.04f * Hash((int)row, Mathf.FloorToInt((u + off) * 4), 5)) * (0.45f + 0.55f * mortar);
        return new Color(s * 0.9f, s * 0.95f, s * 1.05f);
    }, "jigoku_mazestone_albedo (generated)");

    public static Texture2D MazeStoneVeins() => Make((u, v) =>
    {
        float c = Crack(u, v, 6, 31);
        float mask = Mathf.Clamp01(Fbm(u, v, 32) * 2f - 0.9f);
        float g = Mathf.Clamp01(1 - c / 0.006f) * mask;
        return new Color(g, g, g);
    }, "jigoku_mazestone_veins (generated)");

    static Texture2D Make(System.Func<float, float, Color> f, string name)
    {
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = f((x + 0.5f) / N, (y + 0.5f) / N);
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }
}
