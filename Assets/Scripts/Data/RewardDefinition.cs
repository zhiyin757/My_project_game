using Reward;
using UnityEngine;

namespace BoardGame.Data
{
    [CreateAssetMenu(fileName = "NewReward", menuName = "BoardGame/Reward Definition")]
    public class RewardDefinition : ScriptableObject
    {
        [Tooltip("Must match the rewardType string in JSON map data")]
        public string rewardKey;

        public string displayName;
        public Color tileColor = Color.white;
        public Sprite icon;
        public FruitReward fruitReward;
    }
}