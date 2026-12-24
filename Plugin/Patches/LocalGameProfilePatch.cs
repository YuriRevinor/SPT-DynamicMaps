using System;
using System.Reflection;
using DynamicMaps.Utils;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace DynamicMaps.Patches
{
    /// <summary>
    /// Last point where the profile for a local raid still has its quest item stash.
    /// </summary>
    internal class LocalGameProfilePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TarkovApplication), nameof(TarkovApplication.GetProfileForLocalGame));
        }

        [PatchPostfix]
        public static void PatchPostfix(Profile __result)
        {
            try
            {
                QuestStashSnapshot.Capture(__result);
            }
            catch (Exception e)
            {
                // must not prevent the raid from starting
                Plugin.Log.LogError($"Failed to read the quest item stash: {e}");
            }
        }
    }
}
