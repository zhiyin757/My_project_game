#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace Game
{
    [CreateAssetMenu(fileName = "NewGameConfigs.asset", menuName = "Game Configs", order = 1)]
    public class GameConfigs : ScriptableObject
    {
        private static GameConfigs s_Instance;

        public static GameConfigs Instance
        {
            get
            {
#if UNITY_EDITOR
                return Application.isPlaying ? s_Instance : EditorInstance;
#else
            return s_Instance;
#endif
            }
        }

        public void Initialize()
        {
            Debug.Assert(s_Instance == null, "A GameConfigs Instance already exist!");
            s_Instance = this;
        }

        // ─────────────────────── MAP ───────────────────────
        [Header("——— MAP ———")]
        [Space(5)]
        [Header("Tile Layout")]
        public float TileSpacing;
        public int VisibleTilesBehind = 2;
        public int VisibleTilesAhead = 5;

        [Header("Tile Feedback")]
        public float TilePressScale = 0.85f;
        public float TilePressDuration = 0.1f;
        public float TileRecoverDuration = 0.2f;

        [Header("Reward")]
        [Header("Fruit Collect")]
        public float TileRewardCollectDuration = 0.2f;
        public float TileRewardRestoreDuration = 0.3f;
        public float TileRewardRestoreDelay = 2;
        public float TileRewardScaleMultiplier = 0.3f;

        [Header("Fruit Hover")]
        public float TileRewardHoverSpeed = 1f;
        public float TileRewardHoverHeight = 0.05f;

        // ─────────────────────── PLAYER ───────────────────────
        [Header("——— PLAYER ———")]
        [Space(5)]
        [Header("Hop")]
        public float HopDuration = 0.3f;
        public float HopHeight = 0.8f;
        public float HopPause = 0.1f;

        [Header("Squash & Stretch")]
        public float StretchScaleY = 1.3f;
        public float SquashScaleY = 0.7f;
        public float SquashScaleXZ = 1.3f;
        public float SquashStretchDuration = 0.15f;
        public float TiltAngle = 15f;

        [Header("Reward Fly")]
        public float RewardFlyScatterRadius = 0.5f;
        public float RewardFlyScatterDuration = 0.3f;
        public float RewardFlyDuration = 0.4f;
        public float RewardFlyDelay = 0.05f;
        public float RewardFlyScaleMultiplier = 1f;
        public float RewardFlyEndScaleMultiplier = 0f;
        public float RewardFlyCameraDistance = 2f;

        [Header("Reward UI Punch")]
        public float RewardPunchScaleMultiplier = 1.3f;
        public float RewardPunchDuration = 0.2f;

        // ─────────────────────── DICE ───────────────────────
        [Header("——— DICE ———")]
        [Space(5)]
        [Header("Spawn")]
        public Vector3 DiceSpawnCenter = new Vector3(0f, 3f, 0f);
        public Vector3 DiceSpawnCircleRotation = new Vector3(0f, 0f, 0f);
        public float DiceSpawnCircleRadius = 0.5f;
        public int DiceSpawnFrameInterval = 5;
        public float DiceScale = 0.4f;
        public float DiceForceSpreadAngle = 20f;

        [Header("Physics")]
        [Header("Initial Force")]
        [Range(1f, 8f)]
        public float DiceInitialForceMin = 2f;
        [Range(1f, 8f)]
        public float DiceInitialForceMax = 5f;
        [Header("Initial Torque")]
        [Range(0f, 8f)]
        public float DiceInitialTorqueMin = 5f;
        [Range(0f, 8f)]
        public float DiceInitialTorqueMax = 15f;

        [Header("Simulation")]
        public int DiceSimulationFrames = 500;
        public float DiceSettleVelocityThreshold = 0.05f;
        public int DiceSettleDelayFrames = 50;
        [Range(0.5f, 3f)]
        public float DicePlaybackSpeed = 1f;

        [Header("Bounds")]
        public float DiceBoundsWidth = 4f;
        public float DiceBoundsLength = 4f;
        public float DiceBoundsHeight = 5f;

        [Header("Display")]
        public float DiceShowDuration = 1f;
        public float DiceDisappearDuration = 0.3f;

        // ─────────────────────── CAMERA ───────────────────────
        [Header("——— CAMERA ———")]
        [Space(5)]
        public Vector3 CameraOffset = new Vector3(0f, 10f, -6f);
        public Vector3 CameraRotation = new Vector3(55f, 0f, 0f);

#if UNITY_EDITOR
        private static GameConfigs s_EditorInstance;

        private static GameConfigs EditorInstance
        {
            get
            {
                if (s_EditorInstance == null)
                {
                    string[] guids = AssetDatabase.FindAssets("t:GameConfigs");
                    if (guids.Length > 0)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                        s_EditorInstance = AssetDatabase.LoadAssetAtPath<GameConfigs>(path);
                    }
                }

                return s_EditorInstance;
            }
        }
#endif
    }
}