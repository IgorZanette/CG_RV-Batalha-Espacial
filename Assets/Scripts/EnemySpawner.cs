using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject EnemyGO;

    public float maxSpawnRateInSeconds = 5f;

    const float MIN_SPAWN_INTERVAL = 1f;  // intervalo mínimo entre spawns
    const float SPAWN_RATE_STEP = 30f;    // a cada N segundos o spawn fica mais rápido

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // função para spawnar uma nave inimiga
    void SpawnEnemy()
    {
        // canto inferior esquerdo da tela
        Vector2 min = Camera.main.ViewportToWorldPoint (new Vector2 (0, 0));

        // canto superior direito da tela
        Vector2 max = Camera.main.ViewportToWorldPoint (new Vector2 (1, 1));

        // instanciando um inimigo
        GameObject anEnemy = (GameObject)Instantiate (EnemyGO);
        anEnemy.transform.position = new Vector2(Random.Range(min.x, max.x), max.y);

        ScheduleNextEnemySpawn ();
    }

    void ScheduleNextEnemySpawn()
    {
        float spawnInNSeconds;

        if (maxSpawnRateInSeconds > MIN_SPAWN_INTERVAL)
        {
            // escolhendo um n° entre max e maxSpawnRateInSeconds
            spawnInNSeconds = Random.Range(MIN_SPAWN_INTERVAL, maxSpawnRateInSeconds);
        } 
        else
            spawnInNSeconds = MIN_SPAWN_INTERVAL;

        Invoke(nameof(SpawnEnemy), spawnInNSeconds);
    }

    void IncreaseSpawnRate()
    {
        maxSpawnRateInSeconds = Mathf.Max(MIN_SPAWN_INTERVAL, maxSpawnRateInSeconds - 1f);

        // nunca comparar float com ==: 1.5 - 1 = 0.5 nunca seria igual a 1
        if (maxSpawnRateInSeconds <= MIN_SPAWN_INTERVAL)
            CancelInvoke(nameof(IncreaseSpawnRate));
    }

    public void UnscheduleEnemySpawner()
    {
        CancelInvoke(nameof(SpawnEnemy));
        CancelInvoke(nameof(IncreaseSpawnRate));
    }

    public void ScheduleEnemySpawner()
    {
        // Ajusta o spawn rate conforme a dificuldade
        if (DifficultyManager.CurrentDifficulty == DifficultyManager.Difficulty.Normal)
        {
            maxSpawnRateInSeconds = 5f;
        }
        else if (DifficultyManager.CurrentDifficulty == DifficultyManager.Difficulty.Hard)
        {
            maxSpawnRateInSeconds = 2f;
        }

        Invoke(nameof(SpawnEnemy), maxSpawnRateInSeconds);
        // 1º aumento após SPAWN_RATE_STEP segundos (antes disparava no segundo 0)
        InvokeRepeating(nameof(IncreaseSpawnRate), SPAWN_RATE_STEP, SPAWN_RATE_STEP);
    }

}
