using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public class Fruit_To_UI : MonoBehaviour
{
    private const float HoldDuration = 0.3f;
    [SerializeField] private Camera worldCamera;
    [Header("Mini Fruit")]
    [FormerlySerializedAs("miniScale"), Min(0.01f), Tooltip("Size of each mini fruit relative to the original. 0.35 means 35%.")]
    public float miniFruitScale = 0.5f;
    [FormerlySerializedAs("scatterRadius"), Min(0f), Tooltip("Maximum scatter distance along the platform surface, in world units.")]
    public float maxScatterRadius = 2f;
    [SerializeField, Min(0f)] private float scatterHeight = 0.5f;
    [SerializeField, Min(0.01f)] private float scatterDuration = 0.5f;
    [SerializeField, Min(0.01f)] private float flightDuration = 0.45f;
    [SerializeField, Min(0f)] private float arrivalSpacing = 0.08f;

    // Snapshot the prefab settings before the landed-on fruit is hidden or despawned.
    private struct Motion
    {
        public float Radius, Height, ScatterTime, FlightTime, ArrivalSpacing;
    }

    public void Play(Fruit source, Vector3 topCenter, Vector3 platformUp, FruitReward target)
    {
        if (!isActiveAndEnabled || source == null || target == null || !target.isActiveAndEnabled)
            return;

        Camera sceneCamera = worldCamera != null ? worldCamera : Camera.main;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (sceneCamera == null || canvas == null)
            return;

        var burstRoot = new GameObject("Fruit burst");
        if (burstRoot.scene != source.gameObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(burstRoot, source.gameObject.scene);
        var burst = burstRoot.AddComponent<FruitBurstPlayback>();
        // Only copy the visible model. The real fruit's scripts, audio, and physics stay on the platform.
        Transform first = new GameObject("Mini fruit").transform;
        first.SetParent(burst.transform, false);
        first.SetPositionAndRotation(topCenter, source.transform.rotation);
        first.localScale = source.transform.lossyScale * miniFruitScale;
        if (!CopyVisuals(source.transform, first, burst.BakedMeshes))
        {
            Destroy(burstRoot);
            return;
        }

        Vector3 up = platformUp.sqrMagnitude > 0.0001f ? platformUp.normalized : Vector3.up;
        var motion = new Motion
        {
            Radius = maxScatterRadius,
            Height = scatterHeight,
            ScatterTime = scatterDuration,
            FlightTime = flightDuration,
            ArrivalSpacing = arrivalSpacing
        };
        burst.StartCoroutine(Animate(burst, first, topCenter, up, sceneCamera, canvas.rootCanvas, target, motion));
    }

    private static IEnumerator Animate(FruitBurstPlayback burst, Transform first, Vector3 origin, Vector3 up,
        Camera sceneCamera, Canvas canvas, FruitReward target, Motion motion)
    {
        int count = Random.Range(3, 6);
        var pieces = new Transform[count];
        var offsets = new Vector3[count];
        Vector3 tangent = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        float startingAngle = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            pieces[i] = i == 0 ? first : Instantiate(first, burst.transform, true);
            float angle = startingAngle + (i + Random.Range(-0.15f, 0.15f)) * 360f / count;
            Vector3 direction = Quaternion.AngleAxis(angle, up) * tangent;
            offsets[i] = direction * (motion.Radius * Random.Range(0.75f, 1f)) + up * (motion.Height * 0.25f);
        }

        for (float elapsed = 0f; elapsed < motion.ScatterTime; elapsed += Time.deltaTime)
        {
            float t = elapsed / motion.ScatterTime;
            for (int i = 0; i < count; i++)
                pieces[i].position = origin + offsets[i] * (1f - (1f - t) * (1f - t))
                    + up * (motion.Height * Mathf.Sin(Mathf.PI * t));
            yield return null;
        }
        for (int i = 0; i < count; i++)
            pieces[i].position = origin + offsets[i];
        yield return new WaitForSeconds(HoldDuration);

        int remaining = count;
        for (float elapsed = 0f; remaining > 0; elapsed += Time.deltaTime)
        {
            if (target == null || !target.isActiveAndEnabled || canvas == null || sceneCamera == null)
                break;

            RectTransform icon = target.TargetRect;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (canvas.renderMode == RenderMode.WorldSpace && uiCamera == null)
                uiCamera = sceneCamera;
            Vector2 iconPixel = RectTransformUtility.WorldToScreenPoint(uiCamera, icon.TransformPoint(icon.rect.center));

            for (int i = 0; i < count; i++)
            {
                if (pieces[i] == null)
                    continue;

                Vector3 start = origin + offsets[i];
                float depth = Mathf.Max(sceneCamera.nearClipPlane + 0.01f, sceneCamera.WorldToScreenPoint(start).z);
                Vector3 end = sceneCamera.ScreenToWorldPoint(new Vector3(iconPixel.x, iconPixel.y, depth));
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, motion.FlightTime + i * motion.ArrivalSpacing));
                pieces[i].position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f)
                {
                    pieces[i].gameObject.SetActive(false);
                    Destroy(pieces[i].gameObject);
                    pieces[i] = null;
                    remaining--;
                    target.ReceiveFruit();
                }
            }
            if (remaining > 0)
                yield return null;
        }
        Destroy(burst.gameObject);
    }

    private static bool CopyVisuals(Transform source, Transform copy, List<Mesh> bakedMeshes)
    {
        copy.gameObject.layer = source.gameObject.layer;
        Renderer original = source.GetComponent<Renderer>();
        Renderer visual = null;
        if (original != null && original.enabled)
        {
            if (original is SpriteRenderer sprite && sprite.sprite != null)
            {
                var result = copy.gameObject.AddComponent<SpriteRenderer>();
                result.sprite = sprite.sprite;
                result.color = sprite.color;
                result.flipX = sprite.flipX;
                result.flipY = sprite.flipY;
                result.drawMode = sprite.drawMode;
                result.size = sprite.size;
                visual = result;
            }
            else
            {
                Mesh mesh = null;
                if (original is SkinnedMeshRenderer skin && skin.sharedMesh != null)
                {
                    mesh = new Mesh();
                    skin.BakeMesh(mesh);
                    bakedMeshes.Add(mesh);
                }
                else if (original is MeshRenderer && source.TryGetComponent(out MeshFilter filter))
                {
                    mesh = filter.sharedMesh;
                }
                if (mesh != null)
                {
                    copy.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    visual = copy.gameObject.AddComponent<MeshRenderer>();
                }
            }
        }
        if (visual != null)
        {
            visual.sharedMaterials = original.sharedMaterials;
            visual.sortingLayerID = original.sortingLayerID;
            visual.sortingOrder = original.sortingOrder;
            if (original.HasPropertyBlock())
            {
                var properties = new MaterialPropertyBlock();
                original.GetPropertyBlock(properties);
                visual.SetPropertyBlock(properties);
            }
        }

        bool hasVisual = visual != null;
        foreach (Transform child in source)
        {
            if (!child.gameObject.activeSelf)
                continue;

            Transform childCopy = new GameObject(child.name).transform;
            childCopy.SetParent(copy, false);
            childCopy.localPosition = child.localPosition;
            childCopy.localRotation = child.localRotation;
            childCopy.localScale = child.localScale;
            hasVisual |= CopyVisuals(child, childCopy, bakedMeshes);
        }
        return hasVisual;
    }

}
