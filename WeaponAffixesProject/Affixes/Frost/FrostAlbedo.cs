using System;
using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class FrostAlbedo
{
    private const int MaximumSize = 1024;

    internal static Texture2D Create(Texture original)
    {
        // The game's imported albedo textures are often compressed or unreadable. A
        // temporary render target provides a readable copy without changing the source.
        float scale = Mathf.Min(1f, (float)MaximumSize / Mathf.Max(original.width, original.height));
        int width = Mathf.Max(1, Mathf.RoundToInt(original.width * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(original.height * scale));
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = null;
        Texture2D result = null;
        try
        {
            target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(original, target);
            RenderTexture.active = target;
            result = new Texture2D(width, height, TextureFormat.RGBA32, true, false)
            {
                name = "RAM frost albedo",
                wrapMode = original.wrapMode,
                filterMode = original.filterMode,
                anisoLevel = original.anisoLevel
            };
            result.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);

            // Keep the darkest folds visible beneath translucent blue ice. Powder
            // scatters more light on the ridges, while clear patches retain color.
            Color32[] pixels = result.GetPixels32();
            byte[] pattern = FrostPattern.Coverage;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                Color32 pixel = pixels[i];
                int light = (54 * pixel.r + 183 * pixel.g + 19 * pixel.b) >> 8;
                int frost = pattern[(y % FrostPattern.Size) * FrostPattern.Size + x % FrostPattern.Size];
                int scatter = frost * (155 + (light >> 1)) >> 8;
                int shade = light >> 1;
                int red = 12 + shade + (pixel.r >> 2);
                int green = 45 + shade + (pixel.g >> 2);
                int blue = 76 + shade + (pixel.b >> 2);
                pixels[i] = new Color32(
                    (byte)(red + ((244 - red) * scatter >> 8)),
                    (byte)(green + ((253 - green) * scatter >> 8)),
                    (byte)(blue + ((255 - blue) * scatter >> 8)), pixel.a);
            }
            result.SetPixels32(pixels);
            result.Apply(true, true);
            return result;
        }
        catch (Exception exception)
        {
            if (result)
                UnityEngine.Object.Destroy(result);
            Log.Warning("[RAM] Could not create frost albedo: " + exception.Message);
            return null;
        }
        finally
        {
            RenderTexture.active = previous;
            if (target)
                RenderTexture.ReleaseTemporary(target);
        }
    }
}
