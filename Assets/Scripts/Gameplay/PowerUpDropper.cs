using UnityEngine;

// Escuta os abates e às vezes solta um power-up no lugar do inimigo.
public class PowerUpDropper : MonoBehaviour
{
    [SerializeField] GameObject powerUpPrefab;

    void OnEnable()
    {
        GameEvents.OnEnemyKilled += HandleKill;
        GameEvents.OnBossDefeated += HandleBoss;
    }

    void OnDisable()
    {
        GameEvents.OnEnemyKilled -= HandleKill;
        GameEvents.OnBossDefeated -= HandleBoss;
    }

    void HandleKill(int points, Vector3 pos)
    {
        if (Random.value < DifficultyManager.Current.powerUpDropChance)
            Drop(pos, (PowerUpType)Random.Range(0, 3));
    }

    void HandleBoss(Vector3 pos) => Drop(pos, PowerUpType.ExtraLife);

    public void Drop(Vector3 pos, PowerUpType type)
    {
        if (powerUpPrefab == null) return;
        var go = Pools.Spawn(powerUpPrefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
        go.GetComponent<PowerUp>().Setup(type);
    }
}
