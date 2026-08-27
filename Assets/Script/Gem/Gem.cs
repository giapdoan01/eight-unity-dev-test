using UnityEngine;

public sealed class Gem : MonoBehaviour
{
    [SerializeField] private Renderer gemRenderer;

    private Vector3 baseScale;

    public GemType Type { get; private set; }
    public int Points { get; private set; }

    private void Awake()
    {
        if (gemRenderer == null)
        {
            gemRenderer = GetComponentInChildren<Renderer>();
        }

        baseScale = transform.localScale;
    }

    public void Setup(GemData data)
    {
        Type = data.Type;
        Points = data.Points;

        if (gemRenderer != null && data.Material != null)
        {
            gemRenderer.sharedMaterial = data.Material;
        }
    }

    public void Show(Vector3 position)
    {
        transform.SetPositionAndRotation(position, Quaternion.identity);
        transform.localScale = baseScale;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
