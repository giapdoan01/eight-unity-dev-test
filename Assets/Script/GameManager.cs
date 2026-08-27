using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GameManager : MonoBehaviour
{
    private const string ScoreKey = "GameScore";

    [SerializeField] private int winScore = 50;
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private CharacterController playerController;

    [Header("Win VFX")]
    [SerializeField] private ParticleSystem winVFXPrefab;
    [SerializeField] private int minVfxCount = 4;
    [SerializeField] private int maxVfxCount = 6;
    [SerializeField] private float vfxRadius = 3f;
    [SerializeField] private float vfxHeightOffset = 1f;
    [SerializeField] private int winVFXPoolSize = 6;

    private readonly Stack<ParticleSystem> winVFXPool = new Stack<ParticleSystem>();
    private readonly List<ParticleSystem> activeWinVFX = new List<ParticleSystem>();

    public static GameManager Instance { get; private set; }

    public event Action<int> OnScoreChanged;
    public event Action OnGameWon;

    private int score;

    public int Score => score;
    public int WinScore => winScore;
    public bool IsGameWon { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        score = PlayerPrefs.GetInt(ScoreKey, 0);
        PrewarmWinVFXPool();
    }

    private void Start()
    {
        if (GemManager.Instance != null)
        {
            GemManager.Instance.OnGemCollected += HandleGemCollected;
        }
    }

    private void OnDestroy()
    {
        if (GemManager.Instance != null)
        {
            GemManager.Instance.OnGemCollected -= HandleGemCollected;
        }
    }

    public void StartGame()
    {
        if (GemManager.Instance != null)
        {
            GemManager.Instance.StartSpawning();
        }
    }

    public void ResetScore()
    {
        score = 0;
        SaveScore();
    }

    public void AddScore(int points)
    {
        if (IsGameWon)
        {
            return;
        }

        score += points;
        SaveScore();
        OnScoreChanged?.Invoke(score);

        if (score >= winScore)
        {
            WinGame();
        }
    }

    public void RestartGame()
    {
        IsGameWon = false;
        score = 0;
        SaveScore();
        OnScoreChanged?.Invoke(score);

        ClearWinVFX();

        if (GemManager.Instance != null)
        {
            GemManager.Instance.ClearAllGems();
        }

        if (playerController != null && playerSpawnPoint != null)
        {
            playerController.enabled = false;
            playerController.transform.SetPositionAndRotation(playerSpawnPoint.position, playerSpawnPoint.rotation);
            playerController.enabled = true;
        }

        SetPlayerMovement(true);

        if (GemManager.Instance != null)
        {
            GemManager.Instance.StartSpawning();
        }
    }

    private void WinGame()
    {
        IsGameWon = true;
        SpawnWinVFX();
        ClearSavedScore();
        SetPlayerMovement(false);
        OnGameWon?.Invoke();
    }

    private void SetPlayerMovement(bool enabled)
    {
        if (playerController != null && playerController.TryGetComponent(out PlayerController player))
        {
            player.SetControlsEnabled(enabled);
        }
    }

    private void ClearSavedScore()
    {
        PlayerPrefs.SetInt(ScoreKey, 0);
        PlayerPrefs.Save();
    }

    private void SpawnWinVFX()
    {
        if (winVFXPrefab == null || playerController == null)
        {
            return;
        }

        Vector3 center = playerController.transform.position + Vector3.up * vfxHeightOffset;
        int count = UnityEngine.Random.Range(minVfxCount, maxVfxCount + 1);

        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f);
            float radius = vfxRadius * UnityEngine.Random.Range(0.7f, 1.15f);
            Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

            ParticleSystem vfx = GetWinVFX();
            vfx.transform.SetPositionAndRotation(center + offset, Quaternion.identity);
            vfx.gameObject.SetActive(true);
            vfx.Play();
            activeWinVFX.Add(vfx);
        }
    }

    private void ClearWinVFX()
    {
        for (int i = activeWinVFX.Count - 1; i >= 0; i--)
        {
            ParticleSystem vfx = activeWinVFX[i];
            activeWinVFX.RemoveAt(i);
            if (vfx == null)
            {
                continue;
            }

            vfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            vfx.gameObject.SetActive(false);
            winVFXPool.Push(vfx);
        }
    }

    private void PrewarmWinVFXPool()
    {
        if (winVFXPrefab == null)
        {
            return;
        }

        for (int i = 0; i < winVFXPoolSize; i++)
        {
            ParticleSystem vfx = Instantiate(winVFXPrefab, transform);
            vfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            vfx.gameObject.SetActive(false);
            winVFXPool.Push(vfx);
        }
    }

    private ParticleSystem GetWinVFX()
    {
        return winVFXPool.Count > 0 ? winVFXPool.Pop() : Instantiate(winVFXPrefab, transform);
    }

    private void SaveScore()
    {
        PlayerPrefs.SetInt(ScoreKey, score);
        PlayerPrefs.Save();
    }

    private void HandleGemCollected(Gem gem)
    {
        AddScore(gem.Points);
    }
}
