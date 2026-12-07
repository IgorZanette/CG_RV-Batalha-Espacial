using UnityEngine;

public static class StageRules
{
    // Margem mínima entre o portal aparecer e o tempo acabar.
    public const float PortalSafetyMargin = 20f;

    // Gera uma cópia da dificuldade com os modificadores da fase aplicados.
    // O asset original nunca é alterado. Sem fase, devolve uma cópia sem mudanças.
    public static DifficultySettings Compose(DifficultySettings baseSettings, StageDefinition stage)
    {
        var s = Object.Instantiate(baseSettings);
        s.name = baseSettings.name + (stage != null ? " + " + stage.name : "");
        if (stage == null) return s;

        if (stage.durationOverride > 0f) s.matchDuration = stage.durationOverride;
        s.killsToWin = baseSettings.killsToWin + Mathf.Max(0, stage.extraKills);

        s.enemySpeed = baseSettings.enemySpeed * stage.enemySpeedMultiplier;
        s.enemySpawnInterval = Mathf.Max(s.minSpawnInterval, baseSettings.enemySpawnInterval * stage.spawnIntervalMultiplier);
        s.asteroidSpawnInterval = Mathf.Max(s.minSpawnInterval, baseSettings.asteroidSpawnInterval * stage.spawnIntervalMultiplier);
        s.enemyFireInterval = Mathf.Max(0.3f, baseSettings.enemyFireInterval * stage.enemyFireIntervalMultiplier);
        s.bossFireInterval = Mathf.Max(0.3f, baseSettings.bossFireInterval * stage.enemyFireIntervalMultiplier);
        s.asteroidSpeed = baseSettings.asteroidSpeed * stage.asteroidSpeedMultiplier;
        s.bossHealth = Mathf.Max(1, Mathf.CeilToInt(baseSettings.bossHealth * stage.bossHealthMultiplier));
        s.sineWeight = baseSettings.sineWeight + Mathf.Max(0f, stage.sineWeightBonus);
        s.diveWeight = baseSettings.diveWeight + Mathf.Max(0f, stage.diveWeightBonus);

        // O portal precisa caber dentro da partida, mesmo com uma duração menor.
        s.portalMaxTime = Mathf.Min(s.portalMaxTime, s.matchDuration - PortalSafetyMargin);
        s.portalMinTime = Mathf.Min(s.portalMinTime, s.portalMaxTime);
        return s;
    }

    public static bool IsUnlocked(int stageIndex, int unlockedCount) => stageIndex >= 0 && stageIndex < Mathf.Max(1, unlockedCount);
}
