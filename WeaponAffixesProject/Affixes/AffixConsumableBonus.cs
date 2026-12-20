using HarmonyLib;

namespace WeaponAffixesProject.Affixes;

internal static class AffixConsumableBonus
{
    private const string AffixTag = "consumablebonus";
    private const string FoodAmount = "$foodAmountAdd";
    private const string WaterAmount = "$waterAmountAdd";
    private const string FoodHealthAmount = "foodHealthAmount";
    private static readonly float[] Bonuses = { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f, 0.30f, 0.50f };

    private static Consumption Capture(EntityAlive entity)
    {
        if (entity is not EntityPlayer player || player.isEntityRemote)
            return default;

        float bonus = 0f;
        foreach (int tier in AffixUtils.GetAllAffixesFromArmor(player, AffixTag))
            bonus += Bonuses[tier - 1];

        return bonus > 0f ? new Consumption(player, bonus) : default;
    }

    private readonly struct Consumption
    {
        private readonly EntityBuffs buffs;
        private readonly float bonus;
        private readonly float foodBefore;
        private readonly float waterBefore;
        private readonly float healthBefore;

        internal Consumption(EntityPlayer player, float bonus)
        {
            buffs = player.Buffs;
            this.bonus = bonus;
            foodBefore = buffs.GetCustomVar(FoodAmount);
            waterBefore = buffs.GetCustomVar(WaterAmount);
            healthBefore = buffs.GetCustomVar(FoodHealthAmount);
        }

        internal void Apply()
        {
            if (buffs == null)
                return;

            AddBonus(FoodAmount, foodBefore);
            AddBonus(WaterAmount, waterBefore);
            AddBonus(FoodHealthAmount, healthBefore);
        }

        private void AddBonus(string name, float before)
        {
            // These counters also contain unfinished recovery from previous consumables.
            float current = buffs.GetCustomVar(name);
            float gained = current - before;
            if (current > 0f && gained > 0f)
                buffs.SetCustomVar(name, gained * bonus, true, CVarOperation.add);
        }
    }

    [HarmonyPatch(typeof(ItemActionEat), nameof(ItemActionEat.consume))]
    private static class AnimatedConsumption
    {
        private static void Prefix(ItemActionData _actionData, out Consumption __state)
        {
            __state = _actionData is ItemActionEat.MyInventoryData data && data.bEatingStarted
                ? Capture(data.invData.holdingEntity)
                : default;
        }

        private static void Postfix(Consumption __state) => __state.Apply();
    }

    [HarmonyPatch(typeof(ItemActionEat), nameof(ItemActionEat.ExecuteInstantAction))]
    private static class InstantConsumption
    {
        private static void Prefix(EntityAlive ent, out Consumption __state) => __state = Capture(ent);

        private static void Postfix(bool __result, Consumption __state)
        {
            if (__result)
                __state.Apply();
        }
    }
}
