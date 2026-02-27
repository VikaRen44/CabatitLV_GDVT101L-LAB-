using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSystem : MonoBehaviour
{
    public static LevelSystem Instance { get; private set; }

    [Header("Level")]
    [Min(1)] public int startLevel = 1;
    public int CurrentLevel { get; private set; }

    [Header("Scene Reload")]
    public float reloadDelayRealtime = 1.2f;

    [Header("Player")]
    public string playerTag = "Player";

    [Header("Spawn Lookup (NO scene references)")]
    public string spawnNamePattern = "Spawn_Level{0}";

    public bool clampToMaxLevel = true;
    [Min(1)] public int maxLevel = 3;

    [Header("Teleport Timing")]
    [Range(0, 30)] public int applySpawnDelayFrames = 5;
    public float waitForPlayerMaxSecondsRealtime = 2.0f;

    [Header("CharacterController Safe Move")]
    public bool disableCharacterControllerDuringTeleport = true;

    [Header("Debug")]
    public bool verboseLogs = false;

    private bool _reloadInProgress;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        DontDestroyOnLoad(gameObject);

        CurrentLevel = Mathf.Max(1, startLevel);
        if (clampToMaxLevel) CurrentLevel = Mathf.Min(CurrentLevel, maxLevel);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public void ResetToLevel(int level)
    {
        CurrentLevel = Mathf.Max(1, level);
        if (clampToMaxLevel) CurrentLevel = Mathf.Min(CurrentLevel, maxLevel);
    }

    // ✅ WIN: go next level then reload
    public void AdvanceLevelAndReload()
    {
        if (_reloadInProgress) return;
        _reloadInProgress = true;

        CurrentLevel = Mathf.Max(1, CurrentLevel + 1);
        if (clampToMaxLevel) CurrentLevel = Mathf.Min(CurrentLevel, maxLevel);

        StartCoroutine(ReloadSceneRoutine(reloadDelayRealtime));
    }

    // ✅ RETRY: reload SAME level (no level change)
    public void ReloadCurrentLevel(float delayRealtime = 0f)
    {
        if (_reloadInProgress) return;
        _reloadInProgress = true;

        StartCoroutine(ReloadSceneRoutine(delayRealtime));
    }

    private IEnumerator ReloadSceneRoutine(float delayRealtime)
    {
        // ensure not paused
        Time.timeScale = 1f;

        float t = 0f;
        while (t < delayRealtime)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ApplySpawnWhenReady());
    }

    private IEnumerator ApplySpawnWhenReady()
    {
        // Let other Start()/OnEnable() scripts do their thing first
        for (int i = 0; i < applySpawnDelayFrames; i++)
            yield return null;

        string spawnName = string.Format(spawnNamePattern, CurrentLevel);
        GameObject spawnGO = GameObject.Find(spawnName);

        if (!spawnGO)
        {
            if (verboseLogs)
                Debug.LogWarning($"[LevelSystem] Spawn not found: '{spawnName}'.");
            _reloadInProgress = false;
            yield break;
        }

        // Wait for player
        float waited = 0f;
        GameObject player = null;

        while (player == null && waited < waitForPlayerMaxSecondsRealtime)
        {
            player = GameObject.FindGameObjectWithTag(playerTag);
            if (player != null) break;

            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!player)
        {
            if (verboseLogs) Debug.LogWarning("[LevelSystem] Player not found by tag after load.");
            _reloadInProgress = false;
            yield break;
        }

        var cc = player.GetComponent<CharacterController>();
        bool hadCC = (cc != null);

        if (hadCC && disableCharacterControllerDuringTeleport)
            cc.enabled = false;

        player.transform.SetPositionAndRotation(spawnGO.transform.position, spawnGO.transform.rotation);

        if (hadCC && disableCharacterControllerDuringTeleport)
            cc.enabled = true;

        if (verboseLogs)
            Debug.Log($"[LevelSystem] Teleported Player to '{spawnName}' (Level {CurrentLevel}).");

        _reloadInProgress = false;
    }
}