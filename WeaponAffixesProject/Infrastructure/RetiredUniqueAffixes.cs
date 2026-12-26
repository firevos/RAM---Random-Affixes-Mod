using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace WeaponAffixesProject;

// Before RAM-79 these modifiers were serialized in both regular and dedicated
// slots. Keep only their save-mapping identities, without registering any items.
internal static class RetiredUniqueAffixes
{
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "uniqueAffixModReloadSpeedDouble",
        "uniqueAffixModBleedOnSelf",
        "uniqueAffixModPTSD",
        "uniqueAffixModReducedMovement",
        "uniqueAffixModPermadeath1",
        "uniqueAffixModReducedArmor"
    };

    private static bool IsRetiredId(int id)
    {
        NameIdMapping mapping = ItemClass.nameIdMapping;
        return mapping?.idsToNames != null && id > 0 && id < mapping.idsToNames.Length &&
            Names.Contains(mapping.GetNameForId(id));
    }

    // Keep retired IDs out of the allocator so a future item cannot inherit
    // a deleted modifier's save ID while existing saves still refer to it.
    [HarmonyPatch(typeof(ItemClass), nameof(ItemClass.assignLeftOverItems))]
    private static class ReserveRetiredIds
    {
        private static void Prefix(bool[] _usedIds)
        {
            NameIdMapping mapping = ItemClass.nameIdMapping;
            if (mapping == null)
                return;

            foreach (string name in Names)
            {
                int id = mapping.GetIdForName(name);
                if (id > 0 && id < _usedIds.Length && IsRetiredId(id))
                    _usedIds[id] = true;
            }
        }
    }

    private static bool IsSerializedModifier(ItemClass itemClass, ItemValue item) =>
        itemClass is ItemClassModifier || (itemClass == null && IsRetiredId(item.type));

    [HarmonyPatch(typeof(ItemValue), nameof(ItemValue.ReadData))]
    private static class ReadRetiredModifier
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            int check = code.FindIndex(i => i.opcode == OpCodes.Isinst && Equals(i.operand, typeof(ItemClassModifier)));
            if (check < 0 || check + 1 >= code.Count ||
                (code[check + 1].opcode != OpCodes.Brtrue && code[check + 1].opcode != OpCodes.Brtrue_S))
                throw new InvalidOperationException("RAM could not locate the saved modifier format check.");

            // ReadData skips nested slot arrays for modifiers. Use the same
            // layout for retired modifiers, whose ItemClass is no longer present.
            code[check].opcode = OpCodes.Ldarg_0;
            code[check].operand = null;
            code.Insert(check + 1, new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(RetiredUniqueAffixes), nameof(IsSerializedModifier))));
            return code;
        }

        private static void Postfix(ItemValue __instance)
        {
            // The complete record has been consumed. Clear just this slot;
            // its parent item and neighboring affixes retain their saved values.
            if (__instance.ItemClass == null && IsRetiredId(__instance.type))
                __instance.ResetFields();
        }
    }
}
