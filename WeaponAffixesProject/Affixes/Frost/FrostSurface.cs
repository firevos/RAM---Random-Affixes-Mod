using System.Collections.Generic;
using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

// Lives on the game's registered particle attachment. Removing the buff destroys this
// component together with the falling particles, restoring the original body rendering.
public sealed class FrostSurface : MonoBehaviour
{
    private static readonly Color BodyTint = new(0.68f, 0.86f, 1f, 1f);
    private static readonly string[] ColorProperties = { "_Color", "_BaseColor", "_TintColor", "_AlbedoColor", "_DiffuseColor", "_Tint" };
    private static readonly string[] AlbedoProperties = { "_Albedo", "_MainTex", "_BaseMap", "_BaseColorMap", "_DiffuseTex", "_Diffuse", "_ColorMap", "_AlbedoMap" };

    private readonly List<TintedMaterial> tinted = new();
    private readonly Dictionary<Texture, Texture2D> tintedTextures = new();
    private GameObject crystalObject;
    private Mesh crystalMesh;

    internal void Initialize(EntityAlive zombie, ParticleSystem fallingParticles)
    {
        // Include all body LODs, even if a renderer is currently inactive.
        foreach (SkinnedMeshRenderer renderer in zombie.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            Tint(renderer);

        SkinnedMeshRenderer source = fallingParticles.shape.skinnedMeshRenderer;
        if (!source)
            return;

        crystalMesh = FrostCrystalMesh.CreateSurface(source, FrostParticles.CrystalMesh);
        if (!crystalMesh)
            return;
        crystalObject = new GameObject("RAM surface ice crystals");
        crystalObject.layer = source.gameObject.layer;
        crystalObject.transform.SetParent(source.transform, false);

        // Share the zombie's skeleton and bind poses so the crystals remain rooted in
        // the skin during animation. Only the new crystal geometry is rendered here.
        var skin = crystalObject.AddComponent<SkinnedMeshRenderer>();
        skin.bones = source.bones;
        skin.rootBone = source.rootBone;
        skin.quality = source.quality;
        skin.sharedMesh = crystalMesh;
        skin.sharedMaterial = FrostParticles.SurfaceMaterial;
        skin.localBounds = source.localBounds;
    }

    private void Tint(Renderer renderer)
    {
        Material[] materials = renderer.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (!material)
                continue;

            var original = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(original, i);
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block, i);
            if (block.isEmpty)
                renderer.GetPropertyBlock(block);

            // Some zombie shaders have no effective diffuse color multiplier. Recolor
            // their albedo texture instead, while retaining the original shader, cutout,
            // normal maps, dismemberment parameters and the original shared material.
            if (!TryTintAlbedo(material, block))
            {
                string property = System.Array.Find(ColorProperties, material.HasProperty);
                if (property == null)
                    continue;
                Color previous = block.HasColor(property) ? block.GetColor(property) : material.GetColor(property);
                Color frozen = Color.Lerp(previous, BodyTint, 0.75f);
                frozen.a = previous.a;
                block.SetColor(property, frozen);
            }
            ApplyCrystalShine(material, block);
            renderer.SetPropertyBlock(block, i);
            tinted.Add(new TintedMaterial(renderer, i, original));
        }
    }

    private static void ApplyCrystalShine(Material material, MaterialPropertyBlock block)
    {
        // The character shaders differ between zombie models. Only override parameters
        // present on the actual material and let its existing normal and detail maps
        // control the shape of the icy light reflections.
        if (material.HasFloat("_Smoothness"))
            block.SetFloat("_Smoothness", 0.78f);
        if (material.HasFloat("_Glossiness"))
            block.SetFloat("_Glossiness", 0.78f);
        if (material.HasFloat("_GlossMapScale"))
            block.SetFloat("_GlossMapScale", 1f);
        if (material.HasFloat("_Roughness"))
            block.SetFloat("_Roughness", 0.22f);
        if (material.HasFloat("_Metallic"))
            block.SetFloat("_Metallic", 0f);
        if (material.HasFloat("_SpecularIntensity"))
            block.SetFloat("_SpecularIntensity", 1f);
        if (material.HasFloat("_SpecularStrength"))
            block.SetFloat("_SpecularStrength", 1f);

        var highlight = new Color(0.17f, 0.22f, 0.26f, 1f);
        if (material.HasColor("_SpecColor"))
            block.SetColor("_SpecColor", highlight);
        if (material.HasColor("_SpecularColor"))
            block.SetColor("_SpecularColor", highlight);
    }

    private bool TryTintAlbedo(Material material, MaterialPropertyBlock block)
    {
        foreach (string property in AlbedoProperties)
        {
            if (!material.HasTexture(property))
                continue;
            Texture original = block.HasTexture(property) ? block.GetTexture(property) : material.GetTexture(property);
            if (original is not Texture2D || original.width <= 4 || original.height <= 4)
                continue;

            if (!tintedTextures.TryGetValue(original, out Texture2D tintedTexture))
            {
                tintedTexture = FrostAlbedo.Create(original);
                if (!tintedTexture)
                    continue;
                tintedTextures.Add(original, tintedTexture);
            }
            block.SetTexture(property, tintedTexture);
            return true;
        }
        return false;
    }

    private void OnDestroy()
    {
        foreach (TintedMaterial entry in tinted)
        {
            if (entry.Renderer)
                entry.Renderer.SetPropertyBlock(entry.Original.isEmpty ? null : entry.Original, entry.MaterialIndex);
        }
        foreach (Texture2D texture in tintedTextures.Values)
            Destroy(texture);
        if (crystalObject)
            Destroy(crystalObject);
        if (crystalMesh)
            Destroy(crystalMesh);
    }

    private sealed class TintedMaterial
    {
        internal readonly Renderer Renderer;
        internal readonly int MaterialIndex;
        internal readonly MaterialPropertyBlock Original;

        internal TintedMaterial(Renderer renderer, int materialIndex, MaterialPropertyBlock original)
        {
            Renderer = renderer;
            MaterialIndex = materialIndex;
            Original = original;
        }
    }
}
