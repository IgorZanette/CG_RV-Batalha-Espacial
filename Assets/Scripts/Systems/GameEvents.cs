using System;
using UnityEngine;

public enum MatchResult { Victory, GameOver }

// Canal central de eventos do jogo (padrão Observer): quem emite não conhece quem escuta.
// Cuidado: eventos static sobrevivem entre partidas. Sempre desinscreva em OnDisable.
public static class GameEvents
{
    public static event Action<int, Vector3> OnEnemyKilled;        // pontos, posição
    public static event Action<int, Vector3> OnAsteroidDestroyed;  // pontos, posição
    public static event Action<int, Vector3> OnBonusPoints;        // pontos extras (power-up, bônus)
    public static event Action<int> OnScoreChanged;
    public static event Action<int, int> OnKillsChanged;           // abates, abates exigidos
    public static event Action<int> OnLivesChanged;                // vidas restantes
    public static event Action OnPlayerDamaged;
    public static event Action OnPlayerDied;
    public static event Action OnTimeUp;
    public static event Action OnPortalEntered;
    public static event Action<Vector3> OnBossSpawned;
    public static event Action<Vector3> OnBossDefeated;
    public static event Action OnMatchStarted;
    public static event Action<MatchResult> OnMatchEnded;

    public static void EnemyKilled(int points, Vector3 pos) => OnEnemyKilled?.Invoke(points, pos);
    public static void AsteroidDestroyed(int points, Vector3 pos) => OnAsteroidDestroyed?.Invoke(points, pos);
    public static void BonusPoints(int points, Vector3 pos) => OnBonusPoints?.Invoke(points, pos);
    public static void ScoreChanged(int score) => OnScoreChanged?.Invoke(score);
    public static void KillsChanged(int kills, int required) => OnKillsChanged?.Invoke(kills, required);
    public static void LivesChanged(int lives) => OnLivesChanged?.Invoke(lives);
    public static void PlayerDamaged() => OnPlayerDamaged?.Invoke();
    public static void PlayerDied() => OnPlayerDied?.Invoke();
    public static void TimeUp() => OnTimeUp?.Invoke();
    public static void PortalEntered() => OnPortalEntered?.Invoke();
    public static void BossSpawned(Vector3 pos) => OnBossSpawned?.Invoke(pos);
    public static void BossDefeated(Vector3 pos) => OnBossDefeated?.Invoke(pos);
    public static void MatchStarted() => OnMatchStarted?.Invoke();
    public static void MatchEnded(MatchResult result) => OnMatchEnded?.Invoke(result);

    // Limpa as inscrições ao entrar no Play Mode, mesmo com "domain reload" desativado.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetHandlers()
    {
        OnEnemyKilled = null; OnAsteroidDestroyed = null; OnBonusPoints = null;
        OnScoreChanged = null; OnKillsChanged = null; OnLivesChanged = null;
        OnPlayerDamaged = null; OnPlayerDied = null; OnTimeUp = null; OnPortalEntered = null;
        OnBossSpawned = null; OnBossDefeated = null; OnMatchStarted = null; OnMatchEnded = null;
    }
}
