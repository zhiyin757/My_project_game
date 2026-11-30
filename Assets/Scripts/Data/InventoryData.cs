using System;
using System.Collections.Generic;

namespace BoardGame.Data
{
    /// <summary>
    /// Stores collected item counts by reward key.
    /// Extensible: adding a new reward type requires no code changes.
    /// </summary>
    [Serializable]
    public class InventoryData
    {
        public List<InventoryEntry> entries = new();

        public int GetCount(string rewardKey)
        {
            InventoryEntry entry = entries.Find(e => e.key == rewardKey);
            return entry?.amount ?? 0;
        }

        public void AddItem(string rewardKey, int amount)
        {
            InventoryEntry entry = entries.Find(e => e.key == rewardKey);
            if (entry != null)
            {
                entry.amount += amount;
            }
            else
            {
                entries.Add(new InventoryEntry { key = rewardKey, amount = amount });
            }
        }

        public InventoryData Copy()
        {
            InventoryData copy = new InventoryData();
            foreach (InventoryEntry entry in entries)
                copy.entries.Add(new InventoryEntry { key = entry.key, amount = entry.amount });
            return copy;
        }
    }

    [Serializable]
    public class InventoryEntry
    {
        public string key;
        public int amount;
    }
}