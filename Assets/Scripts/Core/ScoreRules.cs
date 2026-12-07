using UnityEngine;

public static class ScoreRules
{
    // Bônus por tempo restante na vitória.
    public static int TimeBonus(float remainingSeconds, int pointsPerSecond)
    {
        return Mathf.Max(0, Mathf.FloorToInt(remainingSeconds)) * Mathf.Max(0, pointsPerSecond);
    }

    public static string Format(int score) => Mathf.Max(0, score).ToString("000000");
}
