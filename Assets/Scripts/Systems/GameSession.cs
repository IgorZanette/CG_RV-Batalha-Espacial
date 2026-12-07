using UnityEngine;

// Dono único de pontos e abates da partida atual.
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public int Score { get; private set; }
    public int Kills { get; private set; }
    public int KillsRequired { get; private set; } = 5;
    public bool PortalUnlocked => Kills >= KillsRequired;

    void Awake() => Instance = this;

    void OnEnable()
    {
        GameEvents.OnEnemyKilled += HandleKill;
        GameEvents.OnAsteroidDestroyed += HandlePoints;
        GameEvents.OnBonusPoints += HandlePoints;
    }

    void OnDisable() // evita que um objeto destruído continue recebendo eventos
    {
        GameEvents.OnEnemyKilled -= HandleKill;
        GameEvents.OnAsteroidDestroyed -= HandlePoints;
        GameEvents.OnBonusPoints -= HandlePoints;
    }

    public void ResetSession(DifficultySettings settings)
    {
        Score = 0;
        Kills = 0;
        KillsRequired = settings != null ? settings.killsToWin : 5;
        GameEvents.ScoreChanged(Score);
        GameEvents.KillsChanged(Kills, KillsRequired);
    }

    public void AddScore(int points)
    {
        if (points == 0) return;
        Score = Mathf.Max(0, Score + points);
        GameEvents.ScoreChanged(Score);
    }

    void HandleKill(int points, Vector3 _)
    {
        Kills++;
        GameEvents.KillsChanged(Kills, KillsRequired);
        AddScore(points);
    }

    void HandlePoints(int points, Vector3 _) => AddScore(points);
}
