using System.Collections.Generic;
using UnityEngine;

public sealed class GemObjectPool : MonoBehaviour
{
    [SerializeField] private Gem gemPrefab;
    [SerializeField] private int initialSize = 10;

    private readonly Stack<Gem> availableGems = new Stack<Gem>();

    private void Awake()
    {
        for (int index = 0; index < initialSize; index++)
        {
            Gem gem = CreateGem();
            if (gem != null)
            {
                availableGems.Push(gem);
            }
        }
    }

    public Gem Get()
    {
        return availableGems.Count > 0 ? availableGems.Pop() : CreateGem();
    }

    public void Release(Gem gem)
    {
        if (gem == null)
        {
            return;
        }

        gem.Hide();
        gem.transform.SetParent(transform);
        availableGems.Push(gem);
    }

    private Gem CreateGem()
    {
        if (gemPrefab == null)
        {
            Debug.LogError("[Gem][Pool] Create failed because Gem Prefab is missing.", this);
            return null;
        }

        Gem gem = Instantiate(gemPrefab, transform);
        gem.Hide();
        return gem;
    }
}
