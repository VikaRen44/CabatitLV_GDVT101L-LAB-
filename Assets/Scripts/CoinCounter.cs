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

    private int _coinsLeft = 0;
    private bool _won = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // If this object persists across scenes in your project, keep this:
        // DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (youWinUIRoot) youWinUIRoot.SetActive(false);

        // In case some coins already exist at scene start
        RecountCoinsInWorld();
        UpdateUI();

        CheckWinCondition();
    }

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

        _coinsLeft = FindObjectsOfType<CoinCollect>(true).Length;
        UpdateUI();

        CheckWinCondition();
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
        // Show UI (optional)
        if (youWinUIRoot) youWinUIRoot.SetActive(true);
        if (youWinText) youWinText.text = winMessage;

        // For leveling, do NOT pause (LevelSystem will reload using realtime).
        if (pauseGameOnWin)
            Time.timeScale = 0f;

        if (useLevelSystem)
        {
            if (LevelSystem.Instance != null)
            {
                // Ensure game isn't stuck paused (safe)
                Time.timeScale = 1f;
                LevelSystem.Instance.AdvanceLevelAndReload();
                return;
            }

            if (!fallbackToWinScreenIfNoLevelSystem)
            {
                // If no LevelSystem, at least reload same scene (basic fallback)
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }
        }

        // Otherwise: stays on win screen
    }

    // ✅ Hook this to the Retry button OnClick()
    public void Retry()
    {
        Time.timeScale = 1f;

        // Reload current scene (retries current level; LevelSystem will re-apply spawn)
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateUI()
    {
        if (!coinsLeftText) return;
        coinsLeftText.text = prefix + _coinsLeft;
    }
}