using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class FruitReward : MonoBehaviour
{
    [SerializeField] private TMP_Text countText;
    [SerializeField, Tooltip("Optional stable save ID. Defaults to the fruit prefab name.")]
    private string fruitSaveId;
    [SerializeField, Min(1f)] private float peakScale = 1.2f;
    [SerializeField, Min(0.01f)] private float pulseDuration = 0.24f;

    public RectTransform TargetRect => (RectTransform)transform;

    private Vector3 restScale;
    private Coroutine pulse;

    private void OnEnable()
    {
        if (countText == null)
            countText = GetComponentInChildren<TMP_Text>(true);
        RefreshCount();
    }

    public void BindFruit(GameObject prefab)
    {
        if (string.IsNullOrWhiteSpace(fruitSaveId))
            fruitSaveId = prefab.name;
        RefreshCount();
    }

    private void RefreshCount()
    {
        if (countText != null)
            countText.text = string.IsNullOrWhiteSpace(fruitSaveId)
                ? (fruitSaveId + ":  0")
                : (fruitSaveId +":  " +Playerprefs_data.LoadFruitCount(fruitSaveId).ToString());
    }

    // Called exactly once by a mini fruit when its flight reaches this icon.
    public void ReceiveFruit()
    {
        if (!isActiveAndEnabled || string.IsNullOrWhiteSpace(fruitSaveId))
            return;

        int total = Playerprefs_data.AddFruit(fruitSaveId);
        if (countText != null)
            countText.text = fruitSaveId +":  " + total.ToString();
        PlayReceiveAnimation();
    }

    public void PlayReceiveAnimation()
    {
        if (!isActiveAndEnabled)
            return;

        if (pulse == null)
            restScale = TargetRect.localScale;
        else
            StopCoroutine(pulse);

        // A second arrival starts from the size already on screen.
        pulse = StartCoroutine(AnimateReceipt(TargetRect.localScale));
    }

    private IEnumerator AnimateReceipt(Vector3 startScale)
    {
        Vector3 enlarged = restScale * Mathf.Max(1f, peakScale);
        float duration = Mathf.Max(0.01f, pulseDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            if (t < 0.5f)
                TargetRect.localScale = Vector3.Lerp(startScale, enlarged, Mathf.SmoothStep(0f, 1f, t * 2f));
            else
                TargetRect.localScale = Vector3.Lerp(enlarged, restScale, Mathf.SmoothStep(0f, 1f, t * 2f - 1f));

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        TargetRect.localScale = restScale;
        pulse = null;
    }

    private void OnDisable()
    {
        if (pulse == null)
            return;

        StopCoroutine(pulse);
        pulse = null;
        TargetRect.localScale = restScale;
    }
}
