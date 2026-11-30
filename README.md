# Monopoly GO - Board Game Prototype

A 3D single-player board game prototype built with Unity 6, inspired by Monopoly GO and Dice Dreams.

## Demo

https://github.com/dogusbilgilier/JokerGames-Case/raw/main/Gameplay.mp4

## How to Play

1. Select the number of dice (1-20) from the dropdown
2. Enter values (1-6) for each die
3. Press **Roll** to throw the dice
4. Watch the dice land and the player hop across tiles
5. Collect rewards (apples, pears, strawberries) as you land on tiles
6. When you reach the end of the board, you wrap around to the beginning

## Systems Overview

### Map System
- Tiles generated from JSON data in a linear layout
- Tile pooling with scroll-based viewport for performance
- Each tile displays its reward type with colored 3D models
- Rewards are defined via ScriptableObjects (extensible without code changes)

### Dice System
- Physics-based 3D dice with realistic rolling
- Pre-simulated physics with frame recording for deterministic results
- Rigged playback ensures dice land on the correct face
- Supports 1-20 dice simultaneously with staggered spawning
- Dice settle detection with automatic cleanup

### Player Movement
- Hop animation with squash & stretch visual feedback
- Tile scrolling (tiles move under the player)
- Wrap-around when reaching the end of the board
- Progress saved to PlayerPrefs

### Inventory System
- Rewards collected instantly on dice roll (data saved immediately)
- Visual updates happen as player hops tile by tile
- Inventory persisted across sessions via PlayerPrefs + JSON
- Reward fly effect: 3D objects fly from tiles to UI with scale animation

### Audio System
- Pooled AudioSource management
- Sound effects for dice hits, player hops, and reward collection
- Optional random pitch variation for natural feel

### Event System
- Generic EventBus with type-safe event bindings
- Decoupled communication between all systems

## Technical Details

- **Engine:** Unity 6 (6000.0.X)
- **Render Pipeline:** URP
- **Language:** C#
- **No third-party plugins** (no DoTween, custom tween system used)
- **Object Pooling:** Tiles, dice, audio sources, reward fly objects
- **Configuration:** All gameplay values in a single GameConfigs ScriptableObject

## Project Structure

```
Scripts/
  Audio/         - AudioManager, AudioConfig, SoundType
  Camera/        - CameraController
  Core/          - GameManager, GameConfigs, EventBus, GlobalEvents
  Data/          - RewardDefinition, RewardDatabase, TileData, InventoryData
  Dice/          - DiceManager, Dice3D, DiceAnimationRecorder
  FruitReward/   - FruitReward (tile reward visuals)
  Inventory/     - InventoryManager
  Map/           - MapGenerator, MapController, Tile
  Player/        - PlayerController, PlayerVisual
  RewardFly/     - RewardFlyManager, RewardFlyObject, InventoryUILocator
  UI/            - DiceUI, InventoryUI, InventoryItemDisplay
  Utils/         - TweenHelper, Ease
```
