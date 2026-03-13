using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MedKitCollect : MonoBehaviour
{
    [Header("Collect")]
    public string playerTag = "Player";

    [Header("Heal")]
    [Min(1)] public int healHearts = 2;
    public bool requireMissingHearts = true;

    [Header("SFX")]
    public AudioClip collectClip;
    [Range(0f, 1f)] public float volume = 0.9f;

    [Header("Collect VFX")]
    [Tooltip("Assign a VFX object that is a CHILD of this medkit.")]
    public GameObject collectVfxObject;

    [Tooltip("How long before the medkit object is destroyed.")]
    public float destroyDelay = 2f;

    private bool _collected = false;

    private Collider _col;
    private Renderer[] _renderers;

    void Awake()
    {
        _col = GetComponent<Collider>();
        _renderers = GetComponentsInChildren<Renderer>(true);

        if (_col) _col.isTrigger = true;

        if (collectVfxObject)
            collectVfxObject.SetActive(false);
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
        if (!healed && requireMissingHearts)
            return;

        _collected = true;

        PlayCollectEffect();

        if (collectClip && SfxPlayer.Instance != null)
            SfxPlayer.Instance.PlayOneShot(collectClip, volume);
    }

    void PlayCollectEffect()
    {
        if (_col) _col.enabled = false;

        // Hide medkit visuals
        foreach (var r in _renderers)
            r.enabled = false;

        // Activate VFX
        if (collectVfxObject)
        {
            collectVfxObject.SetActive(true);

            ParticleSystem[] systems = collectVfxObject.GetComponentsInChildren<ParticleSystem>(true);

            foreach (ParticleSystem ps in systems)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(true);
            }
        }

        Destroy(gameObject, destroyDelay);
    }
}