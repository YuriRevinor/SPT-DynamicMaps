using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;

namespace DynamicMaps.Utils
{
    /// <summary>
    /// The game drops the quest item stash from the inventory when it creates a local raid.
    /// Remember what was in there, so that quest markers know which items the player already has.
    /// </summary>
    internal static class QuestStashSnapshot
    {
        private static readonly Dictionary<string, int> Counts = [];
        private static string _profileId;

        internal static void Capture(Profile profile)
        {
            if (profile == null)
            {
                return;
            }

            var profileId = profile.Id.ToString();
            var stash = profile.Inventory?.QuestStashItems;
            if (stash == null && profileId == _profileId)
            {
                // already dropped, happens when moving on to another map. The previous counts are still valid
                return;
            }

            Counts.Clear();
            _profileId = profileId;
            if (stash == null)
            {
                return;
            }

            foreach (var item in stash.GetAllItems())
            {
                var templateId = item.TemplateId.ToString();
                Counts[templateId] = Counts.GetValueOrDefault(templateId) + item.StackObjectsCount;
            }

            Plugin.Log.LogInfo($"Remembered {Counts.Count} kinds of items from the quest item stash");
        }

        /// <summary>
        /// Number of items that are missing from the inventory because the game dropped the quest item stash.
        /// </summary>
        internal static int GetMissingCount(Player player, string templateId)
        {
            if (player.Inventory?.QuestStashItems != null || player.Profile.Id.ToString() != _profileId)
            {
                return 0;
            }

            return Counts.GetValueOrDefault(templateId);
        }
    }
}
