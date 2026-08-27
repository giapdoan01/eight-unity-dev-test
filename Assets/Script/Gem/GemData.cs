using System;
using UnityEngine;

public enum GemType
{
    OnePoint,
    ThreePoints,
    FivePoints
}

[Serializable]
public struct GemData
{
    [SerializeField] private GemType type;
    [SerializeField] private int points;
    [SerializeField] private Material material;
    [SerializeField, Min(0f)] private float spawnWeight;

    public GemType Type => type;
    public int Points => points;
    public Material Material => material;
    public float SpawnWeight => spawnWeight;
}
