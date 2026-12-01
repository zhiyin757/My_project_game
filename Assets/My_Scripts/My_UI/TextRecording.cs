using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays each disappearing die's face and the running total.</summary>
public class TextRecording : MonoBehaviour
{
    [SerializeField] private TMP_Text displayText;
    [SerializeField, Min(0f)] private float animationDuration = 0.3f;
    [SerializeField, Min(1f)] private float peakScaleMultiplier = 1.2f;

    private int total;
    private Transform animatedTransform;
    private Vector3 originalScale;
    private Coroutine animationRoutine;
    private readonly List<GameObject> layoutSpacers = new List<GameObject>();

    private void Awake()
    {
        Initialize();
    }

    public void ResetRecording()
    {
        Initialize();
        total = 0;
        if (displayText != null)
        {
            displayText.text = string.Empty;
        }

        StopAnimation();
    }

    public void RecordDie(int points)
    {
        Initialize();
        total += points;

        if (displayText != null)
        {
            displayText.text = $"+{points}     Total:{total}";
        }

        PlayChangeAnimation();
    }

    public void PlaceBelowInputs(
        RectTransform container,
        IList<TMP_InputField> inputFields,
        GridLayoutGroup grid,
        int columns)
    {
        Initialize();
        if (displayText == null || container == null || inputFields == null || inputFields.Count == 0)
        {
            return;
        }

        RectTransform textRect = displayText.rectTransform;
        if (textRect.parent == container && grid != null)
        {
            LayoutElement layoutElement = textRect.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = textRect.gameObject.AddComponent<LayoutElement>();
            }
            layoutElement.ignoreLayout = true;
        }

        columns = Mathf.Max(1, columns);
        UpdateLayoutSpacers(container, inputFields.Count, columns, grid);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(container);

        int lastRowStart = ((inputFields.Count - 1) / columns) * columns;
        float bottomY = float.PositiveInfinity;
        Vector3[] corners = new Vector3[4];

        for (int i = lastRowStart; i < inputFields.Count; i++)
        {
            TMP_InputField field = inputFields[i];
            if (field == null)
            {
                continue;
            }

            RectTransform fieldRect = field.GetComponent<RectTransform>();
            if (fieldRect == null)
            {
                continue;
            }

            fieldRect.GetWorldCorners(corners);
            for (int corner = 0; corner < corners.Length; corner++)
            {
                float localY = container.InverseTransformPoint(corners[corner]).y;
                bottomY = Mathf.Min(bottomY, localY);
            }
        }

        if (float.IsPositiveInfinity(bottomY))
        {
            return;
        }

        float verticalSpacing = grid != null ? grid.spacing.y : 0f;
        Vector3[] textCorners = new Vector3[4];
        textRect.GetWorldCorners(textCorners);
        float textTopY = float.NegativeInfinity;
        float textBottomY = float.PositiveInfinity;
        for (int corner = 0; corner < textCorners.Length; corner++)
        {
            float localY = container.InverseTransformPoint(textCorners[corner]).y;
            textTopY = Mathf.Max(textTopY, localY);
            textBottomY = Mathf.Min(textBottomY, localY);
        }

        float textHeight = textTopY - textBottomY;
        float targetTopY = bottomY - verticalSpacing;
        Vector3 currentLocalPosition = container.InverseTransformPoint(textRect.position);
        currentLocalPosition.y = targetTopY - textHeight * textRect.pivot.y;
        textRect.position = container.TransformPoint(currentLocalPosition);
    }

    private void UpdateLayoutSpacers(RectTransform container, int inputCount, int columns, GridLayoutGroup grid)
    {
        int requiredSpacers = 0;
        if (grid != null)
        {
            int cellsToFinishInputRow = (columns - inputCount % columns) % columns;
            requiredSpacers = cellsToFinishInputRow + 1;
        }

        while (layoutSpacers.Count < requiredSpacers)
        {
            GameObject spacer = new GameObject("TextRecordingLayoutSpacer", typeof(RectTransform));
            spacer.transform.SetParent(container, false);
            layoutSpacers.Add(spacer);
        }

        for (int i = 0; i < layoutSpacers.Count; i++)
        {
            GameObject spacer = layoutSpacers[i];
            if (spacer == null)
            {
                continue;
            }

            bool shouldBeActive = i < requiredSpacers;
            if (spacer.activeSelf != shouldBeActive)
            {
                spacer.SetActive(shouldBeActive);
            }

            if (shouldBeActive)
            {
                spacer.transform.SetAsLastSibling();
            }
        }
    }

    private void Initialize()
    {
        if (displayText == null)
        {
            displayText = GetComponent<TMP_Text>();
            if (displayText == null)
            {
                displayText = GetComponentInChildren<TMP_Text>(true);
            }
        }

        Transform target = displayText != null ? displayText.transform : transform;
        if (animatedTransform != target)
        {
            animatedTransform = target;
            originalScale = animatedTransform.localScale;
        }
    }

    private void PlayChangeAnimation()
    {
        StopAnimation();
        if (animatedTransform == null)
        {
            return;
        }

        animatedTransform.localScale = originalScale;
        animationRoutine = StartCoroutine(AnimateChange());
    }

    private IEnumerator AnimateChange()
    {
        float duration = Mathf.Max(0f, animationDuration);
        float halfDuration = duration * 0.5f;
        if (halfDuration <= 0f)
        {
            animatedTransform.localScale = originalScale;
            animationRoutine = null;
            yield break;
        }

        Vector3 peakScale = originalScale * peakScaleMultiplier;
        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            animatedTransform.localScale = Vector3.Lerp(
                originalScale,
                peakScale,
                Mathf.Clamp01(elapsed / halfDuration));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            animatedTransform.localScale = Vector3.Lerp(
                peakScale,
                originalScale,
                Mathf.Clamp01(elapsed / halfDuration));
            yield return null;
        }

        animatedTransform.localScale = originalScale;
        animationRoutine = null;
    }

    private void StopAnimation()
    {
        if (animationRoutine != null)
        {
            StopCoroutine(animationRoutine);
            animationRoutine = null;
        }

        if (animatedTransform != null)
        {
            animatedTransform.localScale = originalScale;
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < layoutSpacers.Count; i++)
        {
            if (layoutSpacers[i] != null)
            {
                Destroy(layoutSpacers[i]);
            }
        }
    }
}
