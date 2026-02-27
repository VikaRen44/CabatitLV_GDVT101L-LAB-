using UnityEngine;

public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    [Header("Audio Source")]
    public AudioSource source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (!source) source = GetComponent<AudioSource>();
        if (!source) source = gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f; // 2D sound (Among Us style)
    }

    public void PlayOneShot(AudioClip clip, float volume = 1f)
    {
        if (!clip || !source) return;
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }
}
