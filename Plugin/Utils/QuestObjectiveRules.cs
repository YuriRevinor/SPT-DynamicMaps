using System;
using DynamicMaps.Data;
using EFT;
using EFT.Quests;

namespace DynamicMaps.Utils
{
    /// <summary>
    /// Collects objective texts for quest markers, kept apart from QuestUtils so upstream changes merge cleanly.
    /// </summary>
    internal static class QuestObjectiveRules
    {
        /// <summary>
        /// Add the text of a condition to a marker. Several conditions can share one marker.
        /// </summary>
        internal static MapMarkerDef AddObjective(MapMarkerDef markerDef, QuestStatusData quest, Condition condition)
        {
            var text = GetObjectiveText(quest, condition);
            if (text != null && !markerDef.QuestObjectives.Contains(text))
            {
                markerDef.QuestObjectives.Add(text);
            }

            return markerDef;
        }

        private static string GetObjectiveText(QuestStatusData quest, Condition condition)
        {
            var id = condition.id.ToString();

            return Read(id, () => condition.FormattedDescription)
                ?? Read(id, () => id.BsgLocalized())
                ?? Read(id, () => GetTemplateText(quest, id));
        }

        /// <summary>
        /// Quest templates carry their own translations, keyed by language and then by condition id.
        /// </summary>
        private static string GetTemplateText(QuestStatusData quest, string id)
        {
            var culture = LocalizationManager.Instance?.Culture;
            var localization = quest.Template?.Localization;
            if (string.IsNullOrEmpty(culture) || localization == null
                || !localization.TryGetValue(culture, out var texts) || texts == null)
            {
                return null;
            }

            return texts.TryGetValue(id, out var text) ? text : null;
        }

        private static string Read(string id, Func<string> getText)
        {
            try
            {
                var text = getText()?.Trim();

                // the game returns the key itself when there is no translation
                return string.IsNullOrEmpty(text) || text == id ? null : text;
            }
            catch (Exception e)
            {
                // a missing text must not prevent the marker from being shown
                Plugin.Log.LogWarning($"Failed to read the text of quest condition {id}: {e.Message}");
                return null;
            }
        }
    }
}
