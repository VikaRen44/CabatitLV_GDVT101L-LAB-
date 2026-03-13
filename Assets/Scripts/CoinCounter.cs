using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class CoinCounter : MonoBehaviour
{
    public static CoinCounter Instance { get; private set; }

    [Header("UI")]
    public TMP_Text coinsLeftText;
    public string prefix = "Coins Left: ";

    [Header("Win UI")]
    [Tooltip("Root panel/canvas for the YOU WIN screen (set inactive by default).")]
    public GameObject youWinUIRoot;

    [Tooltip("Optional: text element to show a win message.")]
    public TMP_Text youWinText;

    public string winMessage = "LEVEL COMPLETE!";

    [Header("Pause On Win")]
    [Tooltip("For leveling, keep this OFF. LevelSystem uses realtime delay + reload.")]
    public bool pauseGameOnWin = false;

    [Header("Leveling")]
    [Tooltip("If ON, when coins reach 0, it will advance level + reload same scene.")]
    public bool useLevelSystem = true;

    [Tooltip("If LevelSystem is not found, fallback to just showing win UI.")]
    public bool fallbackToWinScreenIfNoLevelSystem = true;

    // =========================
    // ROBUSTNESS / SYNC
    // =========================
    [Header("Robust Sync")]
    [Tooltip("How many frames to wait before the first recount. Helps when coins spawn/clear after load.")]
    [Range(0, 60)] public int initialRecountDelayFrames = 6;

    [Tooltip("Also do a few recount passes until the value stabilizes.")]
    [Range(0, 20)] public int stabilizationPasses = 6;

    [Tooltip("Extra realtime delay between stabilization passes (unscaled).")]
    public float stabilizationPassDelayRealtime = 0.05f;

    [Tooltip("If true, CoinCounter will keep polling the world count until you win (fixes rare stuck-at-1 cases).")]
    public bool pollWorldCountUntilWin = true;

    [Tooltip("Realtime seconds between polls (unscaled).")]
    public float pollIntervalRealtime = 0.25f;

    [Tooltip("If true, listens to sceneLoaded and reruns initial sync after reload.")]
    public bool resyncOnSceneLoaded = true;

    [Tooltip("Only count coins that are activeInHierarchy (recommended).")]
    public bool countOnlyActiveCoins = true;

    [Header("Debug")]
    public bool verboseLogs = false;

    private int _coinsLeft = 0;
    private bool _won = false;

    private Coroutine _syncRoutine;
    private Coroutine _pollRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        if (resyncOnSceneLoaded)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        if (resyncOnSceneLoaded)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (youWinUIRoot) youWinUIRoot.SetActive(false);

        StartInitialSync();

        if (pollWorldCountUntilWin)
            StartPolling();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Scene reload happens when you advance/retry levels.
        // Re-run sync because spawn systems run again.
        _won = false;
        if (youWinUIRoot) youWinUIRoot.SetActive(false);

        StartInitialSync();

        if (pollWorldCountUntilWin)
            StartPolling();
    }

    private void StartInitialSync()
    {
        if (_syncRoutine != null) StopCoroutine(_syncRoutine);
        _syncRoutine = StartCoroutine(InitialSyncRoutine());
    }

    private void StartPolling()
    {
        if (_pollRoutine != null) StopCoroutine(_pollRoutine);
        _pollRoutine = StartCoroutine(PollRoutine());
    }

    private IEnumerator InitialSyncRoutine()
    {
        // wait a few frames so LevelSystem + spawners + enable/disable settle
        for (int i = 0; i < initialRecountDelayFrames; i++)
            yield return null;

        // Stabilize: recount multiple times until count stops changing
        int last = -999;
        for (int pass = 0; pass < stabilizationPasses; pass++)
        {
            int now = CountCoinsInWorld();
            _coinsLeft = now;
            UpdateUI();

            if (verboseLogs)
                Debug.Log($"[CoinCounter] Sync pass {pass + 1}/{stabilizationPasses} -> {now}");

            // if stable, break early
            if (now == last) break;
            last = now;

            // small realtime delay (unscaled)
            float t = 0f;
            while (t < stabilizationPassDelayRealtime)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        CheckWinCondition();
        _syncRoutine = null;
    }

    private IEnumerator PollRoutine()
    {
        while (!_won)
        {
            float t = 0f;
            while (t < pollIntervalRealtime)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            int world = CountCoinsInWorld();

            // If drift happened (stuck at 1, etc.), force-correct it
            if (_coinsLeft != world)
            {
                if (verboseLogs)
                    Debug.Log($"[CoinCounter] Drift fix: internal={_coinsLeft}, world={world}");

                _coinsLeft = world;
                UpdateUI();
                CheckWinCondition();
            }
        }

        _pollRoutine = null;
    }

    // =========================
    // PUBLIC API (kept)
    // =========================
    public void RegisterCoin()
    {
        if (_won) return;

        _coinsLeft++;
        UpdateUI();
    }

    public void UnregisterCoin()
    {
        if (_won) return;

        _coinsLeft = Mathf.Max(0, _coinsLeft - 1);
        UpdateUI();
        CheckWinCondition();
    }

    public void RecountCoinsInWorld()
    {
        if (_won) return;

        _coinsLeft = CountCoinsInWorld();
        UpdateUI();
        CheckWinCondition();
    }

    // ✅ Hook this to the Retry button OnClick()
    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // =========================
    // INTERNALS
    // =========================
    private int CountCoinsInWorld()
    {
        // FindObjectsOfType (no "true") ignores inactive objects automatically.
        // We'll still filter by activeInHierarchy when countOnlyActiveCoins is true.
        var coins = FindObjectsOfType<CoinCollect>();

        if (!countOnlyActiveCoins)
            return coins.Length;

        int activeCount = 0;
        for (int i = 0; i < coins.Length; i++)
        {
            if (coins[i] != null && coins[i].gameObject.activeInHierarchy)
                activeCount++;
        }
        return activeCount;
    }

    private void CheckWinCondition()
    {
        if (_won) return;

        if (_coinsLeft <= 0)
        {
            _won = true;
            ShowWin();
        }
    }

    private void ShowWin()
    {
        if (youWinUIRoot) youWinUIRoot.SetActive(true);
        if (youWinText) youWinText.text = winMessage;

        if (pauseGameOnWin)
            Time.timeScale = 0f;

        if (useLevelSystem)
        {
            if (LevelSystem.Instance != null)
            {
                Time.timeScale = 1f;
                LevelSystem.Instance.AdvanceLevelAndReload();
                return;
            }

            if (!fallbackToWinScreenIfNoLevelSystem)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }
        }
    }

    private void UpdateUI()
    {
        if (!coinsLeftText) return;
        coinsLeftText.text = prefix + _coinsLeft;
    }
}