using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class AbsoluteZeroFreeze
{
    private static bool IsFrozen(EntityAlive entity) => AffixCryomancer.IsFrozen(entity);

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.updateTasks))]
    private static class StopAI
    {
        private static bool Prefix(EntityAlive __instance)
        {
            if (!IsFrozen(__instance))
                return true;

            // Preserve the despawn check while suspending navigation, looking and combat tasks.
            __instance.CheckDespawn();
            if (__instance.moveHelper?.IsActive == true)
            {
                __instance.moveHelper.StopMove();
                __instance.navigator?.clearPath();
            }
            __instance.SetRotationAndStopTurning(__instance.rotation);
            return false;
        }
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.MoveEntityHeaded))]
    private static class StopMovement
    {
        private static bool Prefix(EntityAlive __instance)
        {
            if (!IsFrozen(__instance))
                return true;

            __instance.motion = Vector3.zero;
            __instance.moveDirection = Vector3.zero;
            __instance.accumulatedRootMotion = Vector3.zero;
            __instance.speedForward = 0f;
            __instance.speedForwardTarget = 0f;
            return false;
        }
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.NotifyRootMotion))]
    private static class StopRootMotion
    {
        private static bool Prefix(EntityAlive __instance) => !IsFrozen(__instance);
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.UpdateJump))]
    private static class StopJump
    {
        private static bool Prefix(EntityAlive __instance) => !IsFrozen(__instance);
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.UpdateDynamicRagdoll))]
    private static class StopDynamicRagdoll
    {
        private static bool Prefix(EntityAlive __instance) => !IsFrozen(__instance);
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.UseHoldingItem))]
    private static class StopAttack
    {
        private static bool Prefix(EntityAlive __instance, ref bool __result)
        {
            if (!IsFrozen(__instance))
                return true;
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.IsAttackImpact))]
    private static class StopPendingAttack
    {
        private static void Postfix(EntityAlive __instance, ref bool __result)
        {
            if (__result && IsFrozen(__instance))
                __result = false;
        }
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.CanBePushed))]
    private static class StopPush
    {
        private static void Postfix(EntityAlive __instance, ref bool __result)
        {
            if (__result && IsFrozen(__instance))
                __result = false;
        }
    }

    [HarmonyPatch(typeof(Entity), nameof(Entity.PhysicsPush))]
    private static class StopPhysicsPush
    {
        private static bool Prefix(Entity __instance) => __instance is not EntityAlive alive || !IsFrozen(alive);
    }

    [HarmonyPatch(typeof(EModelBase), nameof(EModelBase.StartRagdoll))]
    private static class StopLivingRagdoll
    {
        private static bool Prefix(EModelBase __instance, ref bool __result)
        {
            if (__instance.entity is not EntityAlive alive || !IsFrozen(alive))
                return true;
            __result = false;
            return false;
        }
    }

    private sealed class FrozenModel
    {
        private Animator animator;
        private bool animatorEnabled;
        private bool keepAnimatorState;
        private Transform modelRoot;
        private readonly Dictionary<Rigidbody, RigidbodyConstraints> bodyConstraints = new();

        internal void Hold(EModelBase model)
        {
            Animator current = model.avatarController ? model.avatarController.GetAnimator() : null;
            Transform root = model.GetModelTransform();
            if (animator != current || modelRoot != root)
            {
                Restore();
                animator = current;
                modelRoot = root;
                if (animator)
                {
                    animatorEnabled = animator.enabled;
                    keepAnimatorState = animator.keepAnimatorStateOnDisable;
                }
                if (root)
                {
                    foreach (Rigidbody body in root.GetComponentsInChildren<Rigidbody>(true))
                        FreezeBody(body);
                }
            }

            FreezeBody(model.entity?.physicsRB);
            if (animator && animator.enabled)
            {
                // The game's own animation-freeze debug mode disables the Animator.
                // Retain its current animation state so it can resume on thaw.
                animator.keepAnimatorStateOnDisable = true;
                animator.enabled = false;
            }
        }

        private void FreezeBody(Rigidbody body)
        {
            if (!body || body.isKinematic || bodyConstraints.ContainsKey(body))
                return;
            bodyConstraints.Add(body, body.constraints);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.constraints = RigidbodyConstraints.FreezeAll;
        }

        internal void Restore()
        {
            if (animator)
            {
                animator.keepAnimatorStateOnDisable = keepAnimatorState;
                animator.enabled = animatorEnabled && !EAIManager.isAnimFreeze;
            }
            foreach (var pair in bodyConstraints)
            {
                if (pair.Key)
                    pair.Key.constraints = pair.Value;
            }
            bodyConstraints.Clear();
            animator = null;
            modelRoot = null;
        }
    }

    private static readonly ConditionalWeakTable<EModelBase, FrozenModel> FrozenModels = new();

    private static void RestoreModel(EModelBase model)
    {
        if (FrozenModels.TryGetValue(model, out FrozenModel state))
        {
            state.Restore();
            FrozenModels.Remove(model);
        }
    }

    [HarmonyPatch(typeof(EModelBase), nameof(EModelBase.Update))]
    private static class HoldModel
    {
        private static bool Prefix(EModelBase __instance)
        {
            if (__instance.entity is EntityAlive alive && IsFrozen(alive))
            {
                FrozenModels.GetOrCreateValue(__instance).Hold(__instance);
                // Pause ragdoll blending and model head updates while frozen.
                return false;
            }
            RestoreModel(__instance);
            return true;
        }
    }

    [HarmonyPatch(typeof(EModelBase), nameof(EModelBase.LateUpdate))]
    private static class StopModelMotion
    {
        private static bool Prefix(EModelBase __instance) => __instance.entity is not EntityAlive alive || !IsFrozen(alive);
    }

    [HarmonyPatch(typeof(CharacterGazeController), nameof(CharacterGazeController.LateUpdate))]
    private static class StopGaze
    {
        private static bool Prefix(CharacterGazeController __instance) => !IsFrozen(__instance.entityAlive);
    }

    [HarmonyPatch(typeof(AvatarZombieController), nameof(AvatarZombieController.Update))]
    private static class StopAvatarUpdate
    {
        private static bool Prefix(AvatarZombieController __instance) => !IsFrozen(__instance.entity);
    }

    [HarmonyPatch(typeof(AvatarZombieController), nameof(AvatarZombieController.LateUpdate))]
    private static class StopAvatarLateUpdate
    {
        private static bool Prefix(AvatarZombieController __instance) => !IsFrozen(__instance.entity);
    }

    [HarmonyPatch(typeof(EModelBase), nameof(EModelBase.OnDeath))]
    private static class RestoreOnDeath
    {
        private static void Prefix(EModelBase __instance) => RestoreModel(__instance);
    }

    [HarmonyPatch(typeof(EModelBase), nameof(EModelBase.OnUnload))]
    private static class RestoreOnUnload
    {
        private static void Prefix(EModelBase __instance) => RestoreModel(__instance);
    }

    [HarmonyPatch(typeof(EModelBase), nameof(EModelBase.OnDestroy))]
    private static class RestoreOnDestroy
    {
        private static void Prefix(EModelBase __instance) => RestoreModel(__instance);
    }

    [HarmonyPatch(typeof(EModelSDCS), nameof(EModelSDCS.OnDestroy))]
    private static class RestoreOnSDCSDestroy
    {
        private static void Prefix(EModelSDCS __instance) => RestoreModel(__instance);
    }
}
