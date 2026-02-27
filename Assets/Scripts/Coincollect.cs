using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CoinCollect : MonoBehaviour
{
    [Header("Collect")]
    public string playerTag = "Player";

    [Header("SFX")]
    public AudioClip collectClip;
    [Range(0f, 1f)] public float volume = 0.9f;

    [Header("Destroy")]
    public bool destroyImmediately = true;

    private bool _collected = false;
    private bool _registered = false;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col) col.isTrigger = true;
    }

    private void OnEnable()
    {
        // ✅ Register on spawn / enable
        if (!_registered && CoinCounter.Instance != null)
        {
            CoinCounter.Instance.RegisterCoin();
            _registered = true;
        }
    }

    private void OnDisable()
    {
        // ✅ Unregister if removed without being collected (optional safety)
        if (_registered && !_collected && CoinCounter.Instance != null)
        {
            CoinCounter.Instance.UnregisterCoin();
            _registered = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (!other.CompareTag(playerTag)) return;

        _collected = true;

        if (collectClip && SfxPlayer.Instance != null)
            SfxPlayer.Instance.PlayOneShot(collectClip, volume);

        // ✅ decrease count exactly once
        if (_registered && CoinCounter.Instance != null)
        {
            CoinCounter.Instance.UnregisterCoin();
            _registered = false;
        }

        if (destroyImmediately)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
