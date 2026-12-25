using System.Collections.Generic;
using System.Linq;
using System.Text;
using DynamicMaps.DynamicMarkers;
using DynamicMaps.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DynamicMaps.UI.Components
{
    /// <summary>
    /// Lists the details of all quest and high value spot markers under the cursor. Lives next to the map view instead of inside it,
    /// so it neither rotates nor scales with the map.
    /// </summary>
    internal sealed class QuestObjectiveTooltip
    {
        private const string QuestCategory = "Quest";

        private const float MaxTextWidth = 320f;
        private const float FontSize = 14f;
        private const float Padding = 8f;
        private const float MarkerGap = 4f;
        private static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.9f);

        private RectTransform _rect;
        private TextMeshProUGUI _label;
        private string _text;
        private float _textWidth;

        internal static bool Handles(string category)
        {
            return category is QuestCategory or HighValueSpotMarkerProvider.HighValueCategory;
        }

        internal void Refresh(MapView view, MapMarker hovered, IEnumerable<MapMarker> markers, PointerEventData pointer)
        {
            if (hovered == null || pointer == null || !Handles(hovered.Category))
            {
                Hide();
                return;
            }

            var text = BuildText(hovered, markers, pointer);
            var parent = view.transform.parent as RectTransform;
            if (parent == null || text.Length == 0)
            {
                Hide();
                return;
            }

            if (_rect == null)
            {
                Create(parent);
            }

            _rect.gameObject.SetActive(true);
            SetText(text, Mathf.Min(MaxTextWidth, parent.rect.width - 2f * Padding));
            Place(parent, hovered.GetRectTransform());
        }

        internal void Hide()
        {
            if (_rect != null)
            {
                _rect.gameObject.SetActive(false);
            }
        }

        private static string BuildText(MapMarker hovered, IEnumerable<MapMarker> markers, PointerEventData pointer)
        {
            var overlapping = markers.Where(m => m != hovered
                && Handles(m.Category)
                && m.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(
                    m.GetRectTransform(), pointer.position, pointer.enterEventCamera));

            var builder = new StringBuilder();

            // story sub-quests share the name of their story quest, list them together
            foreach (var quest in overlapping.Prepend(hovered).GroupBy(m => m.Text ?? ""))
            {
                if (quest.Key.Length > 0)
                {
                    var color = ColorUtility.ToHtmlStringRGB(quest.First().Color);
                    AppendLine(builder, $"<color=#{color}><b>{quest.Key}</b></color>");
                }

                foreach (var objective in quest.SelectMany(m => m.QuestObjectives).Distinct())
                {
                    AppendLine(builder, $"• {objective}");
                }
            }

            return builder.ToString();
        }

        private static void AppendLine(StringBuilder builder, string line)
        {
            if (builder.Length > 0)
            {
                builder.Append('\n');
            }

            builder.Append(line);
        }

        private void Create(RectTransform parent)
        {
            var go = UIUtils.CreateUIGameObject(parent.gameObject, "QuestObjectiveTooltip");
            go.transform.SetAsLastSibling();
            _rect = go.GetRectTransform();
            _rect.pivot = new Vector2(0.5f, 1f);

            // must not receive mouse events, otherwise it would end the hover that shows it
            var background = go.AddComponent<Image>();
            background.color = BackgroundColor;
            background.raycastTarget = false;

            var labelGo = UIUtils.CreateUIGameObject(go, "label");
            _label = labelGo.AddComponent<TextMeshProUGUI>();
            _label.raycastTarget = false;
            _label.richText = true;
            _label.enableWordWrapping = true;
            _label.enableAutoSizing = false;
            _label.fontSize = FontSize;
            _label.alignment = TextAlignmentOptions.TopLeft;
            _label.color = Color.white;

            _text = null;
        }

        private void SetText(string text, float maxWidth)
        {
            if (_text == text && Mathf.Approximately(_textWidth, maxWidth))
            {
                return;
            }

            _text = text;
            _textWidth = maxWidth;
            _label.text = text;

            var size = _label.GetPreferredValues(text, maxWidth, float.PositiveInfinity);

            // round up, a text rect that is slightly too narrow wraps the last character
            size = new Vector2(Mathf.Min(Mathf.Ceil(size.x) + 1f, maxWidth), Mathf.Ceil(size.y));
            _label.GetRectTransform().sizeDelta = size;
            _rect.sizeDelta = size + 2f * Padding * Vector2.one;
        }

        private void Place(RectTransform parent, RectTransform marker)
        {
            var bounds = parent.rect;
            var size = _rect.sizeDelta;
            var markerRect = marker.rect;
            Vector2 bottom = parent.InverseTransformPoint(
                marker.TransformPoint(new Vector3(markerRect.center.x, markerRect.yMin, 0f)));
            Vector2 top = parent.InverseTransformPoint(
                marker.TransformPoint(new Vector3(markerRect.center.x, markerRect.yMax, 0f)));

            // below the marker, or above it when there is not enough room
            var y = bottom.y - MarkerGap;
            if (y - size.y < bounds.yMin)
            {
                y = top.y + MarkerGap + size.y;
            }

            // when the text is larger than the map, keep its top left corner visible
            var x = Mathf.Max(Mathf.Min(bottom.x, bounds.xMax - size.x / 2f), bounds.xMin + size.x / 2f);
            y = Mathf.Min(Mathf.Max(y, bounds.yMin + size.y), bounds.yMax);

            _rect.localPosition = new Vector3(x, y, 0f);
        }
    }
}
