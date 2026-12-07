using UnityEngine;

// Chance de o portal aparecer a cada verificação, conforme a pontuação.
public static class PortalSpawnRules
{
    public const int LowScoreThreshold = 500;
    public const int HighScoreThreshold = 2000;

    // Observação: há um salto de 30% para 40% em 2000 pontos. É intencional e
    // mantém o comportamento original (o teste PortalSpawnRulesTests documenta isso).
    public static float SpawnChance(int score)
    {
        if (score < LowScoreThreshold) return 0.05f;
        if (score < HighScoreThreshold)
        {
            float t = (float)(score - LowScoreThreshold) / (HighScoreThreshold - LowScoreThreshold);
            return Mathf.Lerp(0.10f, 0.30f, t);
        }
        return 0.40f;
    }

    // Decide se o portal deve aparecer agora.
    // roll: número aleatório em [0, 1].
    public static bool ShouldSpawn(float elapsed, float minTime, float maxTime, int score, float roll)
    {
        if (elapsed < minTime) return false;
        if (elapsed >= maxTime) return true;
        return roll <= SpawnChance(score);
    }
}
