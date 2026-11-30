using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class platformInstaintiate : MonoBehaviour
{
    private const int InitialPlatformCount = 19;

    [SerializeField] private GameObject platform;
    [SerializeField] private Transform platformMng;
    [SerializeField] private float platformSpacing = 2f;
    [SerializeField] private float moveDuration = 0.35f;
    [SerializeField] private AllPlatform_Data platformData;
    private int x;

    private readonly List<PlatformEntry> platforms = new List<PlatformEntry>();
    private bool isMoving;
    private int queuedMoveCount;
    private Coroutine movementRoutine;

    private sealed class PlatformEntry
    {
        public GameObject Object;
        public GameObject Fruit;
        public Vector3 FruitOffset;
    }

    private void Start()
    {
        if (platform == null)
        {
            Debug.LogError("Assign the platform prefab in the Inspector.", this);
            enabled = false;
            return;
        }

        if (platformMng == null || !platformMng.gameObject.scene.IsValid())
        {
            platformMng = FindScenePlatformMng();
        }

        if (platformMng == null)
        {
            Debug.LogError("Assign the PlatformMng object in the Inspector or name it 'PlatformMng'.", this);
            enabled = false;
            return;
        }

        if (platformData == null)
        {
            platformData = AllPlatform_Data.Instance;
        }

        if (platformData.AllTypeCount == 0)
        {
            Debug.LogError("AllPlatform_Data has no entries in Alltype.", this);
            enabled = false;
            return;
        }

        Vector3 forward = transform.forward;
        for (int i = 0; i < InitialPlatformCount; i++)
        {
            Vector3 position = transform.position + forward * platformSpacing * (i + 1);
            PlatformEntry entry = CreatePlatform(position);
            if (entry != null)
            {
                platforms.Add(entry);
            }
        }
    }

    /// <summary>Queues one smooth queue shift, normally from the hat landing animation event.</summary>
    public void MovePlatformsBackward()
    {
        if (x <= 0 || platforms.Count == 0)
        {
            return;
        }

        queuedMoveCount++;
        TryStartQueuedMove();
    }

    public void SetMoveCount(int count)
    {
        if (movementRoutine != null)
        {
            StopCoroutine(movementRoutine);
            movementRoutine = null;
        }

        isMoving = false;
        queuedMoveCount = 0;
        x = Mathf.Max(0, count);
    }

    private void TryStartQueuedMove()
    {
        if (isMoving || queuedMoveCount <= 0 || x <= 0 || platforms.Count == 0)
        {
            return;
        }

        queuedMoveCount--;
        movementRoutine = StartCoroutine(MovePlatformsBackwardRoutine());
    }

    private IEnumerator MovePlatformsBackwardRoutine()
    {
        isMoving = true;

        int movingCount = platforms.Count - 1;
        Vector3 headPosition = platforms[0].Object.transform.position;
        Vector3[] startPositions = new Vector3[movingCount];
        Vector3[] targetPositions = new Vector3[movingCount];

        for (int i = 0; i < movingCount; i++)
        {
            startPositions[i] = platforms[i].Object.transform.position;
            targetPositions[i] = platforms[i + 1].Object.transform.position;
        }

        float duration = Mathf.Max(0.01f, moveDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            for (int i = 0; i < movingCount; i++)
            {
                Vector3 position = Vector3.Lerp(startPositions[i], targetPositions[i], t);
                platforms[i].Object.transform.position = position;
                if (platforms[i].Fruit != null)
                {
                    platforms[i].Fruit.transform.position = position + platforms[i].FruitOffset;
                }
            }

            yield return null;
        }

        for (int i = 0; i < movingCount; i++)
        {
            platforms[i].Object.transform.position = targetPositions[i];
            if (platforms[i].Fruit != null)
            {
                platforms[i].Fruit.transform.position = targetPositions[i] + platforms[i].FruitOffset;
            }
        }

        PlatformEntry tail = platforms[platforms.Count - 1];
        platforms.RemoveAt(platforms.Count - 1);
        Destroy(tail.Object);
        if (tail.Fruit != null)
        {
            Destroy(tail.Fruit);
        }

        PlatformEntry newHead = CreatePlatform(headPosition);
        if (newHead != null)
        {
            platforms.Insert(0, newHead);
        }

        x = Mathf.Max(0, x - 1);
        isMoving = false;
        movementRoutine = null;
        TryStartQueuedMove();
    }

    private PlatformEntry CreatePlatform(Vector3 position)
    {
        int typeIndex = Random.Range(0, platformData.AllTypeCount);
        Platform_Type type = platformData.GetAllType(typeIndex);

        Quaternion platformRotation = transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        GameObject platformObject = Instantiate(platform, position, platformRotation, platformMng);
        platformObject.transform.localScale = new Vector3(2f, 2f, 2f);
        Renderer[] renderers = platformObject.GetComponentsInChildren<Renderer>();
        foreach (Renderer platformRenderer in renderers)
        {
            platformRenderer.material.color = type.tileColor;
        }

        GameObject fruitObject = null;
        Vector3 fruitOffset = Vector3.zero;
        if (type.Fruit != null)
        {
            Transform center = FindCenter(platformObject.transform);
            if (center == null)
            {
                Debug.LogError("The platform prefab must contain a child object named 'Center'.", platformObject);
            }
            else
            {
                fruitObject = Instantiate(type.Fruit, center.position, center.rotation, platformMng);
                fruitObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
                fruitOffset = fruitObject.transform.position - platformObject.transform.position;
            }
        }

        return new PlatformEntry
        {
            Object = platformObject,
            Fruit = fruitObject,
            FruitOffset = fruitOffset
        };
    }

    private Transform FindCenter(Transform root)
    {
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.name == "Center")
            {
                return child;
            }
        }

        return null;
    }

    private Transform FindScenePlatformMng()
    {
        // FindObjectsOfTypeAll also finds inactive scene objects. The scene check
        // filters out prefab assets, which cannot be used as Instantiate parents.
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (GameObject candidate in objects)
        {
            if (candidate.name == "PlatformMng" && candidate.scene.IsValid())
            {
                return candidate.transform;
            }
        }

        return null;
    }
}
