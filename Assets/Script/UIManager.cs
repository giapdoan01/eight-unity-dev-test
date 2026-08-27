using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Button startButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private GameObject startButtonbg;
    [SerializeField] private Transform gemIconTransform;
    [SerializeField] private ParticleSystem addGemVFX;
    [SerializeField] private Camera gemTargetCamera;
    [SerializeField] private RectTransform iconFlyPrefab;
    [SerializeField] private int iconFlyPoolSize = 8;
    [SerializeField] private float scorePunchScale = 1.3f;
    [SerializeField] private float scorePunchDuration = 0.2f;

    [Header("WinPanel")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject ReplayButton;

    private Coroutine scorePunchRoutine;
    private Vector3 scoreTextBaseScale = Vector3.one;
    private readonly Stack<RectTransform> iconFlyPool = new Stack<RectTransform>();
    private RectTransform canvasRect;
    private Canvas uiCanvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (scoreText != null)
        {
            scoreTextBaseScale = scoreText.transform.localScale;
        }

        if (gemIconTransform != null)
        {
            Canvas canvas = gemIconTransform.GetComponentInParent<Canvas>();
            canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
        }

        ResolveUiCanvas();

        PrewarmIconFlyPool();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged += UpdateScoreText;
            GameManager.Instance.OnGameWon += OnGameWon;
            UpdateScoreText(GameManager.Instance.Score);
        }

        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartClicked);
        }

        if (resetButton != null)
        {
            resetButton.onClick.AddListener(OnResetClicked);
        }

        if (ReplayButton != null && ReplayButton.TryGetComponent(out Button replayBtn))
        {
            replayBtn.onClick.AddListener(OnReplayClicked);
        }

        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }

        if (GemManager.Instance != null)
        {
            GemManager.Instance.OnGemCollected += OnGemCollected;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged -= UpdateScoreText;
            GameManager.Instance.OnGameWon -= OnGameWon;
        }

        if (GemManager.Instance != null)
        {
            GemManager.Instance.OnGemCollected -= OnGemCollected;
        }
    }

    private void OnStartClicked()
    {
        if (startButton != null)
        {
            startButton.gameObject.SetActive(false);
        }
        if (startButtonbg != null)
        {
            startButtonbg.SetActive(false);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame();
        }
    }

    private void OnGameWon()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }
    }

    private void OnReplayClicked()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
    }

    private void OnResetClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetScore();
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateScoreText(int points)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Points: {points}/{GameManager.Instance?.WinScore ?? 0}";
        }
    }

    private void OnGemCollected(Gem gem)
    {
        PlayAddGemVFX();
        PunchScoreScale();
    }

    private void PlayAddGemVFX()
    {
        if (addGemVFX == null)
        {
            return;
        }

        addGemVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        addGemVFX.Play();
    }

    private void PunchScoreScale()
    {
        if (scoreText == null)
        {
            return;
        }

        if (scorePunchRoutine != null)
        {
            StopCoroutine(scorePunchRoutine);
        }

        scorePunchRoutine = StartCoroutine(ScorePunchRoutine());
    }

    private IEnumerator ScorePunchRoutine()
    {
        Vector3 baseScale = scoreTextBaseScale;
        Vector3 punchScale = baseScale * scorePunchScale;
        float halfDuration = Mathf.Max(0.001f, scorePunchDuration * 0.5f);

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            scoreText.transform.localScale = Vector3.Lerp(baseScale, punchScale, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            scoreText.transform.localScale = Vector3.Lerp(punchScale, baseScale, t);
            yield return null;
        }

        scoreText.transform.localScale = baseScale;
    }

    public void HideStartUI()
    {
        if (uiCanvas != null)
        {
            uiCanvas.gameObject.SetActive(false);
        }
    }

    public void ShowStartUI()
    {
        if (uiCanvas != null)
        {
            uiCanvas.gameObject.SetActive(true);
        }
    }

    private void ResolveUiCanvas()
    {
        if (GetComponent<Canvas>() != null)
        {
            uiCanvas = GetComponent<Canvas>();
            return;
        }

        if (scoreText != null)
        {
            uiCanvas = scoreText.GetComponentInParent<Canvas>();
        }

        if (uiCanvas == null && startButton != null)
        {
            uiCanvas = startButton.GetComponentInParent<Canvas>();
        }
    }

    public bool SpawnGemFly(Vector3 worldPosition, float duration)
    {
        if (iconFlyPrefab == null || canvasRect == null || gemIconTransform == null)
        {
            return false;
        }

        RectTransform icon = GetIconFly();
        icon.SetParent(canvasRect, false);
        icon.gameObject.SetActive(true);

        Vector3 start = CanvasWorldFromScreen(worldPosition);
        Vector3 end = gemIconTransform.position;

        StartCoroutine(FlyIconRoutine(icon, start, end, duration));
        return true;
    }

    private Vector3 CanvasWorldFromScreen(Vector3 worldPosition)
    {
        Camera cam = gemTargetCamera != null ? gemTargetCamera : Camera.main;
        if (cam == null)
        {
            return Vector3.zero;
        }

        Canvas canvas = canvasRect.GetComponent<Canvas>();
        Camera uiCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        Vector2 screenPoint = cam.WorldToScreenPoint(worldPosition);
        RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector3 canvasWorld);
        return canvasWorld;
    }

    private IEnumerator FlyIconRoutine(RectTransform icon, Vector3 start, Vector3 end, float duration)
    {
        if (duration <= 0f)
        {
            icon.position = end;
            ReleaseIconFly(icon);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = Mathf.SmoothStep(0f, 1f, t);
            icon.position = Vector3.Lerp(start, end, s);
            yield return null;
        }

        icon.position = end;
        ReleaseIconFly(icon);
    }

    private void PrewarmIconFlyPool()
    {
        if (iconFlyPrefab == null || canvasRect == null)
        {
            return;
        }

        for (int i = 0; i < iconFlyPoolSize; i++)
        {
            RectTransform icon = Instantiate(iconFlyPrefab, canvasRect);
            icon.gameObject.SetActive(false);
            iconFlyPool.Push(icon);
        }
    }

    private RectTransform GetIconFly()
    {
        if (iconFlyPool.Count > 0)
        {
            return iconFlyPool.Pop();
        }

        return Instantiate(iconFlyPrefab, canvasRect);
    }

    private void ReleaseIconFly(RectTransform icon)
    {
        icon.gameObject.SetActive(false);
        iconFlyPool.Push(icon);
    }
}
