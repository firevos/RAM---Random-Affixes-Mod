using System.Collections.Generic;

namespace WeaponAffixesProject.Affixes.Frost;

public sealed class ConsoleCmdRamFrost : ConsoleCmdAbstract
{
    private static readonly FastTags<TagGroup.Global> ZombieTag = FastTags<TagGroup.Global>.GetTag("zombie");

    public override string[] getCommands() => new[] { "ramfrost" };
    public override string getDescription() => "Applies RAM frost to a zombie for 20 seconds.";
    public override string getHelp() => "Usage: ramfrost <zombie entity ID>\nUse 'le' to list entity IDs.";

    public override void Execute(List<string> parameters, CommandSenderInfo senderInfo)
    {
        if (parameters.Count != 1 || !int.TryParse(parameters[0], out int entityId))
        {
            SdtdConsole.Instance.Output(getHelp());
            return;
        }

        if (GameManager.Instance?.World?.GetEntity(entityId) is not EntityAlive zombie ||
            !zombie.HasAnyTags(ZombieTag) || zombie.IsDead())
        {
            SdtdConsole.Instance.Output("No living zombie with that entity ID exists in the world.");
            return;
        }

        if (zombie.Buffs.HasBuff("buffIsOnFire"))
        {
            SdtdConsole.Instance.Output("Frost cannot take hold while the zombie is on fire.");
            return;
        }

        EntityBuffs.BuffStatus result = zombie.Buffs.AddBuff(FrostDamage.BuffName);
        SdtdConsole.Instance.Output($"RAM frost on entity {entityId}: {result}");
    }
}
