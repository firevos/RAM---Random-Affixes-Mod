using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace WeaponAffixesProject;

internal static class WildernessStatRefresh
{
    private sealed class State
    {
        internal Vector2Int Position;
        internal bool Wilderness;
        internal bool Initialized;
    }

    private static readonly ConditionalWeakTable<XUiC_CharacterFrameWindow, State> States = new();

    [HarmonyPatch(typeof(XUiC_CharacterFrameWindow), nameof(XUiC_CharacterFrameWindow.Update))]
    private static class UpdateStat
    {
        private static void Postfix(XUiC_CharacterFrameWindow __instance)
        {
            var player = GameManager.Instance?.myEntityPlayerLocal;
            if (player?.world == null)
                return;

            var state = States.GetOrCreateValue(__instance);
            var position = new Vector2Int(Mathf.FloorToInt(player.position.x), Mathf.FloorToInt(player.position.z));
            if (state.Initialized && state.Position == position)
                return;

            bool wilderness = !LocationLootStageBonuses.IsOnPoiTile(player.world, player.position);
            bool refresh = !state.Initialized || state.Wilderness != wilderness;
            state.Position = position;
            state.Wilderness = wilderness;
            state.Initialized = true;
            if (refresh)
                __instance.RefreshBindings();
        }
    }

    [HarmonyPatch(typeof(XUiC_CharacterFrameWindow), nameof(XUiC_CharacterFrameWindow.OnClose))]
    private static class CloseStat
    {
        private static void Postfix(XUiC_CharacterFrameWindow __instance) => States.Remove(__instance);
    }
}
