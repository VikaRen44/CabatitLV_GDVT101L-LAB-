using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class NPCRoamChase_NoNavmesh : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public string playerTag = "Player";

    [Header("Detection")]
    public float detectionRange = 1000f;
    [Range(10f, 180f)] public float fovAngle = 90f;

    [Tooltip("Layers that block line-of-sight (Walls/Environment/Ground).")]
    public LayerMask obstacleMask = ~0;

    [Tooltip("Optional eyes transform. If set, this is used as the forward reference for BOTH FOV + movement.")]
    public Transform eye;

    [Tooltip("If Eye is null, we use this height from NPC position.")]
    public float eyeHeight = 1.4f;

    [Tooltip("Aim at player + this height.")]
    public float targetHeight = 1f;

    [Header("Movement (No NavMesh)")]
    public float roamSpeed = 800f;
    public float chaseSpeed = 1200f;

    [Tooltip("How fast the NPC rotates to face its desired direction.")]
    public float rotationSpeed = 12f;

    [Header("Roam")]
    public float roamRadius = 6000f;
    public float roamRepathTime = 2.5f;
    public float arriveDistance = 250f;

    [Header("Lose Target")]
    public float loseTargetAfterSeconds = 1.2f;
    public float loseTargetDistance = 8000f;

    [Header("Wall Avoidance (simple)")]
    public bool useWallAvoidance = true;
    public float wallDetectDistance = 350f;
    public LayerMask wallMask = ~0;
    public float wallAvoidForce = 1000f;

    [Header("FOV Visual (Play Mode)")]
    public bool showFOVInGame = true;

    [Tooltip("Use an Unlit transparent material if possible. If null, script creates a basic Unlit/Color mat.")]
    public Material fovMaterial;

    [Range(6, 120)]
    public int fovSegments = 30;

    [Tooltip("Lift the FOV mesh a bit so it doesn't z-fight with the floor.")]
    public float fovYOffset = 0.05f;

    // ===================== AUDIO (LISTS) =====================
    [Header("Audio (Proximity + Chase)")]
    [Tooltip("AudioSource used to play proximity/chase loops. If null, script will try GetComponent<AudioSource>().")]
    public AudioSource sfxSource;

    [Tooltip("If player is within this range, play Default SFX (unless chasing).")]
    public float sfxProximityRange = 2500f;

    [Tooltip("Random loop clips when player is within proximity range (not necessarily seen).")]
    public List<AudioClip> defaultSfxList = new List<AudioClip>();

    [Tooltip("Random loop clips when NPC is chasing (can see target & chasing). Overrides default.")]
    public List<AudioClip> chaseSfxList = new List<AudioClip>();

    [Range(0f, 1f)] public float defaultSfxVolume = 1f;
    [Range(0f, 1f)] public float chaseSfxVolume = 1f;

    [Tooltip("If true, stop audio when out of proximity range. If false, keep default playing.")]
    public bool stopWhenOutOfRange = true;

    [Tooltip("Optional smoothing when switching clips (seconds). 0 = instant switch.")]
    public float sfxSwitchFade = 0f;

    [Header("Fade Out (Out of Range)")]
    [Tooltip("Fade-out duration when player leaves proximity and audio should stop.")]
    public float outOfRangeFadeOut = 0.4f;

    [Header("Audio Randomization")]
    [Tooltip("If true, avoid picking the same clip twice in a row per state (if possible).")]
    public bool avoidRepeatClip = true;

    [Tooltip("If true, when the current clip ends, it will pick another random clip from the active state and play it.")]
    public bool autoCycleWhenClipEnds = false;

    // ===================== NEW: ALWAYS ACTIVE VFX =====================
    [Header("Always Active VFX")]
    [Tooltip("Looping VFX prefab to attach to this NPC and keep active all the time.")]
    public GameObject alwaysActiveVfxPrefab;

    [Tooltip("Optional custom parent for the VFX. If null, this NPC transform is used.")]
    public Transform alwaysActiveVfxParent;

    [Tooltip("Local position offset of the spawned VFX.")]
    public Vector3 alwaysActiveVfxLocalPosition = Vector3.zero;

    [Tooltip("Local rotation offset of the spawned VFX.")]
    public Vector3 alwaysActiveVfxLocalRotation = Vector3.zero;

    [Tooltip("Local scale of the spawned VFX.")]
    public Vector3 alwaysActiveVfxLocalScale = Vector3.one;

    [Tooltip("If true, the VFX object will be removed when this NPC is disabled/destroyed.")]
    public bool destroyVfxOnDisable = true;

    [Tooltip("If true, tries to auto-play any ParticleSystem components found in the VFX root and children.")]
    public bool autoPlayAttachedVfx = true;

    // ===================== NEW: LEVEL FILTER =====================
    [Header("Level Filter")]
    [Tooltip("If enabled, this NPC only exists on specified levels.")]
    public bool useLevelFilter = true;

    [Tooltip("Levels where this NPC is allowed to appear. Example: 1,2,3 or 2,3 or just 3.")]
    public List<int> allowedLevels = new List<int>() { 1 };

    [Tooltip("If true, NPC will be disabled when level is not allowed. If false, NPC will be destroyed.")]
    public bool disableInsteadOfDestroy = true;

    [Tooltip("If true, listens to sceneLoaded so it re-checks level after LevelSystem reloads.")]
    public bool recheckOnSceneLoaded = true;

    [Tooltip("Optional: wait a few frames before gating so LevelSystem has time to set CurrentLevel.")]
    [Range(0, 30)] public int gateDelayFrames = 2;

    private bool _gatedOff = false;

    private enum SfxState { None, Default, Chase }
    private SfxState _sfxState = SfxState.None;
    private Coroutine _sfxFadeCo;

    private int _lastDefaultIndex = -1;
    private int _lastChaseIndex = -1;

    // runtime
    private CharacterController cc;
    private Vector3 roamTarget;
    private Vector3 lastKnownPlayerPos;
    private float repathTimer;
    private float lostTimer;
    private bool chasing;

    // FOV mesh runtime
    private GameObject fovObj;
    private Mesh fovMesh;
    private MeshFilter fovMF;
    private MeshRenderer fovMR;

    private float eyeLocalYawOffset = 0f;

    // runtime VFX
    private GameObject _alwaysActiveVfxInstance;

    void Awake()
    {
        cc = GetComponent<CharacterController>();

        if (!sfxSource)
            sfxSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (recheckOnSceneLoaded)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        if (recheckOnSceneLoaded)
            SceneManager.sceneLoaded -= OnSceneLoaded;

        if (destroyVfxOnDisable)
            DestroyAlwaysActiveVfx();
    }

    private void OnDestroy()
    {
        if (destroyVfxOnDisable)
            DestroyAlwaysActiveVfx();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // LevelSystem reloads the same scene -> re-apply gating each load
        StartCoroutine(GateByLevelRoutine());
    }

    void Start()
    {
        StartCoroutine(GateByLevelRoutine());
    }

    private IEnumerator GateByLevelRoutine()
    {
        // Wait a couple frames so LevelSystem has time to initialize CurrentLevel
        for (int i = 0; i < gateDelayFrames; i++)
            yield return null;

        if (!IsAllowedOnCurrentLevel())
        {
            _gatedOff = true;

            // Stop audio if playing
            if (sfxSource && sfxSource.isPlaying)
                sfxSource.Stop();

            // Disable FOV runtime object if it exists
            if (fovObj) fovObj.SetActive(false);

            // Disable VFX runtime object if it exists
            if (_alwaysActiveVfxInstance) _alwaysActiveVfxInstance.SetActive(false);

            if (disableInsteadOfDestroy)
            {
                gameObject.SetActive(false);
            }
            else
            {
                Destroy(gameObject);
            }
            yield break;
        }

        // If allowed, continue normal startup (but only once)
        if (_gatedOff)
        {
            // If somehow re-enabled later, reset gating flag
            _gatedOff = false;
        }

        // Normal init (safe to run even if it runs again after reload)
        if (!player)
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            if (p) player = p.transform;
        }

        if (eye)
            eyeLocalYawOffset = eye.localEulerAngles.y;

        PickNewRoamTarget(true);

        if (showFOVInGame)
            EnsureFovRuntime();

        EnsureAlwaysActiveVfx();

        UpdateSfxState(force: true);
    }

    private bool IsAllowedOnCurrentLevel()
    {
        if (!useLevelFilter) return true;

        if (allowedLevels == null || allowedLevels.Count == 0)
            return false;

        int lvl = 1;
        if (LevelSystem.Instance != null)
            lvl = Mathf.Max(1, LevelSystem.Instance.CurrentLevel);

        return allowedLevels.Contains(lvl);
    }

    void Update()
    {
        if (_gatedOff) return;
        if (!player) return;

        bool canSee = CanSeePlayer();

        if (canSee)
        {
            chasing = true;
            lastKnownPlayerPos = player.position;
            lostTimer = 0f;
        }
        else if (chasing)
        {
            lostTimer += Time.deltaTime;

            float dist = Vector3.Distance(transform.position, player.position);
            if (dist > loseTargetDistance || lostTimer >= loseTargetAfterSeconds)
                chasing = false;
        }

        if (chasing)
        {
            MoveToward(lastKnownPlayerPos, chaseSpeed);
        }
        else
        {
            repathTimer += Time.deltaTime;
            if (repathTimer >= roamRepathTime || FlatDist(transform.position, roamTarget) <= arriveDistance)
                PickNewRoamTarget(false);

            MoveToward(roamTarget, roamSpeed);
        }

        if (showFOVInGame)
            UpdateFovRuntime();

        UpdateSfxState(force: false);

        if (autoCycleWhenClipEnds)
            HandleAutoCycle();
    }

    void PickNewRoamTarget(bool immediate)
    {
        repathTimer = 0f;
        Vector2 r = Random.insideUnitCircle * roamRadius;
        roamTarget = new Vector3(transform.position.x + r.x, transform.position.y, transform.position.z + r.y);

        if (immediate)
            MoveToward(roamTarget, roamSpeed);
    }

    void MoveToward(Vector3 target, float speed)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;

        if (to.sqrMagnitude < 0.0001f) return;

        RotateRootToFace(to.normalized);

        Vector3 forwardFlat = GetForwardFlat();
        if (forwardFlat.sqrMagnitude < 0.0001f) return;

        Vector3 step = forwardFlat * speed * Time.deltaTime;

        if (useWallAvoidance)
        {
            Vector3 avoid = WallAvoidance();
            avoid.y = 0f;
            step += avoid * Time.deltaTime;
        }

        if (cc != null) cc.Move(step);
        else transform.position += step;
    }

    void RotateRootToFace(Vector3 desiredDirFlat)
    {
        if (desiredDirFlat.sqrMagnitude < 0.0001f) return;

        float desiredYaw = Quaternion.LookRotation(desiredDirFlat).eulerAngles.y;
        if (eye) desiredYaw -= eyeLocalYawOffset;

        Quaternion targetRot = Quaternion.Euler(0f, desiredYaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    Vector3 GetForwardFlat()
    {
        Vector3 f = eye ? eye.forward : transform.forward;
        f.y = 0f;
        return f.normalized;
    }

    bool CanSeePlayer()
    {
        Vector3 origin = eye ? eye.position : transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * targetHeight;

        Vector3 to = target - origin;
        float dist = to.magnitude;

        if (dist > detectionRange) return false;
        if (dist < 0.001f) return true;

        Vector3 dir = to / dist;

        Vector3 fwd = eye ? eye.forward : transform.forward;
        float ang = Vector3.Angle(fwd, dir);
        if (ang > fovAngle * 0.5f) return false;

        bool blocked = Physics.Raycast(origin, dir, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        return !blocked;
    }

    Vector3 WallAvoidance()
    {
        Vector3 start = transform.position + Vector3.up * 0.5f;
        Vector3 force = Vector3.zero;

        Vector3[] dirs =
        {
            GetForwardFlat(),
            (GetForwardFlat() + transform.right * 0.6f).normalized,
            (GetForwardFlat() - transform.right * 0.6f).normalized
        };

        foreach (var d in dirs)
        {
            if (Physics.Raycast(start, d, out RaycastHit hit, wallDetectDistance, wallMask, QueryTriggerInteraction.Ignore))
            {
                float t = (wallDetectDistance - hit.distance) / Mathf.Max(0.0001f, wallDetectDistance);
                Vector3 away = Vector3.Reflect(d, hit.normal);
                force += away * t * wallAvoidForce;
            }
        }

        return force;
    }

    float FlatDist(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // ===================== AUDIO HELPERS =====================
    void UpdateSfxState(bool force)
    {
        if (!sfxSource) return;

        float dist = Vector3.Distance(transform.position, player.position);
        bool inProximity = dist <= sfxProximityRange;

        SfxState desired;

        if (chasing && HasAny(chaseSfxList))
        {
            desired = SfxState.Chase;
        }
        else
        {
            if (!inProximity && stopWhenOutOfRange)
                desired = SfxState.None;
            else
                desired = HasAny(defaultSfxList) ? SfxState.Default : SfxState.None;
        }

        if (!force && desired == _sfxState) return;

        ApplySfxState(desired);
    }

    void ApplySfxState(SfxState desired)
    {
        _sfxState = desired;

        if (_sfxFadeCo != null)
        {
            StopCoroutine(_sfxFadeCo);
            _sfxFadeCo = null;
        }

        switch (desired)
        {
            case SfxState.None:
                {
                    float fade = outOfRangeFadeOut > 0f ? outOfRangeFadeOut : sfxSwitchFade;

                    if (fade > 0f && sfxSource.isPlaying)
                        _sfxFadeCo = StartCoroutine(FadeOutAndStop(fade));
                    else
                        sfxSource.Stop();

                    break;
                }

            case SfxState.Default:
                {
                    AudioClip clip = PickRandomClip(defaultSfxList, ref _lastDefaultIndex);
                    PlayClip(clip, defaultSfxVolume);
                    break;
                }

            case SfxState.Chase:
                {
                    AudioClip clip = PickRandomClip(chaseSfxList, ref _lastChaseIndex);
                    PlayClip(clip, chaseSfxVolume);
                    break;
                }
        }
    }

    void HandleAutoCycle()
    {
        if (!sfxSource) return;
        if (_sfxState == SfxState.None) return;

        if (!sfxSource.isPlaying)
        {
            if (_sfxState == SfxState.Default)
                PlayClip(PickRandomClip(defaultSfxList, ref _lastDefaultIndex), defaultSfxVolume);
            else if (_sfxState == SfxState.Chase)
                PlayClip(PickRandomClip(chaseSfxList, ref _lastChaseIndex), chaseSfxVolume);
        }
    }

    void PlayClip(AudioClip clip, float volume)
    {
        if (!sfxSource || clip == null) return;

        if (sfxSource.isPlaying && sfxSource.clip == clip)
        {
            sfxSource.volume = volume;
            sfxSource.loop = !autoCycleWhenClipEnds;
            return;
        }

        if (sfxSwitchFade > 0f && sfxSource.isPlaying)
        {
            _sfxFadeCo = StartCoroutine(FadeSwap(clip, volume, sfxSwitchFade, !autoCycleWhenClipEnds));
            return;
        }

        sfxSource.clip = clip;
        sfxSource.loop = !autoCycleWhenClipEnds;
        sfxSource.volume = volume;
        sfxSource.Play();
    }

    AudioClip PickRandomClip(List<AudioClip> list, ref int lastIndex)
    {
        if (!HasAny(list)) { lastIndex = -1; return null; }

        int validCount = 0;
        for (int i = 0; i < list.Count; i++) if (list[i] != null) validCount++;
        if (validCount == 0) { lastIndex = -1; return null; }

        if (validCount == 1)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) { lastIndex = i; return list[i]; }
        }

        int tries = 12;
        int picked = -1;

        while (tries-- > 0)
        {
            int idx = Random.Range(0, list.Count);
            if (list[idx] == null) continue;

            if (!avoidRepeatClip || idx != lastIndex)
            {
                picked = idx;
                break;
            }
        }

        if (picked < 0)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null) continue;
                if (!avoidRepeatClip || i != lastIndex)
                {
                    picked = i;
                    break;
                }
            }
        }

        if (picked < 0)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) { picked = i; break; }
        }

        lastIndex = picked;
        return picked >= 0 ? list[picked] : null;
    }

    bool HasAny(List<AudioClip> list)
    {
        if (list == null || list.Count == 0) return false;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null) return true;
        return false;
    }

    IEnumerator FadeOutAndStop(float fadeTime)
    {
        if (!sfxSource) yield break;

        float startVol = sfxSource.volume;
        float t = 0f;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeTime);
            sfxSource.volume = Mathf.Lerp(startVol, 0f, k);
            yield return null;
        }

        sfxSource.Stop();
        sfxSource.volume = startVol;
    }

    IEnumerator FadeSwap(AudioClip newClip, float newVol, float fadeTime, bool loopAfterSwap)
    {
        if (!sfxSource) yield break;

        float startVol = sfxSource.volume;
        float t = 0f;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeTime);
            sfxSource.volume = Mathf.Lerp(startVol, 0f, k);
            yield return null;
        }

        sfxSource.Stop();
        sfxSource.clip = newClip;
        sfxSource.loop = loopAfterSwap;
        sfxSource.volume = 0f;
        sfxSource.Play();

        t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeTime);
            sfxSource.volume = Mathf.Lerp(0f, newVol, k);
            yield return null;
        }

        sfxSource.volume = newVol;
    }

    // ===================== RUNTIME FOV MESH =====================
    void EnsureFovRuntime()
    {
        if (fovObj != null) return;

        fovObj = new GameObject("FOV_Runtime");
        fovObj.transform.SetParent(eye ? eye : transform);
        fovObj.transform.localPosition = Vector3.zero;
        fovObj.transform.localRotation = Quaternion.identity;

        fovMF = fovObj.AddComponent<MeshFilter>();
        fovMR = fovObj.AddComponent<MeshRenderer>();

        fovMesh = new Mesh();
        fovMesh.name = "FOV_RuntimeMesh";
        fovMF.mesh = fovMesh;

        if (!fovMaterial)
        {
            fovMaterial = new Material(Shader.Find("Unlit/Color"));
            fovMaterial.color = new Color(0f, 1f, 1f, 0.25f);
        }

        fovMR.material = fovMaterial;
        UpdateFovRuntime();
    }

    void UpdateFovRuntime()
    {
        if (!fovMesh) return;

        int steps = Mathf.Max(6, fovSegments);
        float stepAngle = fovAngle / steps;

        Vector3[] verts = new Vector3[steps + 2];
        int[] tris = new int[steps * 3];

        verts[0] = new Vector3(0f, fovYOffset, 0f);

        for (int i = 0; i <= steps; i++)
        {
            float angle = -fovAngle * 0.5f + stepAngle * i;
            float rad = angle * Mathf.Deg2Rad;

            float x = Mathf.Sin(rad) * detectionRange;
            float z = Mathf.Cos(rad) * detectionRange;

            verts[i + 1] = new Vector3(x, fovYOffset, z);
        }

        int ti = 0;
        for (int i = 0; i < steps; i++)
        {
            tris[ti++] = 0;
            tris[ti++] = i + 1;
            tris[ti++] = i + 2;
        }

        fovMesh.Clear();
        fovMesh.vertices = verts;
        fovMesh.triangles = tris;
        fovMesh.RecalculateNormals();

        if (fovMR && fovMR.material)
        {
            fovMR.material.color = chasing
                ? new Color(1f, 0f, 0f, 0.35f)
                : new Color(0f, 1f, 1f, 0.25f);
        }
    }

    // ===================== ALWAYS ACTIVE VFX HELPERS =====================
    void EnsureAlwaysActiveVfx()
    {
        if (_alwaysActiveVfxInstance != null) return;
        if (alwaysActiveVfxPrefab == null) return;

        Transform parentToUse = alwaysActiveVfxParent != null ? alwaysActiveVfxParent : transform;

        _alwaysActiveVfxInstance = Instantiate(alwaysActiveVfxPrefab, parentToUse);
        _alwaysActiveVfxInstance.name = alwaysActiveVfxPrefab.name + "_Attached";

        Transform t = _alwaysActiveVfxInstance.transform;
        t.localPosition = alwaysActiveVfxLocalPosition;
        t.localRotation = Quaternion.Euler(alwaysActiveVfxLocalRotation);
        t.localScale = alwaysActiveVfxLocalScale;

        _alwaysActiveVfxInstance.SetActive(true);

        if (autoPlayAttachedVfx)
            PlayAllParticleSystems(_alwaysActiveVfxInstance);
    }

    void DestroyAlwaysActiveVfx()
    {
        if (_alwaysActiveVfxInstance == null) return;

        Destroy(_alwaysActiveVfxInstance);
        _alwaysActiveVfxInstance = null;
    }

    void PlayAllParticleSystems(GameObject root)
    {
        if (root == null) return;

        ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null) continue;
            systems[i].gameObject.SetActive(true);
            systems[i].Play(true);
        }
    }
}