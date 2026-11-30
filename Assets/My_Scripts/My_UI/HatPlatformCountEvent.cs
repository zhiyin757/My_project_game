using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class HatPlatformCountEvent : MonoBehaviour
{
    private int Count;
    public float Waiting = 1f;

    [SerializeField] private UnityEvent<int> onCountReady = new UnityEvent<int>();

    private Coroutine delayRoutine;

    private void Start()
    {
        SendCountAfterDelay();
    }

    public void SendCountAfterDelay()
    {
        if (delayRoutine != null)
        {
            StopCoroutine(delayRoutine);
        }

        delayRoutine = StartCoroutine(WaitAndSendCount());
    }

    private IEnumerator WaitAndSendCount()
    {
        if (Waiting > 0f)
        {
            yield return new WaitForSeconds(Waiting);
        }

        onCountReady.Invoke(Count);
        delayRoutine = null;
    }
}
