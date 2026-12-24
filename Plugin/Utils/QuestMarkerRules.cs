using System.Collections.Generic;
using System.Linq;
using DynamicMaps.Data;
using EFT;
using EFT.Quests;
using UnityEngine;

namespace DynamicMaps.Utils
{
    /// <summary>
    /// Extra rules for quest markers, kept apart from QuestUtils so upstream changes merge cleanly.
    /// </summary>
    internal static class QuestMarkerRules
    {
        private static readonly Color MainQuestColor = Color.cyan;

        /// <summary>
        /// Story sub-quests have an empty localized name. Use the closest named quest that requires them.
        /// </summary>
        internal static string GetDisplayName(Player player, QuestStatusData quest)
        {
            return GetOwnName(quest) ?? GetOwnName(FindNamedParent(player, quest)) ?? "";
        }

        /// <summary>
        /// Give story quests their own color. Unnamed sub-quests follow the quest whose name they show.
        /// </summary>
        internal static MapMarkerDef ApplyColor(Player player, QuestStatusData quest, MapMarkerDef markerDef)
        {
            var isMainQuest = quest.Template.IsMainQuest
                || (GetOwnName(quest) == null && FindNamedParent(player, quest)?.Template.IsMainQuest == true);

            if (isMainQuest)
            {
                markerDef.Color = MainQuestColor;
            }

            return markerDef;
        }

        /// <summary>
        /// Finding an item is not always saved as a completed condition, although the item stays with the player
        /// and spawns again next raid. Check what the player holds or has already handed over instead.
        /// </summary>
        internal static bool IsItemObtained(Player player, QuestStatusData quest, Condition condition)
        {
            if (condition is not ConditionFindItem findItem || findItem.target == null)
            {
                return false;
            }

            return IsHandedOver(quest, findItem) || IsHeld(player, findItem);
        }

        private static QuestStatusData FindNamedParent(Player player, QuestStatusData quest)
        {
            var allQuests = new List<QuestStatusData>();
            foreach (var other in player.QuestController.Quests._questsData)
            {
                if (other?.Template != null)
                {
                    allQuests.Add(other);
                }
            }

            // a sub-quest can belong to several story quests, prefer the ones in progress
            var startedQuests = allQuests.Where(q => q.Status == EQuestStatus.Started).ToList();

            return FindNamedParent(quest, startedQuests) ?? FindNamedParent(quest, allQuests);
        }

        private static QuestStatusData FindNamedParent(QuestStatusData quest, List<QuestStatusData> candidates)
        {
            var visited = new HashSet<string> { quest.Template.Id };
            var pending = new Queue<string>(visited);

            while (pending.Count > 0)
            {
                var childId = pending.Dequeue();
                foreach (var parent in candidates)
                {
                    if (visited.Contains(parent.Template.Id) || !RequiresQuest(parent, childId))
                    {
                        continue;
                    }

                    if (GetOwnName(parent) != null)
                    {
                        return parent;
                    }

                    visited.Add(parent.Template.Id);
                    pending.Enqueue(parent.Template.Id);
                }
            }

            return null;
        }

        private static bool RequiresQuest(QuestStatusData quest, string questId)
        {
            foreach (var condition in GetFinishConditions(quest))
            {
                if (condition is ConditionQuest questCondition && questCondition.target == questId)
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetOwnName(QuestStatusData quest)
        {
            var key = quest?.Template?.NameLocaleKey;
            var name = key.BsgLocalized();

            // the game returns the key itself when there is no translation
            return string.IsNullOrWhiteSpace(name) || name == key ? null : name;
        }

        private static bool IsHandedOver(QuestStatusData quest, ConditionFindItem findItem)
        {
            foreach (var condition in GetFinishConditions(quest))
            {
                if (condition is ConditionHandoverItem { target: not null } handover
                    && quest.CompletedConditions.Contains(handover.id)
                    && findItem.target.All(id => handover.target.Contains(id)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsHeld(Player player, ConditionFindItem findItem)
        {
            var inventory = player.Inventory;
            if (inventory == null)
            {
                return false;
            }

            // in raid the inventory only covers carried items, the quest item stash has to be added
            var count = findItem.target.Sum(id => inventory.GetAllItemByTemplate(id).Sum(i => i.StackObjectsCount)
                + QuestStashSnapshot.GetMissingCount(player, id));
            return count > 0 && count >= findItem.value;
        }

        private static IEnumerable<Condition> GetFinishConditions(QuestStatusData quest)
        {
            if (quest.Template?.Conditions == null
                || !quest.Template.Conditions.TryGetValue(EQuestStatus.AvailableForFinish, out var conditions)
                || conditions == null)
            {
                yield break;
            }

            foreach (var condition in conditions)
            {
                if (condition != null)
                {
                    yield return condition;
                }
            }
        }
    }
}
