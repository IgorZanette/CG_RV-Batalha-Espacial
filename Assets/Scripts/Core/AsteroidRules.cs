using UnityEngine;

// Vida, pontos e divisão dos asteroides conforme o tamanho (G5 do plano).
public static class AsteroidRules
{
    public const float SplitThreshold = 2.5f;
    public const float MinScale = 1f;

    public static int Health(float scale)
    {
        return Mathf.Clamp(Mathf.CeilToInt(scale * 0.75f), 1, 4);
    }

    // Pontos proporcionais ao tamanho, sempre múltiplos de 5.
    public static int Points(float scale, int basePoints)
    {
        float raw = basePoints * Mathf.Max(MinScale, scale);
        return Mathf.Max(5, Mathf.RoundToInt(raw / 5f) * 5);
    }

    public static bool CanSplit(float scale) => scale >= SplitThreshold;

    public static float SplitScale(float scale) => Mathf.Max(MinScale, scale * 0.5f);
}
