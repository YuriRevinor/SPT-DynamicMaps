using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicMaps.Config;
using DynamicMaps.Data;
using DynamicMaps.UI.Components;
using UnityEngine;

namespace DynamicMaps.DynamicMarkers
{
    /// <summary>
    /// Marks the fixed high value loot spots listed in HighValueSpots.json, in raid and out of raid.
    /// </summary>
    public class HighValueSpotMarkerProvider : IDynamicMarkerProvider
    {
        internal const string HighValueCategory = "High Value Spot";

        private const string DataFileName = "HighValueSpots.json";
        private const string MarkerImagePath = "Markers/star.png";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        // read again whenever the markers are switched on, so edits to the file do not need a restart
        private readonly List<MapSpots> _maps = LoadSpots();
        private readonly List<MapMarker> _markers = [];
        private MapView _map;
        private MapDef _mapDef;
        private Color _color;

        public void OnShowInRaid(MapView map)
        {
            ShowMarkers(map, map.CurrentMapDef);
        }

        public void OnShowOutOfRaid(MapView map)
        {
            ShowMarkers(map, map.CurrentMapDef);
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            ShowMarkers(map, mapDef);
        }

        public void OnRaidEnd(MapView map)
        {
            RemoveMarkers();
        }

        public void OnDisable(MapView map)
        {
            RemoveMarkers();
        }

        public void OnHideInRaid(MapView map)
        {
            // Do nothing
        }

        public void OnHideOutOfRaid(MapView map)
        {
            // Do nothing
        }

        internal void RefreshColor()
        {
            if (_map != null && _color != Settings.HighValueSpotColor.Value)
            {
                ShowMarkers(_map, _mapDef);
            }
        }

        private void ShowMarkers(MapView map, MapDef mapDef)
        {
            var color = Settings.HighValueSpotColor.Value;
            if (_map == map && _mapDef == mapDef && _color == color)
            {
                return;
            }

            RemoveMarkers();
            if (map == null || mapDef == null)
            {
                return;
            }

            _map = map;
            _mapDef = mapDef;
            _color = color;

            foreach (var spot in _maps.Where(m => m.MapInternalNames.Intersect(mapDef.MapInternalNames).Any())
                                      .SelectMany(m => m.Spots))
            {
                _markers.Add(map.AddMapMarker(CreateMarkerDef(spot, color)));
            }
        }

        private void RemoveMarkers()
        {
            // the map view ignores markers that it already removed while changing maps
            foreach (var marker in _markers)
            {
                _map.RemoveMapMarker(marker);
            }

            _markers.Clear();
            _map = null;
            _mapDef = null;
        }

        private static MapMarkerDef CreateMarkerDef(HighValueSpot spot, Color color)
        {
            var def = new MapMarkerDef
            {
                Category = HighValueCategory,
                Color = color,
                ImagePath = MarkerImagePath,
                Position = spot.Position,
                Text = spot.Name
            };

            if (spot.Keys is { Count: > 0 })
            {
                def.QuestObjectives.Add($"钥匙：{string.Join("、", spot.Keys)}");
            }

            if (!string.IsNullOrEmpty(spot.Loot))
            {
                def.QuestObjectives.Add($"物资：{spot.Loot}");
            }

            if (!string.IsNullOrEmpty(spot.Note))
            {
                def.QuestObjectives.Add($"备注：{spot.Note}");
            }

            return def;
        }

        private static List<MapSpots> LoadSpots()
        {
            var path = Path.Combine(Plugin.Path, DataFileName);
            try
            {
                var maps = JsonSerializer.Deserialize<List<MapSpots>>(File.ReadAllText(path), JsonOptions);
                if (maps == null || maps.Any(m => m?.MapInternalNames == null || m.Spots == null || m.Spots.Contains(null)))
                {
                    throw new InvalidDataException("Incomplete high value spot list");
                }

                return maps;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Loading high value spots failed from json at path: {path}: {e.Message}");
                return [];
            }
        }

        private sealed class MapSpots
        {
            [JsonRequired]
            public List<string> MapInternalNames { get; set; }

            [JsonRequired]
            public List<HighValueSpot> Spots { get; set; }
        }

        private sealed class HighValueSpot
        {
            [JsonRequired]
            public string Name { get; set; }

            // map coordinates: x and y are horizontal, z is the height
            [JsonRequired]
            public Vector3 Position { get; set; }

            public List<string> Keys { get; set; }
            public string Loot { get; set; }
            public string Note { get; set; }
        }
    }
}
