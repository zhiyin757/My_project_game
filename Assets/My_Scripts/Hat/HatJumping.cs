using System.Collections;
using BoardGame.Audio;
using UnityEngine;

public class HatJumping : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string jumpStateName = "Base Layer.Jump";
    [SerializeField] private string emptyStateName = "Base Layer.Empty";
    [SerializeField] private string jumpTriggerName = "Jump";
    [SerializeField] private string emptyTriggerName = "Empty";
    [SerializeField] private int animatorLayer;
    [SerializeField] private platformInstaintiate platformController;
    [SerializeField, Tooltip("Optional point at the bottom of the hat used to locate the landing platform.")]
    private Transform landingPoint;

    public int JumpCount;

    private Coroutine jumpRoutine;
    private int jumpsStarted;
    private bool awaitingLanding;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    public void SetJumpCount(int count)
    {
        JumpCount = Mathf.Max(0, count);
        jumpsStarted = 0;
        awaitingLanding = false;

        if (jumpRoutine != null)
        {
            StopCoroutine(jumpRoutine);
            jumpRoutine = null;
        }

        if (animator == null)
        {
            Debug.LogError("Assign an Animator to HatJumping or add one to the Hat object.", this);
            return;
        }

        if (JumpCount > 0)
        {
            jumpRoutine = StartCoroutine(PlayJumps());
        }
        else
        {
            animator.ResetTrigger(jumpTriggerName);
            animator.SetTrigger(emptyTriggerName);
        }
    }

    /// <summary>
    /// Add an Animation Event named OnJumpStarted near the take-off frame of
    /// the looping Jump clip. The first jump and every repeated jump each
    /// advance the platform queue once.
    /// </summary>
    public void OnJumpStarted()
    {
        if (JumpCount <= 0 || jumpRoutine == null || jumpsStarted >= JumpCount)
        {
            return;
        }

        jumpsStarted++;
        awaitingLanding = true;
        if (platformController != null)
        {
            platformController.HatLeftPlatform();
            platformController.MovePlatformsBackward();
        }
    }

    public void SetPlatformController(platformInstaintiate controller)
    {
        platformController = controller;
    }

    public void PlayHatHop()
    {
        AudioManager.Instance?.PlaySound(SoundType.PlayerLand);
    }

    public void PlayHatLand()
    {
        if (awaitingLanding)
        {
            awaitingLanding = false;
            if (platformController != null)
            {
                platformController.HatLandedAt(landingPoint != null ? landingPoint.position : transform.position);
            }
        }

        
    }

    private IEnumerator PlayJumps()
    {
        if (JumpCount <= 0)
        {
            animator.SetTrigger(emptyTriggerName);
            jumpRoutine = null;
            yield break;
        }

        animator.ResetTrigger(emptyTriggerName);
        animator.ResetTrigger(jumpTriggerName);
        animator.SetTrigger(jumpTriggerName);

        float startWait = 0f;
        while (startWait < 2f)
        {
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(animatorLayer);
            if (current.IsName(jumpStateName) && !animator.IsInTransition(animatorLayer))
            {
                break;
            }

            startWait += Time.deltaTime;
            yield return null;
        }

        AnimatorStateInfo jumpState = animator.GetCurrentAnimatorStateInfo(animatorLayer);
        if (!jumpState.IsName(jumpStateName))
        {
            Debug.LogError("Jump state did not start. Check the Jump trigger and state name.", this);
            jumpRoutine = null;
            yield break;
        }

        // The Jump state must use a looping animation. normalizedTime's integer
        // part counts completed loops, so wait for the requested number.
        while (jumpState.IsName(jumpStateName) && jumpState.normalizedTime < JumpCount)
        {
            yield return null;
            jumpState = animator.GetCurrentAnimatorStateInfo(animatorLayer);
        }

        if (jumpsStarted < JumpCount)
        {
            Debug.LogWarning(
                "Fewer jump Animation Events fired than the requested jumps. Add OnJumpStarted near the take-off frame of the looping Jump clip.",
                this);
        }

        animator.ResetTrigger(jumpTriggerName);
        animator.SetTrigger(emptyTriggerName);

        float emptyWait = 0f;
        while (emptyWait < 2f)
        {
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(animatorLayer);
            if (current.IsName(emptyStateName) && !animator.IsInTransition(animatorLayer))
            {
                break;
            }

            emptyWait += Time.deltaTime;
            yield return null;
        }

        if (emptyWait >= 2f)
        {
            Debug.LogError("Empty state did not start. Check the empty trigger and state name.", this);
        }

        jumpRoutine = null;
    }

}
