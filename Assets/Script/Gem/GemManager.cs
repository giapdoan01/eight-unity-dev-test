using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class GemManager : MonoBehaviour
{
    [SerializeField] private GemFactory factory;
    [SerializeField] private Transform spawnArea;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private float spawnHeight = 10f;
    [SerializeField] private float spawnYOffset = 0.5f;
    [SerializeField] private float flyDuration = 0.35f;

    private readonly List<Gem> activeGems = new List<Gem>();
    private Coroutine spawningRoutine;

    public static GemManager Instance { get; private set; }

    public event System.Action<Gem> OnGemCollected;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void StartSpawning()
    {
        if (spawningRoutine != null)
        {
            return;
        }

        if (factory == null || spawnArea == null || spawnInterval <= 0f)
        {
            return;
        }

        spawningRoutine = StartCoroutine(SpawnRoutine());
    }

    public void StopSpawning()
    {
        if (spawningRoutine != null)
        {
            StopCoroutine(spawningRoutine);
            spawningRoutine = null;
        }
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            SpawnGem();
        }
    }

    private void SpawnGem()
    {
        if (factory == null || spawnArea == null)
        {
            return;
        }

        Gem gem = factory.Create(GetRandomSpawnPosition());
        if (gem != null)
        {
            activeGems.Add(gem);
        }
    }

    public void ClearAllGems()
    {
        for (int i = activeGems.Count - 1; i >= 0; i--)
        {
            Gem gem = activeGems[i];
            activeGems.RemoveAt(i);
            if (factory != null)
            {
                factory.Recycle(gem);
            }
        }
    }

    public void CollectGemsInArea(Vector3 center, float radius)
    {
        for (int i = activeGems.Count - 1; i >= 0; i--)
        {
            Gem gem = activeGems[i];
            if (gem == null)
            {
                activeGems.RemoveAt(i);
                continue;
            }

            Vector3 offset = gem.transform.position - center;
            offset.y = 0f;
            if (offset.sqrMagnitude <= radius * radius)
            {
                activeGems.RemoveAt(i);
                StartCoroutine(CollectGem(gem));
            }
        }
    }

    private IEnumerator CollectGem(Gem gem)
    {
        Vector3 worldPosition = gem.transform.position;

        // Hide the world gem right away; the UI fly icon represents it from here on.
        factory.Recycle(gem);

        if (UIManager.Instance != null && UIManager.Instance.SpawnGemFly(worldPosition, flyDuration))
        {
            yield return new WaitForSeconds(flyDuration);
        }

        OnGemCollected?.Invoke(gem);
    }

    private Vector3 GetRandomSpawnPosition()
    {
        Vector3 areaSize = spawnArea.lossyScale;
        Vector3 center = spawnArea.position;

        Vector3 rayOrigin = new Vector3(
            center.x + Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f),
            center.y + spawnHeight,
            center.z + Random.Range(-areaSize.z * 0.5f, areaSize.z * 0.5f));

        // Cast down from the allowed spawn area to land on the ground below.
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, Mathf.Infinity, groundLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * spawnYOffset;
        }

        return new Vector3(rayOrigin.x, center.y, rayOrigin.z);
    }

    private void OnDisable()
    {
        StopSpawning();
    }
}
