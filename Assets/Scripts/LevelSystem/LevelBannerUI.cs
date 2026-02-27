using System.Collections;
using TMPro;
using UnityEngine;

public class LevelBannerUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject root;
    public TMP_Text levelText;

    [Header("Text")]
    public string prefix = "LEVEL ";
    public float showSecondsRealtime = 1.2f;

    // =========================
    // ✅ Fade + Rise Animation
    // =========================
    [Header("Animation")]
    [Tooltip("Optional. If null, will auto-add/find CanvasGroup on root.")]
    public CanvasGroup rootCanvasGroup;

    [Tooltip("Fade-in duration (seconds).")]
    public float fadeInSeconds = 0.18f;

    [Tooltip("Fade-out duration (seconds).")]
    public float fadeOutSeconds = 0.22f;

    [Tooltip("Text rise distance in anchored units (UI space).")]
    public float textRiseDistance = 28f;

    [Tooltip("Text rise duration (seconds).")]
    public float textRiseSeconds = 0.25f;

    [Tooltip("Delay before fade-out begins (uses showSecondsRealtime as base hold time).")]
    public float extraHoldBeforeFadeOut = 0f;

    [Header("Debug")]
    public bool verboseLogs = false;

    // cached
    private RectTransform _textRect;
    private Vector2 _textStartAnchoredPos;

    private Coroutine _animRoutine;

    private void Awake()
    {
        if (!root) root = gameObject;

        // CanvasGroup for fading panel/root
        if (!rootCanvasGroup)
        {
            rootCanvasGroup = root.GetComponent<CanvasGroup>();
            if (!rootCanvasGroup) rootCanvasGroup = root.AddComponent<CanvasGroup>();
        }

        if (levelText)
        {
            _textRect = levelText.GetComponent<RectTransform>();
            if (_textRect) _textStartAnchoredPos = _textRect.anchoredPosition;
        }
    }

    private void Start()
    {
        ShowNow();
    }

    public void ShowNow()
    {
        if (!root || !levelText) return;

        int lvl = 1;
        if (LevelSystem.Instance != null)
            lvl = LevelSystem.Instance.CurrentLevel;

        levelText.text = prefix + lvl;

        // Ensure root active
        root.SetActive(true);

        // Stop previous animation if any (prevents stacking)
        if (_animRoutine != null) StopCoroutine(_animRoutine);
        _animRoutine = StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        // Reset states
        if (rootCanvasGroup) rootCanvasGroup.alpha = 0f;

        // Reset text pos + alpha
        if (_textRect)
        {
            _textRect.anchoredPosition = _textStartAnchoredPos + new Vector2(0f, -textRiseDistance);
        }

        // TMP alpha set via color
        SetTMPAlpha(levelText, 0f);

        // =========================
        // ✅ Fade in root + Rise text
        // =========================
        float t = 0f;
        float fadeDur = Mathf.Max(0.01f, fadeInSeconds);
        float riseDur = Mathf.Max(0.01f, textRiseSeconds);

        while (t < Mathf.Max(fadeDur, riseDur))
        {
            t += Time.unscaledDeltaTime;

            // Root fade
            if (rootCanvasGroup)
            {
                float a = Mathf.Clamp01(t / fadeDur);
                rootCanvasGroup.alpha = a;
            }

            // Text rise + fade-in (ease)
            if (_textRect)
            {
                float rt = Mathf.Clamp01(t / riseDur);
                float eased = EaseOutCubic(rt);

                _textRect.anchoredPosition =
                    Vector2.Lerp(_textStartAnchoredPos + new Vector2(0f, -textRiseDistance), _textStartAnchoredPos, eased);

                SetTMPAlpha(levelText, eased);
            }

            yield return null;
        }

        // Ensure final
        if (rootCanvasGroup) rootCanvasGroup.alpha = 1f;
        if (_textRect) _textRect.anchoredPosition = _textStartAnchoredPos;
        SetTMPAlpha(levelText, 1f);

        // =========================
        // ✅ Hold
        // =========================
        float hold = Mathf.Max(0f, showSecondsRealtime + extraHoldBeforeFadeOut);
        float h = 0f;
        while (h < hold)
        {
            h += Time.unscaledDeltaTime;
            yield return null;
        }

        // =========================
        // ✅ Fade out root + slight rise (optional feel)
        // =========================
        float outT = 0f;
        float outDur = Mathf.Max(0.01f, fadeOutSeconds);

        Vector2 outFrom = _textRect ? _textRect.anchoredPosition : Vector2.zero;
        Vector2 outTo = _textRect ? (_textStartAnchoredPos + new Vector2(0f, textRiseDistance * 0.35f)) : Vector2.zero;

        while (outT < outDur)
        {
            outT += Time.unscaledDeltaTime;

            float k = Mathf.Clamp01(outT / outDur);
            float eased = EaseInCubic(k);

            if (rootCanvasGroup)
                rootCanvasGroup.alpha = 1f - eased;

            if (_textRect)
                _textRect.anchoredPosition = Vector2.Lerp(outFrom, outTo, eased);

            SetTMPAlpha(levelText, 1f - eased);

            yield return null;
        }

        // Final hide
        if (rootCanvasGroup) rootCanvasGroup.alpha = 0f;
        SetTMPAlpha(levelText, 0f);

        root.SetActive(false);
        _animRoutine = null;
    }

    private void SetTMPAlpha(TMP_Text t, float a01)
    {
        if (!t) return;
        var c = t.color;
        c.a = Mathf.Clamp01(a01);
        t.color = c;
    }

    // Easing helpers (smooth arcade feel)
    private float EaseOutCubic(float x)
    {
        x = Mathf.Clamp01(x);
        float p = 1f - x;
        return 1f - (p * p * p);
    }

    private float EaseInCubic(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * x;
    }
}