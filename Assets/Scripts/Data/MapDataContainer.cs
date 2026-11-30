using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoardGame.Data
{
    [Serializable]
    public class MapDataContainer
    {
        [SerializeField] private List<TileData> tiles;

        public IReadOnlyList<TileData> Tiles => tiles;
        public int TileCount => tiles?.Count ?? 0;

        public static MapDataContainer FromJson(string json)
        {
            return JsonUtility.FromJson<MapDataContainer>(json);
        }
    }
}