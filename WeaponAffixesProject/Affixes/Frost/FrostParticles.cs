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
        SurfaceMaterial = CreateMaterial(shader, new Color(0.26f, 0.48f, 0.73f));
        var flakeMaterial = CreateMaterial(shader, new Color(0.34f, 0.57f, 0.8f));
        CreateEmitter(prefab, CrystalMesh, flakeMaterial);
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
            material.SetFloat("_Metallic", 0.24f);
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
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
        main.startSpeed = 0f;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = main.startRotationX;
        main.startRotationZ = main.startRotationX;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        // The attachment is created before the renderer is visible to the camera.
        // Keep the frost populated when it first enters view.
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = 240;
        var emission = particles.emission;
        emission.rateOverTime = 35f;
        var velocity = particles.velocityOverLifetime;
        velocity.space = ParticleSystemSimulationSpace.World;
        // Unity requires the velocity curves to use the same mode on every axis.
        velocity.x = 0f;
        velocity.y = -0.5f;
        velocity.z = 0f;
        velocity.enabled = true;
        var shape = particles.shape;
        // Vanilla AttachParticleEffectToEntity replaces this placeholder with the target
        // skinned renderer (or MeshRenderer) and starts each particle system.
        shape.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
        shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
        shape.useMeshColors = false;
        shape.normalOffset = 0f;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        renderer.sharedMaterial = material;
    }
}
