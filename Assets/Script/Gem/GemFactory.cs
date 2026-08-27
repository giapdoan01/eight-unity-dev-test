using UnityEngine;

public sealed class GemFactory : MonoBehaviour
{
    [SerializeField] private GemObjectPool pool;
    [SerializeField] private GemData[] gemTypes;

    public Gem Create(Vector3 position)
    {
        if (pool == null || gemTypes == null || gemTypes.Length == 0)
        {
            return null;
        }

        Gem gem = pool.Get();
        if (gem == null)
        {
            return null;
        }

        gem.Setup(PickRandomGem());
        gem.Show(position);
        return gem;
    }

    private GemData PickRandomGem()
    {
        float totalWeight = 0f;
        for (int i = 0; i < gemTypes.Length; i++)
        {
            totalWeight += Mathf.Max(0f, gemTypes[i].SpawnWeight);
        }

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
    }
}
