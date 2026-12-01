using UnityEngine;

public class Fruit : MonoBehaviour
{
    private const float ReturnDelay = 2f;
    [SerializeField, Min(0.01f)] private float riseDuration = 0.3f;
    [SerializeField, Min(0f), Tooltip("Maximum vertical offset in local units.")]
    private float hoverAmplitude = 0.08f;
    [SerializeField, Min(0.01f), Tooltip("Seconds per full up-and-down cycle.")]
    private float hoverPeriod = 2f;
    [SerializeField, Tooltip("Renderer of the fruit body used for landing particle color.")]
    private Renderer colorSource;
    [SerializeField, Tooltip("Choose a representative color for fruit colored by a texture.")]
    private bool overrideParticleColor;
    [SerializeField] private Color particleColor = Color.white;

    private Transform platform;
    private Vector3 restLocalPosition;
    private float riseStartsAt = float.PositiveInfinity;
    private float hoverStartedAt;

    private void Start()
    {
        if (platform == null)
        {
            Initialize(transform.parent);
        }
    }

    public void Initialize(Transform parentPlatform)
    {
        platform = parentPlatform;
        restLocalPosition = transform.localPosition;
        hoverStartedAt = Time.time;
        if (colorSource == null)
        {
            foreach (Renderer candidate in GetComponentsInChildren<Renderer>(true))
            {
                if (candidate is SpriteRenderer || candidate is MeshRenderer || candidate is SkinnedMeshRenderer)
                {
                    colorSource = candidate;
                    break;
                }
            }
        }
    }

    public bool TryGetParticleColor(out Color color)
    {
        color = particleColor;
        if (overrideParticleColor)
            return true;
        if (colorSource == null)
            return false;

        Material material = colorSource.sharedMaterial;
        color = Color.white;
        bool hasTint = false;
        if (material != null && material.HasProperty("_BaseColor"))
        {
            color = material.GetColor("_BaseColor");
            hasTint = true;
        }
        else if (material != null && material.HasProperty("_Color"))
        {
            color = material.GetColor("_Color");
            hasTint = true;
        }
        if (colorSource is SpriteRenderer sprite)
        {
            color *= sprite.color;
            return true;
        }
        return hasTint;
    }

    private void LateUpdate()
    {
        if (!float.IsPositiveInfinity(riseStartsAt))
        {
            return;
        }

        float phase = (Time.time - hoverStartedAt) * (2f * Mathf.PI) / Mathf.Max(0.01f, hoverPeriod);
        float offset = Mathf.Sin(phase) * hoverAmplitude;
        transform.localPosition = restLocalPosition + Vector3.up * offset;
    }

    public void HideOnLanding()
    {
        riseStartsAt = float.PositiveInfinity;
        gameObject.SetActive(false);
    }

    public void ReturnAfterDeparture()
    {
        riseStartsAt = Time.time + ReturnDelay;
    }

    // The platform ticks this even while the fruit GameObject is inactive.
    public void UpdateReturn()
    {
        if (Time.time < riseStartsAt)
        {
            return;
        }

        Vector3 start = platform.position;
        if (!gameObject.activeSelf)
        {
            transform.position = start;
            riseStartsAt = Time.time;
            gameObject.SetActive(true);
        }

        float t = Mathf.Clamp01((Time.time - riseStartsAt) / Mathf.Max(0.01f, riseDuration));
        Vector3 destination = platform.TransformPoint(restLocalPosition);
        transform.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, t));
        if (t >= 1f)
        {
            riseStartsAt = float.PositiveInfinity;
            hoverStartedAt = Time.time;
        }
    }
}
