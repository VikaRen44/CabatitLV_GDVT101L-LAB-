using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MedKitCollect : MonoBehaviour
{
    [Header("Collect")]
    public string playerTag = "Player";

    [Header("Heal")]
    [Min(1)] public int healHearts = 2;

    [Tooltip("If true, medkit won't be consumed when player is already full hearts.")]
    public bool requireMissingHearts = true;

    [Header("SFX")]
    public AudioClip collectClip;
    [Range(0f, 1f)] public float volume = 0.9f;

    [Header("Destroy")]
    public bool destroyImmediately = true;

    private bool _collected = false;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (!other.CompareTag(playerTag)) return;

        var health = other.GetComponentInParent<PlayerHealthSystem>();
        if (!health) return;

        if (requireMissingHearts && !health.CanHeal())
            return;

        bool healed = health.Heal(healHearts);

        // If for some reason it didn't heal (already full), don't consume (if requireMissingHearts is off, you can still choose)
        if (!healed && requireMissingHearts)
            return;

        _collected = true;

        if (collectClip && SfxPlayer.Instance != null)
            SfxPlayer.Instance.PlayOneShot(collectClip, volume);

        if (destroyImmediately)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
