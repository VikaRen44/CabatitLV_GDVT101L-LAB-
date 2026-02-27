using System.Collections.Generic;
using UnityEngine;

public class NPCContactDamage : MonoBehaviour
{
    [Header("Damage")]
    public int damageHearts = 1;

    [Tooltip("Seconds between hits while touching (prevents instant melt).")]
    public float hitCooldown = 0.35f;

    [Header("Knockback")]
    public float knockbackStrength = 900f;
    public bool knockbackFromNPCToPlayer = true;

    [Header("Player Tag")]
    public string playerTag = "Player";

    [Header("Optional: Only damage if player is within this distance (extra safety)")]
    public bool useDistanceCheck = false;
    public float maxDamageDistance = 250f;

    // ===================== HIT SFX (NEW) =====================
    [Header("Hit SFX")]
    [Tooltip("AudioSource used for hit SFX. If null, will try GetComponent<AudioSource>() on this NPC.")]
    public AudioSource hitSfxSource;

    [Tooltip("Random hit SFX clips (plays when damage is applied).")]
    public List<AudioClip> hitSfxClips = new List<AudioClip>();

    [Range(0f, 1f)] public float hitSfxVolume = 1f;

    [Tooltip("Randomize pitch a little to avoid repetition.")]
    public bool randomizePitch = true;

    [Tooltip("Pitch range if randomizePitch is enabled.")]
    public Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    [Tooltip("Avoid playing the same hit clip twice in a row (if possible).")]
    public bool avoidRepeatHitClip = true;

    // ===================== DEBUG =====================
    [Header("Debug")]
    public bool debugLogs = false;

    private float nextHitTime;

    private int _lastHitClipIndex = -1;

    void Awake()
    {
        if (!hitSfxSource)
            hitSfxSource = GetComponent<AudioSource>();
    }

    // Works if THIS object has a CharacterController and bumps into player
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        TryDamage(hit.collider);
    }

    // Works if using Rigidbody collisions (not typical for CC setups)
    void OnCollisionStay(Collision collision)
    {
        TryDamage(collision.collider);
    }

    // ✅ BEST: Works with Trigger Hurtbox + Rigidbody (kinematic)
    void OnTriggerStay(Collider other)
    {
        TryDamage(other);
    }

    void TryDamage(Collider other)
    {
        if (Time.time < nextHitTime) return;
        if (!other) return;

        // Only hit player
        if (!other.CompareTag(playerTag)) return;

        // Optional distance check (helps if your trigger is huge)
        if (useDistanceCheck)
        {
            float d = Vector3.Distance(transform.position, other.transform.position);
            if (d > maxDamageDistance) return;
        }

        // Find health system (on player root / parent)
        var healthSystem = other.GetComponentInParent<PlayerHealthSystem>();
        if (!healthSystem)
        {
            if (debugLogs) Debug.Log($"[{name}] PlayerHealthSystem not found on {other.name} parents.");
            return;
        }

        if (healthSystem.IsInvincible())
        {
            if (debugLogs) Debug.Log($"[{name}] Player is invincible.");
            return;
        }

        Vector3 knockDir;
        if (knockbackFromNPCToPlayer)
            knockDir = (other.transform.position - transform.position);
        else
            knockDir = transform.forward;

        if (debugLogs) Debug.Log($"[{name}] HIT player! -{damageHearts} heart(s)");

        // ✅ Apply damage
        healthSystem.TakeDamage(damageHearts, knockDir, knockbackStrength);

        // ✅ Play hit SFX ONLY when damage is applied
        PlayHitSfx();

        nextHitTime = Time.time + hitCooldown;
    }

    // ===================== SFX HELPERS =====================
    void PlayHitSfx()
    {
        if (!hitSfxSource) return;
        if (hitSfxClips == null || hitSfxClips.Count == 0) return;

        AudioClip clip = PickRandomHitClip();
        if (!clip) return;

        float originalPitch = hitSfxSource.pitch;

        if (randomizePitch)
        {
            float min = Mathf.Min(pitchRange.x, pitchRange.y);
            float max = Mathf.Max(pitchRange.x, pitchRange.y);
            hitSfxSource.pitch = Random.Range(min, max);
        }

        // PlayOneShot doesn't interrupt your NPC loop SFX (safe)
        hitSfxSource.PlayOneShot(clip, hitSfxVolume);

        // Restore pitch so we don't affect other audio on this source
        hitSfxSource.pitch = originalPitch;
    }

    AudioClip PickRandomHitClip()
    {
        // Count valid clips
        int validCount = 0;
        for (int i = 0; i < hitSfxClips.Count; i++)
            if (hitSfxClips[i] != null) validCount++;

        if (validCount == 0) { _lastHitClipIndex = -1; return null; }

        // If only one valid, return it
        if (validCount == 1)
        {
            for (int i = 0; i < hitSfxClips.Count; i++)
                if (hitSfxClips[i] != null) { _lastHitClipIndex = i; return hitSfxClips[i]; }
        }

        int tries = 12;
        int picked = -1;

        while (tries-- > 0)
        {
            int idx = Random.Range(0, hitSfxClips.Count);
            if (hitSfxClips[idx] == null) continue;

            if (!avoidRepeatHitClip || idx != _lastHitClipIndex)
            {
                picked = idx;
                break;
            }
        }

        // fallback: first valid not last
        if (picked < 0)
        {
            for (int i = 0; i < hitSfxClips.Count; i++)
            {
                if (hitSfxClips[i] == null) continue;
                if (!avoidRepeatHitClip || i != _lastHitClipIndex)
                {
                    picked = i;
                    break;
                }
            }
        }

        if (picked < 0)
        {
            for (int i = 0; i < hitSfxClips.Count; i++)
                if (hitSfxClips[i] != null) { picked = i; break; }
        }

        _lastHitClipIndex = picked;
        return picked >= 0 ? hitSfxClips[picked] : null;
    }
}
