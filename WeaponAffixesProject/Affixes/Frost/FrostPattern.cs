using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

// Bake once, then reuse the same coverage field for every skin and clothing atlas.
internal static class FrostPattern
{
    internal const int Size = 512;
    internal static readonly byte[] Coverage = Create();

    private static byte[] Create()
    {
        var mask = new byte[Size * Size];
        var random = new System.Random(5501);
        var noise = new float[Size * Size];
        for (int i = 0; i < noise.Length; i++)
            noise[i] = (float)random.NextDouble();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            // Broad clear areas, broken powder edges and individual grains.
            float cloud = 0.53f * Noise(noise, x, y, 4) + 0.26f * Noise(noise, x, y, 8)
                + 0.14f * Noise(noise, x, y, 32) + 0.07f * Noise(noise, x, y, 128);
            float grain = (float)random.NextDouble();
            float powder = Mathf.SmoothStep(0f, 1f, (cloud - 0.38f + 0.08f * (grain - 0.5f)) * 4.5f);
            mask[y * Size + x] = (byte)(powder * (165 + 56 * grain));
        }

        // Wind-blown fans share a growth direction locally. Their finer branches
        // meet the central spine at the characteristic 60 degree angle of ice.
        for (int i = 0; i < 32; i++)
        {
            var root = new Vector2(random.Next(Size), random.Next(Size));
            float angle = (float)random.NextDouble() * 2f * Mathf.PI;
            for (int j = -1; j <= 1; j++)
                Grow(mask, random, root, angle + j * 0.82f, random.Next(35, 91), 2);
        }
        return mask;
    }

    private static float Noise(float[] noise, int x, int y, int frequency)
    {
        int cell = Size / frequency;
        int left = x / cell * cell;
        int top = y / cell * cell;
        int right = (left + cell) % Size;
        int bottom = (top + cell) % Size;
        float u = Mathf.SmoothStep(0f, 1f, (float)(x - left) / cell);
        float v = Mathf.SmoothStep(0f, 1f, (float)(y - top) / cell);
        return Mathf.Lerp(
            Mathf.Lerp(noise[top * Size + left], noise[top * Size + right], u),
            Mathf.Lerp(noise[bottom * Size + left], noise[bottom * Size + right], u), v);
    }

    private static void Grow(byte[] mask, System.Random random, Vector2 point, float angle, int length, int depth)
    {
        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        int nextBranch = random.Next(2, 6);
        for (int step = 0; step < length; step++)
        {
            point += direction;
            int x = Mathf.RoundToInt(point.x);
            int y = Mathf.RoundToInt(point.y);
            int radius = depth + 1;
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int index = ((y + dy) & (Size - 1)) * Size + ((x + dx) & (Size - 1));
                int value = 195 + depth * 30 - (dx * dx + dy * dy) * (75 - depth * 24);
                if (value > mask[index])
                    mask[index] = (byte)value;
            }

            if (depth == 0 || step < nextBranch)
                continue;
            nextBranch += random.Next(3, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                int branch = (int)((length - step) * (0.18 + random.NextDouble() * 0.33));
                if (branch > 2)
                    Grow(mask, random, point, angle + side * Mathf.PI / 3f, branch, depth - 1);
            }
        }
    }
}
