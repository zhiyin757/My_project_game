using UnityEngine;
using BoardGame.Data;
using Utilities.EventBus;

/// <summary>
/// All game event definitions used with the EventBus system.
/// </summary>
namespace BoardGame.Core
{
    public class OnDiceRolled : IEvent
    {
        public int[] DiceValues;
        public int TotalValue;
    }

    public class OnPlayerStops : IEvent
    {
    }

    public class OnProgressChanged : IEvent
    {
        public int OldProgressValue;
        public int NewProgressValue;
    }

    public class OnInventoryChanged : IEvent
    {
        public InventoryData InventoryData;
    }

    public class OnPlayerSteppedOnTile : IEvent
    {
        public int TileIndex;
    }

    public class OnPlayerSpawnedOnTile : IEvent
    {
        public int TileIndex;
    }

    public class OnPlayerHopStarted : IEvent
    {
    }

    public class OnPlayerHopLanded : IEvent
    {
    }

    public class OnPlayerWrapStarted : IEvent
    {
    }

    public class OnPlayerWrapEnded : IEvent
    {
    }

    public class OnDiceSettled : IEvent
    {
        public int DiceValue;
        public Vector3 WorldPosition;
    }

    public class OnDiceAnimationComplete : IEvent
    {
    }

    public class OnRewardFlyArrived : IEvent
    {
        public string RewardKey;
    }

    public class OnGameInitialized : IEvent
    {
    }
}