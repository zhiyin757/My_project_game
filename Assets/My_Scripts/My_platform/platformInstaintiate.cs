using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class platformInstaintiate : MonoBehaviour
{
    private const int InitialPlatformCount = 17;
    private const int OpeningPlatformCount = 10;

    [SerializeField] private GameObject platform;
    [SerializeField] private Transform platformMng;
    [SerializeField] private Transform hat;
    [SerializeField, Min(0.01f)] private float platformSpacing = 2f;
    [SerializeField, Min(0.01f)] private float moveDuration = 0.35f;
    [SerializeField] private AllPlatform_Data platformData;

    [System.Serializable]
    public struct FruitRewardBinding
    {
        public GameObject fruitPrefab;
        public FruitReward rewardIcon;
    }

    [Header("Fruit UI")]
    [Tooltip("Pair each fruit prefab in AllPlatform_Data with its Canvas reward icon.")]
    public List<FruitRewardBinding> fruitRewardTargets = new List<FruitRewardBinding>();

    private sealed class PlatformEntry
    {
        public Transform Tile;
        public Transform LandingCenter;
        public Vector3 LocalTopCenter;
        public Vector3 MoveStart;
        public int TypeIndex;
        public Playerprefs_data Display;
        public Fruit Fruit;
        public Fruit_To_UI FruitEffect;
        public FruitReward RewardIcon;
    }

    private readonly List<PlatformEntry> platforms = new List<PlatformEntry>(InitialPlatformCount);
    private readonly Dictionary<GameObject, FruitReward> rewardsByPrefab = new Dictionary<GameObject, FruitReward>();
    private PlatformEntry occupiedPlatform;
    private Coroutine movementRoutine;
    private int queuedMoveCount;
    private int firstPlatformNumber;

    private void Start()
    {
        if (platformMng == null || !platformMng.gameObject.scene.IsValid())
            platformMng = FindScenePlatformMng();
        if (hat == null)
        {
            HatJumping sceneHat = FindAnyObjectByType<HatJumping>();
            if (sceneHat != null)
                hat = sceneHat.transform;
        }
        if (platform == null || platformMng == null || hat == null)
        {
            Debug.LogError("Assign the platform prefab, PlatformMng and Hat on the platform generator.", this);
            enabled = false;
            return;
        }

        if (platformData == null)
            platformData = AllPlatform_Data.Instance;
        if (platformData.AllTypeCount == 0)
        {
            Debug.LogError("Add at least one platform type to AllPlatform_Data.", this);
            enabled = false;
            return;
        }

        BindFruitRewards();

        var saved = Playerprefs_data.LoadRow(OpeningPlatformCount, InitialPlatformCount, platformData.AllTypeCount);
        int count = saved != null ? saved.count : OpeningPlatformCount;
        firstPlatformNumber = saved != null ? saved.firstNumber : 0;
        int hatSlot = count - OpeningPlatformCount;
        Vector3 origin = new Vector3(hat.position.x, transform.position.y, hat.position.z);
        for (int i = 0; i < count; i++)
        {
            Vector3 position = origin + Vector3.right * ((i - hatSlot) * platformSpacing);
            int typeIndex = saved != null ? saved.typeIndices[i] : Random.Range(0, platformData.AllTypeCount);
            platforms.Add(CreatePlatform(position, typeIndex));
        }
        RefreshPlatformNumbers();
        occupiedPlatform = platforms[hatSlot];
        if (occupiedPlatform.Fruit != null)
            occupiedPlatform.Fruit.HideOnLanding();
        if (saved == null)
            SaveCurrentRow();
    }

    private void BindFruitRewards()
    {
        foreach (FruitRewardBinding binding in fruitRewardTargets)
        {
            if (binding.fruitPrefab == null || binding.rewardIcon == null)
                continue;
            if (rewardsByPrefab.ContainsKey(binding.fruitPrefab))
            {
                Debug.LogWarning($"Multiple reward icons for {binding.fruitPrefab.name}. Using the first binding.", this);
                continue;
            }
            rewardsByPrefab.Add(binding.fruitPrefab, binding.rewardIcon);
            binding.rewardIcon.BindFruit(binding.fruitPrefab);
        }

        for (int i = 0; i < platformData.AllTypeCount; i++)
        {
            GameObject prefab = platformData.GetAllType(i).Fruit;
            if (prefab != null && !rewardsByPrefab.ContainsKey(prefab))
            {
                Debug.LogWarning($"Assign a Fruit Reward Targets entry for {prefab.name} to enable flight to the UI.", this);
                rewardsByPrefab.Add(prefab, null);
            }
        }
    }

    private PlatformEntry CreatePlatform(Vector3 position, int typeIndex)
    {
        Platform_Type type = platformData.GetAllType(typeIndex);
        GameObject instance = Instantiate(platform, position, transform.rotation, platformMng);
        Transform tile = instance.transform;
        tile.localScale = Vector3.one * 2f;

        var display = instance.GetComponentInChildren<Playerprefs_data>(true);
        if (display == null)
            display = instance.AddComponent<Playerprefs_data>();
        display.Initialize(instance, type.tileColor);

        Transform center = FindCenter(tile);
        Vector3 top = center != null ? center.position : tile.position;
        Bounds? tileBounds = null;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
        {
            if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer || renderer is SpriteRenderer) ||
                renderer.GetComponentInParent<TMP_Text>() != null)
                continue;

            renderer.material.color = type.tileColor;
            if (renderer.enabled)
            {
                Bounds bounds = tileBounds ?? renderer.bounds;
                bounds.Encapsulate(renderer.bounds);
                tileBounds = bounds;
            }
        }
        if (tileBounds.HasValue)
        {
            top = tileBounds.Value.center;
            top.y = tileBounds.Value.max.y;
        }

        var entry = new PlatformEntry
        {
            Tile = tile,
            LandingCenter = center != null ? center : tile,
            LocalTopCenter = tile.InverseTransformPoint(top),
            TypeIndex = typeIndex,
            Display = display
        };
        if (type.Fruit != null)
        {
            if (center == null)
            {
                Debug.LogError("The platform prefab needs a child named Center to place its fruit.", instance);
            }
            else
            {
                GameObject fruitObject = Instantiate(type.Fruit, center.position, center.rotation, platformMng);
                fruitObject.transform.localScale = Vector3.one * 0.5f;
                fruitObject.transform.SetParent(tile, true);
                if (!fruitObject.TryGetComponent(out entry.Fruit))
                    entry.Fruit = fruitObject.AddComponent<Fruit>();
                entry.Fruit.Initialize(tile);
                entry.FruitEffect = fruitObject.GetComponentInChildren<Fruit_To_UI>(true);
                if (entry.FruitEffect == null)
                    entry.FruitEffect = fruitObject.AddComponent<Fruit_To_UI>();
                rewardsByPrefab.TryGetValue(type.Fruit, out entry.RewardIcon);
            }
        }
        return entry;
    }

    public void HatLandedAt(Vector3 position)
    {
        float nearestDistanceSq = platformSpacing * platformSpacing * 0.25f;
        PlatformEntry nearest = null;
        foreach (PlatformEntry entry in platforms)
        {
            Vector3 offset = Vector3.ProjectOnPlane(entry.LandingCenter.position - position, transform.up);
            float distanceSq = offset.sqrMagnitude;
            if (distanceSq <= nearestDistanceSq)
            {
                nearestDistanceSq = distanceSq;
                nearest = entry;
            }
        }

        if (nearest == occupiedPlatform)
            return;
        HatLeftPlatform();
        occupiedPlatform = nearest;
        if (nearest == null)
            return;

        nearest.Display.PlayLandingParticles();
        if (nearest.Fruit != null)
        {
            if (nearest.RewardIcon != null && nearest.Fruit.gameObject.activeInHierarchy)
            {
                Vector3 origin = nearest.Tile.TransformPoint(nearest.LocalTopCenter);
                nearest.FruitEffect.Play(nearest.Fruit, origin, nearest.Tile.up, nearest.RewardIcon);
            }
            nearest.Fruit.HideOnLanding();
        }
    }

    public void HatLeftPlatform()
    {
        if (occupiedPlatform != null && occupiedPlatform.Fruit != null)
            occupiedPlatform.Fruit.ReturnAfterDeparture();
        occupiedPlatform = null;
    }

    private void Update()
    {
        // The fruit is inactive during its return delay, so the platform advances its timer.
        foreach (PlatformEntry entry in platforms)
        {
            if (entry.Fruit != null)
                entry.Fruit.UpdateReturn();
        }
    }

    public void MovePlatformsBackward()
    {
        if (!isActiveAndEnabled || platforms.Count == 0)
            return;

        queuedMoveCount++;
        if (movementRoutine == null)
            movementRoutine = StartCoroutine(RunQueuedMoves());
    }

    private IEnumerator RunQueuedMoves()
    {
        while (queuedMoveCount > 0)
        {
            queuedMoveCount--;
            foreach (PlatformEntry entry in platforms)
                entry.MoveStart = entry.Tile.position;

            bool atCapacity = platforms.Count >= InitialPlatformCount;
            int firstMovingIndex = atCapacity ? 1 : 0;
            Vector3 rightmostSlot = platforms[platforms.Count - 1].MoveStart;
            Vector3 leftStep = Vector3.left * platformSpacing;
            float duration = Mathf.Max(0.01f, moveDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                for (int i = firstMovingIndex; i < platforms.Count; i++)
                    platforms[i].Tile.position = platforms[i].MoveStart + leftStep * t;
            }

            if (atCapacity)
            {
                PlatformEntry oldest = platforms[0];
                platforms.RemoveAt(0);
                firstPlatformNumber++;
                if (occupiedPlatform == oldest)
                    occupiedPlatform = null;
                Destroy(oldest.Tile.gameObject);
            }
            platforms.Add(CreatePlatform(rightmostSlot, Random.Range(0, platformData.AllTypeCount)));
            RefreshPlatformNumbers();
            SaveCurrentRow();
        }
        movementRoutine = null;
    }

    // Older ThrowDice scripts call this at the start of a jump sequence.
    // HatJumping owns the count and queues one platform shift per take-off.
    public void SetMoveCount(int count)
    {
        CancelPendingMoves();
    }

    public void CancelPendingMoves()
    {
        queuedMoveCount = 0;
        if (movementRoutine == null)
            return;

        StopCoroutine(movementRoutine);
        movementRoutine = null;
        foreach (PlatformEntry entry in platforms)
        {
            if (entry.Tile != null)
                entry.Tile.position = entry.MoveStart;
        }
    }

    private void OnDisable()
    {
        CancelPendingMoves();
    }

    private void RefreshPlatformNumbers()
    {
        for (int i = 0; i < platforms.Count; i++)
            platforms[i].Display.SetNumber(firstPlatformNumber + i);
    }

    private void SaveCurrentRow()
    {
        int[] typeIndices = new int[platforms.Count];
        for (int i = 0; i < platforms.Count; i++)
            typeIndices[i] = platforms[i].TypeIndex;
        Playerprefs_data.SaveRow(firstPlatformNumber, typeIndices);
    }

    private static Transform FindCenter(Transform tile)
    {
        foreach (Transform child in tile.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Center")
                return child;
        }
        return null;
    }

    private static Transform FindScenePlatformMng()
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.name == "PlatformMng" && candidate.scene.IsValid() && candidate.scene.isLoaded)
                return candidate.transform;
        }
        return null;
    }
}
