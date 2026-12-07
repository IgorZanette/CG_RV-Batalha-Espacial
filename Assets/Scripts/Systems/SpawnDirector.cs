using UnityEngine;

// Agenda e encerra todos os spawners e limpa a área de jogo.
public class SpawnDirector : MonoBehaviour
{
    [SerializeField] EnemySpawner enemySpawner;
    [SerializeField] AsteroidSpawner asteroidSpawner;
    [SerializeField] PortalSpawner portalSpawner;

    public void ScheduleAll()
    {
        if (enemySpawner != null) enemySpawner.Schedule();
        if (asteroidSpawner != null) asteroidSpawner.Schedule();
        if (portalSpawner != null) portalSpawner.Schedule();
    }

    public void UnscheduleAll()
    {
        if (enemySpawner != null) enemySpawner.Unschedule();
        if (asteroidSpawner != null) asteroidSpawner.Unschedule();
        if (portalSpawner != null) portalSpawner.Unschedule();
    }

    // Para os spawners e devolve inimigos, asteroides, tiros, portal, chefe e power-ups ao pool.
    public void ClearPlayfield()
    {
        UnscheduleAll();
        Pools.DespawnAll();
        FloatingText.ClearAll();
    }
}
