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

            // Re-map the underlying luminosity to a lighter ice blue while preserving
            // clothing detail and texture alpha. Small pale facets remain visible even
            // on surfaces whose shaders have little specular response.
            Color32[] pixels = result.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                int luminance = (54 * pixel.r + 183 * pixel.g + 19 * pixel.b) >> 8;
                // Lift the darkest parts of the original texture as well, so dark
                // clothing and skin read as a pale layer of ice.
                float brightness = 100f + luminance * 0.60f;
                float red = brightness * 0.68f;
                float green = brightness * 0.86f;
                float blue = brightness;

                int x = i % width;
                int y = i / width;
                uint facet = unchecked((uint)((x / 5) * 73856093 ^ (y / 5) * 19349663));
                facet = unchecked((facet ^ (facet >> 13)) * 1274126177u);
                int distance = Mathf.Abs(x % 5 - 2) + Mathf.Abs(y % 5 - 2);
                if ((facet & 255) < 24 && distance <= 2)
                {
                    float shine = 0.94f - distance * 0.30f;
                    red = Mathf.Lerp(red, 230f, shine);
                    green = Mathf.Lerp(green, 248f, shine);
                    blue = Mathf.Lerp(blue, 255f, shine);
                }

                pixels[i] = new Color32((byte)red, (byte)green, (byte)blue, pixel.a);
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
