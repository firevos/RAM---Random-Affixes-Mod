using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class FrostParticles
{
    internal const string ParticleName = "p_ramFrost";
    private static GameObject prefab;
    private static bool shaderUnavailable;
    internal static Mesh CrystalMesh { get; private set; }
    internal static Material SurfaceMaterial { get; private set; }

    internal static GameObject GetPrefab()
    {
        if (prefab || shaderUnavailable || GameManager.IsDedicatedServer)
            return prefab;

        Shader shader = Shader.Find("Game Particles/Standard Surface");
        if (!shader)
            shader = LoadManager.LoadAssetFromAddressables<Shader>(
                "Assets/Shaders/GameParticleStandardSurface.shader", null, null, false, true, false).Asset;
        if (!shader || !shader.isSupported)
            shader = Shader.Find("Standard");
        if (!shader || !shader.isSupported)
        {
            shaderUnavailable = true;
            Log.Warning("[RAM] No supported shader was found for frost particles.");
            return null;
        }

        // Keep a single inactive template across worlds. Its active child can be instantiated
        // by the vanilla particle action just as it would instantiate p_onFire.
        var template = new GameObject("RAM Frost Particle Template");
        template.SetActive(false);
        Object.DontDestroyOnLoad(template);
        prefab = new GameObject(ParticleName);
        prefab.transform.SetParent(template.transform, false);

        CrystalMesh = FrostCrystalMesh.CreateCluster();
        SurfaceMaterial = CreateMaterial(shader, new Color(0.59f, 0.85f, 0.98f));
        var flakeMaterial = CreateMaterial(shader, new Color(0.78f, 0.94f, 1f));
        CreateEmitter(prefab, CrystalMesh, flakeMaterial);
        CreateVapor(prefab);
        return prefab;
    }

    private static Material CreateMaterial(Shader shader, Color color)
    {
        var material = new Material(shader) { name = "RAM frost crystal" };
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        if (material.HasProperty("_TintColor"))
            material.SetColor("_TintColor", color);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.98f);
        if (material.HasFloat("_Smoothness"))
            material.SetFloat("_Smoothness", 0.98f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0.04f);
        return material;
    }

    private static void CreateEmitter(GameObject parent, Mesh mesh, Material material)
    {
        var emitter = new GameObject("Falling ice");
        emitter.transform.SetParent(parent.transform, false);
        var particles = emitter.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.78f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.009f, 0.029f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.42f);
        main.gravityModifier = 0.21f;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = main.startRotationX;
        main.startRotationZ = main.startRotationX;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;
        main.duration = 60f;
        var emission = particles.emission;
        emission.rateOverTime = 19f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)32) });
        var spin = particles.rotationOverLifetime;
        spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
        spin.enabled = true;
        var size = particles.sizeOverLifetime;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        size.enabled = true;
        BindSurface(particles);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        renderer.sharedMaterial = material;
    }

    private static void CreateVapor(GameObject parent)
    {
        // Only use a known alpha-blended shader. An opaque fallback draws squares.
        Shader shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (!shader || !shader.isSupported)
            shader = Shader.Find("Sprites/Default");
        if (!shader || !shader.isSupported)
            return;

        const int resolution = 64;
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true)
        {
            name = "RAM cold vapor", wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            float u = (x + 0.5f) / resolution;
            float v = (y + 0.5f) / resolution;
            float edge = Mathf.Max(0f, 1f - 4f * ((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)));
            float cloud = Mathf.PerlinNoise(u * 5f, v * 5f) + 0.35f * Mathf.PerlinNoise(u * 13f, v * 13f);
            texture.SetPixel(x, y, new Color(0.69f, 0.88f, 1f, edge * edge * cloud));
        }
        texture.Apply(true, true);

        var vapor = new GameObject("Cold vapor");
        vapor.transform.SetParent(parent.transform, false);
        var particles = vapor.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.64f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.09f, 0.26f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.1f);
        main.gravityModifier = 0.055f;
        main.maxParticles = 40;
        var emission = particles.emission;
        emission.rateOverTime = 30f;
        var size = particles.sizeOverLifetime;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.32f, 1f, 1f));
        size.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.24f), new GradientAlphaKey(0f, 1f) });
        var fade = particles.colorOverLifetime;
        fade.color = gradient;
        fade.enabled = true;
        BindSurface(particles);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = new Material(shader) { name = "RAM vapor", mainTexture = texture };
    }

    private static void BindSurface(ParticleSystem particles)
    {
        var shape = particles.shape;
        // Vanilla AttachParticleEffectToEntity replaces this placeholder with the target
        // skinned renderer (or MeshRenderer) and starts each particle system.
        shape.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
        shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
        shape.useMeshColors = false;
        shape.normalOffset = 0.01f;
    }
}
