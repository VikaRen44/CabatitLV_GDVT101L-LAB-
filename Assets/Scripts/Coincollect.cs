using UnityEngine;
using System.Collections;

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

    [Header("Robust Registration")]
    [Tooltip("If CoinCounter isn't ready yet on OnEnable, this waits briefly and registers when it becomes available.")]
    public bool registerWhenCounterBecomesAvailable = true;

    [Tooltip("How long (realtime seconds) to wait for CoinCounter before giving up.")]
    public float waitForCounterMaxSecondsRealtime = 2.0f;

    private bool _collected = false;
    private bool _registered = false;
    private Coroutine _registerRoutine;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col) col.isTrigger = true;
    }

    private void OnEnable()
    {
        // Try immediate register
        TryRegister();

        // If counter isn't ready yet, optionally wait and register later
        if (!_registered && registerWhenCounterBecomesAvailable)
        {
            if (_registerRoutine != null) StopCoroutine(_registerRoutine);
            _registerRoutine = StartCoroutine(RegisterWhenCounterReady());
        }
    }

    private void OnDisable()
    {
        // Stop pending routine
        if (_registerRoutine != null)
        {
            StopCoroutine(_registerRoutine);
            _registerRoutine = null;
        }

        // ✅ Unregister if removed without being collected (optional safety)
        if (_registered && !_collected && CoinCounter.Instance != null)
        {
            CoinCounter.Instance.UnregisterCoin();
            _registered = false;
        }
    }

    private IEnumerator RegisterWhenCounterReady()
    {
        float waited = 0f;

        // realtime wait (not affected by Time.timeScale)
        while (!_registered && waited < waitForCounterMaxSecondsRealtime)
        {
            TryRegister();
            if (_registered) break;

            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        _registerRoutine = null;
    }

    private void TryRegister()
    {
        if (_registered) return;
        if (_collected) return;

        if (CoinCounter.Instance != null)
        {
            CoinCounter.Instance.RegisterCoin();
            _registered = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (!other.CompareTag(playerTag)) return;

        _collected = true;

        if (collectClip && SfxPlayer.Instance != null)
            SfxPlayer.Instance.PlayOneShot(collectClip, volume);

        // ✅ Decrease count exactly once
        if (_registered && CoinCounter.Instance != null)
        {
            CoinCounter.Instance.UnregisterCoin();
            _registered = false;

            // ✅ HARD SYNC (fixes rare mismatches instantly)
            // Only does something if your CoinCounter supports it.
            CoinCounter.Instance.RecountCoinsInWorld();
        }
        else
        {
            // If we somehow collected without registering (race/order),
            // do a recount to correct the UI.
            if (CoinCounter.Instance != null)
                CoinCounter.Instance.RecountCoinsInWorld();
        }

        if (destroyImmediately)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}