using UnityEngine;
using BoardGame.Audio;

public class DiceCollisionSound : MonoBehaviour
{
    private static int nextCollisionOrder;

    [SerializeField] private string groundTag = "Ground";
    [SerializeField] private string diceTag = "Dice";
    [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.25f;
    [SerializeField, Min(0f)] private float repeatSoundInterval = 0.06f;

    private float lastGroundSoundTime = -100f;
    private float lastDiceSoundTime = -100f;
    private float lastDisappearSoundTime = -100f;
    private int collisionOrder;
    private bool hasCollisionOrder;

    private void Awake()
    {
        EnsureCollisionOrder();
    }

    public void Configure(string groundObjectTag, string diceObjectTag)
    {
        EnsureCollisionOrder();
        groundTag = groundObjectTag;
        diceTag = diceObjectTag;
    }

    private void EnsureCollisionOrder()
    {
        if (!hasCollisionOrder)
        {
            collisionOrder = nextCollisionOrder++;
            hasCollisionOrder = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude < minimumImpactSpeed)
        {
            return;
        }

        Transform otherTransform = collision.collider != null
            ? collision.collider.transform
            : collision.transform;

        if (HasTagOrNameInHierarchy(otherTransform, groundTag))
        {
            PlaySound(SoundType.DiceHitGround, ref lastGroundSoundTime);
            return;
        }

        DiceCollisionSound otherDiceSound = otherTransform.GetComponentInParent<DiceCollisionSound>();
        bool isDice = HasTagInHierarchy(otherTransform, diceTag) || otherDiceSound != null;
        if (!isDice)
        {
            return;
        }

        // Unity sends this collision to both dice. Play the shared impact once.
        if (otherDiceSound != null && otherDiceSound != this &&
            collisionOrder > otherDiceSound.collisionOrder)
        {
            return;
        }

        PlaySound(SoundType.DiceHitDice, ref lastDiceSoundTime);
    }

    public void PlayDisappearSound()
    {
        PlaySound(SoundType.DiceDis, ref lastDisappearSoundTime);
    }

    private void PlaySound(SoundType soundType, ref float lastPlayTime)
    {
        AudioManager manager = AudioManager.Instance;


        manager.PlaySound(soundType);
        lastPlayTime = Time.time;
    }

    private static bool HasTagInHierarchy(Transform target, string expectedTag)
    {
        if (string.IsNullOrEmpty(expectedTag))
        {
            return false;
        }

        for (Transform current = target; current != null; current = current.parent)
        {
            if (current.gameObject.tag == expectedTag)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasTagOrNameInHierarchy(Transform target, string expectedTag)
    {
        if (string.IsNullOrEmpty(expectedTag))
        {
            return false;
        }

        for (Transform current = target; current != null; current = current.parent)
        {
            if (current.gameObject.tag == expectedTag || current.name == expectedTag)
            {
                return true;
            }
        }

        return false;
    }
}
