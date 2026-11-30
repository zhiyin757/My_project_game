using System.Collections.Generic;
using UnityEngine;

namespace BoardGame.Data
{
    /// <summary>
    /// Central registry of all reward types. Resolves JSON keys to RewardDefinitions.
    /// </summary>
    [CreateAssetMenu(fileName = "RewardDatabase", menuName = "BoardGame/Reward Database")]
    public class RewardDatabase : ScriptableObject
    {
        [SerializeField] private List<RewardDefinition> rewards;

        private Dictionary<string, RewardDefinition> _nameRewardDict;

        public IReadOnlyList<RewardDefinition> All => rewards;

        public RewardDefinition GetByKey(string key)
        {
            BuildLookup();

            if (string.IsNullOrEmpty(key))
                return null;

            _nameRewardDict.TryGetValue(key.ToLower(), out RewardDefinition result);
            return result;
        }

        private void BuildLookup()
        {
            if (_nameRewardDict != null)
                return;

            _nameRewardDict = new Dictionary<string, RewardDefinition>();

            foreach (RewardDefinition reward in rewards)
            {
                if (reward != null && !string.IsNullOrEmpty(reward.rewardKey))
                    _nameRewardDict[reward.rewardKey.ToLower()] = reward;
            }
        }

        // Force rebuild if rewards list changes in editor
        private void OnValidate()
        {
            _nameRewardDict = null;
        }
    }
}