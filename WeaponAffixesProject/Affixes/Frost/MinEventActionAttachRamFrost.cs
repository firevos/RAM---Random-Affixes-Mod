namespace WeaponAffixesProject.Affixes.Frost;

public sealed class MinEventActionAttachRamFrost : MinEventActionAttachParticleEffectToEntity
{
    public override bool CanExecute(MinEventTypes eventType, MinEventParams eventParams)
    {
        if (GameManager.IsDedicatedServer || eventParams.Self == null)
            return false;

        // The base action owns parenting, mesh binding, particle registration and playback.
        goToInstantiate = FrostParticles.GetPrefab();
        return base.CanExecute(eventType, eventParams);
    }

    public override void Execute(MinEventParams eventParams)
    {
        base.Execute(eventParams);
        EntityAlive zombie = eventParams.Self;
        var attachment = GameUtils.FindDeepChild(zombie.transform, cParticlePrefix + FrostParticles.ParticleName);
        if (!attachment || attachment.GetComponent<FrostSurface>())
            return;

        var particles = attachment.GetComponentInChildren<UnityEngine.ParticleSystem>();
        if (particles)
            attachment.gameObject.AddComponent<FrostSurface>().Initialize(zombie, particles);
    }
}
