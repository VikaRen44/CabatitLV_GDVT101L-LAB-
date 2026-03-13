using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CoinLineSpawner : MonoBehaviour
{
    public enum SpawnMode { ByCount, BySpacing }

    [Header("Prefab")]
    public GameObject coinPrefab;

    [Header("Line Points")]
    public Transform pointA;
    public Transform pointB;

    [Header("Spawn Settings")]
    public SpawnMode mode = SpawnMode.BySpacing;
    public int count = 10;
    public float spacing = 1.5f;

    [Header("Placement")]
    public Vector3 worldOffset = new Vector3(0f, 0.25f, 0f);
    public bool flattenToPointAY = true;
    public bool rotateHoldersToLine = false;

    [Header("Lifecycle")]
    [Tooltip("If true, this spawner will attempt to spawn automatically when the scene loads, but ONLY if current level is allowed.")]
    public bool spawnOnStart = true;

    [Tooltip("If true, will remove previously spawned holders before spawning again.")]
    public bool clearBeforeSpawn = true;

    [Header("Parenting")]
    public bool parentHoldersToSpawner = true;

    // =========================
    // NEW: LEVEL FILTER
    // =========================
    [Header("Level Filter")]
    [Tooltip("If enabled, this spawner will only spawn on specified levels.")]
    public bool useLevelFilter = true;

    [Tooltip("Levels that are allowed to spawn this coin line. Example: 1,2,3 or 2,3 or just 3.")]
    public List<int> allowedLevels = new List<int>() { 1 };

    [Tooltip("If true, when the level is NOT allowed, any previously spawned coins by this spawner will be cleared.")]
    public bool clearIfNotAllowed = true;

    [Tooltip("If true, this spawner listens to sceneLoaded so it can re-check level and spawn/clear after reloads.")]
    public bool respawnOnSceneLoaded = true;

    private readonly List<GameObject> _holders = new List<GameObject>();

    private void OnEnable()
    {
        if (respawnOnSceneLoaded)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        if (respawnOnSceneLoaded)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (spawnOnStart)
            SpawnOrClearForCurrentLevel();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!spawnOnStart) return;
        SpawnOrClearForCurrentLevel();
    }

    // =========================
    // NEW: MAIN GATE
    // =========================
    [ContextMenu("Spawn Or Clear For Current Level")]
    public void SpawnOrClearForCurrentLevel()
    {
        int level = GetCurrentLevelSafe();

        if (IsAllowedOnLevel(level))
        {
            Spawn();
        }
        else
        {
            if (clearIfNotAllowed)
                Clear();
        }
    }

    private int GetCurrentLevelSafe()
    {
        // If LevelSystem isn't present, treat as level 1
        if (LevelSystem.Instance == null)
            return 1;

        return Mathf.Max(1, LevelSystem.Instance.CurrentLevel);
    }

    private bool IsAllowedOnLevel(int level)
    {
        if (!useLevelFilter) return true;

        // If list is empty, treat as "allow none" (safer than accidentally spawning everywhere)
        if (allowedLevels == null || allowedLevels.Count == 0)
            return false;

        // Allow if list contains this level
        return allowedLevels.Contains(level);
    }

    // =========================
    // EXISTING SPAWN LOGIC
    // =========================
    [ContextMenu("Spawn")]
    public void Spawn()
    {
        if (!coinPrefab || !pointA || !pointB)
        {
            Debug.LogError("CoinLineSpawner: Assign coinPrefab, pointA, pointB.");
            return;
        }

        if (clearBeforeSpawn) Clear();

        Vector3 a = pointA.position;
        Vector3 b = pointB.position;
        if (flattenToPointAY) b.y = a.y;

        Vector3 dir = b - a;
        float length = dir.magnitude;
        if (length < 0.001f)
        {
            Debug.LogError($"CoinLineSpawner: A and B too close. A={a}, B={b}");
            return;
        }

        Vector3 forward = dir / length;
        Quaternion holderRot = rotateHoldersToLine ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.identity;

        if (mode == SpawnMode.ByCount)
        {
            int n = Mathf.Max(1, count);
            if (n == 1) { SpawnHolder(a, holderRot); return; }

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / (n - 1);
                SpawnHolder(Vector3.Lerp(a, b, t), holderRot);
            }
        }
        else
        {
            float s = Mathf.Max(0.01f, spacing);
            int n = Mathf.FloorToInt(length / s) + 1;
            n = Mathf.Max(1, n);

            for (int i = 0; i < n; i++)
            {
                float dist = Mathf.Min(i * s, length);
                SpawnHolder(a + forward * dist, holderRot);
            }
        }
    }

    private void SpawnHolder(Vector3 worldPos, Quaternion holderRot)
    {
        // HOLDER at correct world position
        GameObject holder = new GameObject("CoinHolder");
        holder.transform.SetPositionAndRotation(worldPos + worldOffset, holderRot);

        // ✅ Critical: prevent parent scaling from shrinking coins
        holder.transform.localScale = Vector3.one;

        if (parentHoldersToSpawner)
            holder.transform.SetParent(transform, worldPositionStays: true);

        // Spawn coin as child at local zero. DO NOT override scale.
        GameObject coin = Instantiate(coinPrefab, holder.transform);
        coin.transform.localPosition = Vector3.zero;
        coin.transform.localRotation = Quaternion.identity;

        _holders.Add(holder);
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        for (int i = _holders.Count - 1; i >= 0; i--)
        {
            if (_holders[i])
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) DestroyImmediate(_holders[i]);
                else Destroy(_holders[i]);
#else
                Destroy(_holders[i]);
#endif
            }
        }
        _holders.Clear();
    }

    private void OnDrawGizmos()
    {
        if (!pointA || !pointB) return;

        Vector3 a = pointA.position;
        Vector3 b = pointB.position;
        if (flattenToPointAY) b.y = a.y;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(a, b);
    }
}