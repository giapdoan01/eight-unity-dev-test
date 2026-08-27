using UnityEngine;

public sealed class GemFactory : MonoBehaviour
{
    [SerializeField] private GemObjectPool pool;
    [SerializeField] private GemData[] gemTypes;

    public Gem Create(Vector3 position)
    {
        Debug.Log($"[Gem][Factory] Create requested at {position}.", this);

        if (pool == null || gemTypes == null || gemTypes.Length == 0)
        {
            Debug.LogError($"[Gem][Factory] Create failed. Pool: {(pool == null ? "MISSING" : pool.name)} | " +
                           $"Gem Types: {(gemTypes == null ? "NULL" : gemTypes.Length.ToString())}", this);
            return null;
        }

        Gem gem = pool.Get();
        if (gem == null)
        {
            Debug.LogError("[Gem][Factory] Pool returned null Gem.", this);
            return null;
        }

        GemData data = PickRandomGem();
        Debug.Log($"[Gem][Factory] Selected type: {data.Type} | Points: {data.Points} | " +
                  $"Material: {(data.Material == null ? "MISSING" : data.Material.name)}", this);
        gem.Setup(data);
        gem.Show(position);
        Debug.Log($"[Gem][Factory] Gem created: {gem.name}.", this);
        return gem;
    }

    private GemData PickRandomGem()
    {
        float totalWeight = 0f;
        for (int i = 0; i < gemTypes.Length; i++)
        {
            totalWeight += Mathf.Max(0f, gemTypes[i].SpawnWeight);
        }

        // Fallback to uniform selection when every weight is zero or unset.
        if (totalWeight <= 0f)
        {
            return gemTypes[Random.Range(0, gemTypes.Length)];
        }

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        for (int i = 0; i < gemTypes.Length; i++)
        {
            cumulative += Mathf.Max(0f, gemTypes[i].SpawnWeight);
            if (roll < cumulative)
            {
                return gemTypes[i];
            }
        }

        return gemTypes[gemTypes.Length - 1];
    }

    public void Recycle(Gem gem)
    {
        if (pool != null)
        {
            pool.Release(gem);
        }
        else
        {
            Debug.LogError("[Gem][Factory] Recycle failed because Pool is missing.", this);
        }
    }
}
