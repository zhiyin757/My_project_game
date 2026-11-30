using BoardGame.Core;
using BoardGame.Data;
using UnityEngine;
using Utilities.EventBus;

namespace BoardGame.Inventory
{
    /// <summary>
    /// Manages inventory persistence. Collects rewards on progress and saves to PlayerPrefs.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        public bool IsInitialized { get; private set; }

        private InventoryData _data;
        private MapDataContainer _mapData;

        private EventBinding<OnProgressChanged> _onProgressChangedBinding;

        public void Initialize(MapDataContainer mapData)
        {
            _mapData = mapData;
            _data = Load();

            _onProgressChangedBinding = new EventBinding<OnProgressChanged>(OnProgressChanged);
            EventBus<OnProgressChanged>.Subscribe(_onProgressChangedBinding);

            IsInitialized = true;

            EventBus<OnInventoryChanged>.Fire(new OnInventoryChanged
            {
                InventoryData = GetData()
            });
        }

        private void OnDestroy()
        {
            EventBus<OnProgressChanged>.Unsubscribe(_onProgressChangedBinding);
        }

        private void OnProgressChanged(OnProgressChanged e)
        {
            CollectRewardsBetween(e.OldProgressValue + 1, e.NewProgressValue);
            Save();
        }

        private void CollectRewardsBetween(int fromIndex, int toIndex)
        {
            for (int i = fromIndex; i <= toIndex; i++)
            {
                int dataIndex = i % _mapData.TileCount;
                TileData tileData = _mapData.Tiles[dataIndex];

                if (!tileData.HasReward) continue;

                foreach (TileReward reward in tileData.Rewards)
                    _data.AddItem(reward.Type, reward.Amount);
            }
        }

        public InventoryData GetData()
        {
            return _data.Copy();
        }

        private void Save()
        {
            string json = JsonUtility.ToJson(_data);
            PlayerPrefs.SetString(PlayerPrefKeys.InventoryDataPrefKey, json);
            PlayerPrefs.Save();

            EventBus<OnInventoryChanged>.Fire(new OnInventoryChanged
            {
                InventoryData = GetData()
            });
        }

        private InventoryData Load()
        {
            if (!PlayerPrefs.HasKey(PlayerPrefKeys.InventoryDataPrefKey))
                return new InventoryData();

            string json = PlayerPrefs.GetString(PlayerPrefKeys.InventoryDataPrefKey);
            return JsonUtility.FromJson<InventoryData>(json) ?? new InventoryData();
        }
    }
}