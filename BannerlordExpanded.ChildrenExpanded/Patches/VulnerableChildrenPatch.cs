using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace BannerlordExpanded.ChildrenExpanded.Patches
{
    // Workaround for Bannerlord 1.5+: avoids calling AgentVisuals.AddSkinMeshes twice (which causes a native CTD on drop/death).
    [HarmonyPatch(typeof(Agent), "AddSkinMeshes", typeof(bool), typeof(bool), typeof(int))]
    public static class VulnerableChildrenPatch
    {
        private static readonly MethodInfo? SetInitialAgentScaleMethod = AccessTools.Method(typeof(Agent), "SetInitialAgentScale", new[] { typeof(float) });

        private readonly struct AgeState
        {
            public readonly bool Patched;
            public readonly float OriginalAge;
            public readonly float Scale;

            public AgeState(bool patched, float originalAge, float scale)
            {
                Patched = patched;
                OriginalAge = originalAge;
                Scale = scale;
            }
        }

        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(Agent __instance, out AgeState __state)
        {
            if (__instance.IsHuman && __instance.Age < 18f)
            {
                float originalAge = __instance.Age;
                float scale = __instance.Character != null
                    ? MBBodyProperties.GetScaleFromKey(__instance.Character.Race, __instance.IsFemale ? 1 : 0, __instance.BodyPropertiesValue)
                    : __instance.AgentScale;
                __state = new AgeState(true, originalAge, scale);
                __instance.Age = 18f;
                return;
            }

            __state = default;
        }

        [HarmonyPostfix]
        [HarmonyPriority(Priority.First)]
        private static void Postfix(Agent __instance, AgeState __state)
        {
            if (!__state.Patched)
            {
                return;
            }

            __instance.Age = __state.OriginalAge;
            if (__state.Scale > 0f)
            {
                SetInitialAgentScaleMethod?.Invoke(__instance, new object[] { __state.Scale });
            }
        }
    }

    /* Legacy implementation (causes CTD in 1.5+ due to calling AddSkinMeshes twice — restore `using TaleWorlds.Core;` if re-enabling):
    [HarmonyPatch(typeof(Agent), "EquipItemsFromSpawnEquipment", typeof(bool), typeof(bool), typeof(bool), typeof(int))]
    public static class VulnerableChildrenPatch
    {
        [HarmonyPostfix]
        public static void Postfix(Agent __instance)
        {
            if (__instance.IsHuman && __instance.Age < 18f)
                DisableInvulnerability(__instance);
        }

        internal static void DisableInvulnerability(Agent agent)
        {
            if (agent.IsHuman && agent.Age < 18f)
            {
                float age = agent.Age;
                float scale = agent.AgentScale;
                agent.Age = 18f;
                //AccessTools.PropertySetter(typeof(Agent), nameof(Agent.Age)).Invoke(agent, new object[] { 18f });

                SkinGenerationParams skinParams = GenerateSkinGenParams(agent);
                agent.AgentVisuals.AddSkinMeshes(skinParams, agent.BodyPropertiesValue, true, agent.Character != null && agent.Character.FaceMeshCache);
                AccessTools.Method(typeof(Agent), "SetInitialAgentScale").Invoke(agent, new object[] { scale });
                //AccessTools.PropertySetter(typeof(Agent), nameof(Agent.Age)).Invoke(agent, new object[] { age });
                agent.Age = age;
            }
        }
        internal static SkinGenerationParams GenerateSkinGenParams(Agent agent)
        {
            return new SkinGenerationParams((int)SkinMask.NoneVisible, agent.SpawnEquipment.GetUnderwearType(agent.IsFemale && agent.Age >= 14),
                    (int)agent.SpawnEquipment.BodyMeshType, (int)agent.SpawnEquipment.HairCoverType, (int)agent.SpawnEquipment.BeardCoverType,
                    (int)agent.SpawnEquipment.BodyDeformType, agent == Agent.Main, agent.Character.FaceDirtAmount, agent.IsFemale ? 1 : 0,
                    agent.Character.Race, false, false, 0);
        }
    }
    */
}
