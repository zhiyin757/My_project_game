using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoardGame.Data
{
    [Serializable]
    public class TileData
    {
        [SerializeField] private int index;
        [SerializeField] private List<TileReward> rewards;

        public int Index => index;
        private static readonly List<TileReward> EmptyRewards = new();
        public IReadOnlyList<TileReward> Rewards => rewards ?? EmptyRewards;
        public bool HasReward => rewards != null && rewards.Count > 0;
    }

    [Serializable]
    public class TileReward
    {
        [SerializeField] private string type;
        [SerializeField] private int amount;

        public string Type => type;
        public int Amount => amount;
    }
}