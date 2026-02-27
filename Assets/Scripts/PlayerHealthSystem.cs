using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PlayerHealthSystem : MonoBehaviour
{
    [Header("Health (Minecraft Style)")]
    [Min(1)] public int maxHearts = 6;
    public int currentHearts = 6;

    [Header("UI")]
    public HeartBarGenerator heartBar;

    [Header("Game Over UI")]
    [Tooltip("Assign the GameOver panel root here.")]
    public GameObject gameOverUI;

    [Header("Hit Feedback")]
    public float flashRedDuration = 0.12f;

    [Header("Invincibility")]
    public float invincibleSeconds = 1.0f;

    [Header("Player Flash")]
    public Transform visualRoot;
    public float blinkInterval = 0.08f;

    [Header("Knockback")]
    public CharacterController playerCC;
    public float knockbackDuration = 0.12f;

    [Header("Debug")]
    public bool debugLogs = false;

    private bool invincible;
    private Renderer[] cachedRenderers;

    private bool _retryInProgress = false;

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Awake()
    {
        // ✅ APK-SAFE: Always ensure time scale isn't stuck at 0 when this object awakens
        if (Time.timeScale == 0f) Time.timeScale = 1f;

        if (!playerCC) playerCC = GetComponent<CharacterController>();
        if (!heartBar) heartBar = FindFirstObjectByType<HeartBarGenerator>();

        CacheRenderers();

        currentHearts = Mathf.Clamp(currentHearts, 0, maxHearts);

        if (heartBar)
        {
            heartBar.Regenerate(maxHearts);
            heartBar.SetHearts(currentHearts);
        }

        if (gameOverUI) gameOverUI.SetActive(false);
    }

    void CacheRenderers()
    {
        Transform root = visualRoot ? visualRoot : transform;
        cachedRenderers = root.GetComponentsInChildren<Renderer>(true);
    }

    public bool IsInvincible() => invincible;

    public bool CanHeal() => currentHearts < maxHearts;

    public bool Heal(int hearts)
    {
        int amount = Mathf.Abs(hearts);
        if (amount <= 0) return false;

        int before = currentHearts;
        currentHearts = Mathf.Clamp(currentHearts + amount, 0, maxHearts);

        if (heartBar) heartBar.SetHearts(currentHearts);
        return currentHearts > before;
    }

    public void TakeDamage(int hearts, Vector3 knockDir, float knockbackStrength)
    {
        if (invincible) return;

        currentHearts -= Mathf.Abs(hearts);
        currentHearts = Mathf.Clamp(currentHearts, 0, maxHearts);

        if (heartBar) heartBar.SetHearts(currentHearts);

        StartCoroutine(InvincibilityRoutine());

        if (knockbackStrength > 0)
            StartCoroutine(KnockbackRoutine(knockDir, knockbackStrength));

        if (currentHearts <= 0)
            GameOver();
    }

    IEnumerator InvincibilityRoutine()
    {
        invincible = true;

        float t = 0f;
        bool visible = true;

        while (t < invincibleSeconds)
        {
            visible = !visible;
            SetRenderersVisible(visible);

            // ✅ Use realtime so this still works correctly if timeScale changes
            yield return new WaitForSecondsRealtime(blinkInterval);
            t += blinkInterval;
        }

        SetRenderersVisible(true);
        invincible = false;
    }

    void SetRenderersVisible(bool visible)
    {
        if (cachedRenderers == null) return;

        foreach (var r in cachedRenderers)
            if (r) r.enabled = visible;
    }

    IEnumerator KnockbackRoutine(Vector3 dir, float strength)
    {
        if (!playerCC) yield break;

        dir.y = 0f;
        dir.Normalize();

        float t = 0f;
        while (t < knockbackDuration)
        {
            playerCC.Move(dir * strength * Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }
    }

    void GameOver()
    {
        if (debugLogs) Debug.Log("[PlayerHealthSystem] GAME OVER -> Time.timeScale = 0");

        Time.timeScale = 0f;

        if (gameOverUI)
            gameOverUI.SetActive(true);
    }

    // Called by retry button
    public void RetryGame()
    {
        if (_retryInProgress) return;
        _retryInProgress = true;

        if (debugLogs) Debug.Log("[PlayerHealthSystem] RetryGame pressed");

        // ✅ Unpause immediately
        Time.timeScale = 1f;

        // Hide UI now (in case the UI object persists)
        if (gameOverUI) gameOverUI.SetActive(false);

        // ✅ Retry CURRENT level (do NOT advance level)
        if (LevelSystem.Instance != null)
        {
            LevelSystem.Instance.ReloadCurrentLevel(0f);
            return; // LevelSystem handles reloading + spawn after load
        }

        // Fallback: reload scene normally if LevelSystem isn't present
        int idx = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(idx);
    }

    // ✅ Runs AFTER the new scene loads (this is the APK-safe part)
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Force-reset the game time after load no matter what
        StartCoroutine(PostLoadReset());
    }

    private IEnumerator PostLoadReset()
    {
        // wait 1 frame so everything in the new scene initializes
        yield return null;

        // ✅ The key line: guarantee we are not stuck paused
        Time.timeScale = 1f;

        // Safety: some systems pause audio too
        AudioListener.pause = false;

        // Re-enable controls if some script disabled them during game over/pause
        if (playerCC) playerCC.enabled = true;

        var pi = GetComponent<PlayerInput>();
        if (pi) pi.enabled = true;

        // Hide game over UI again just in case
        if (gameOverUI) gameOverUI.SetActive(false);

        _retryInProgress = false;

        if (debugLogs) Debug.Log("[PlayerHealthSystem] PostLoadReset complete (Time.timeScale forced to 1)");
    }
}
