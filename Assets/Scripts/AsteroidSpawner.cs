using UnityEngine;

public class AsteroidSpawner : MonoBehaviour
{
    public GameObject AsteroidGO;

    public float maxSpawnRateInSeconds = 5f;

    const float MIN_SPAWN_INTERVAL = 1f;  // intervalo mínimo entre spawns
    const float SPAWN_RATE_STEP = 30f;    // a cada N segundos o spawn fica mais rápido

    // aumenta o tamanho do asteroide randomicamente
    public float maxScaleMultiplier = 12f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // função para spawnar um asteroide
    void SpawnAsteroid()
    {
        // canto inferior esquerdo da tela
        Vector2 min = Camera.main.ViewportToWorldPoint (new Vector2 (0, 0));

        // canto superior direito da tela
        Vector2 max = Camera.main.ViewportToWorldPoint (new Vector2 (1, 1));

        // instanciando um asteroide
        GameObject anAsteroid = (GameObject)Instantiate (AsteroidGO);
        anAsteroid.transform.position = new Vector2(Random.Range(min.x, max.x), max.y);

        // aplicando a escala aleatoria
        float randomScale = Random.Range(1f, maxScaleMultiplier);
        anAsteroid.transform.localScale *= randomScale;

        ScheduleNextAsteroidSpawn ();
    }

    void ScheduleNextAsteroidSpawn()
    {
        float spawnInNSeconds;

        if (maxSpawnRateInSeconds > MIN_SPAWN_INTERVAL)
        {
            // escolhendo um n° entre max e maxSpawnRateInSeconds
            spawnInNSeconds = Random.Range(MIN_SPAWN_INTERVAL, maxSpawnRateInSeconds);
        } 
        else
            spawnInNSeconds = MIN_SPAWN_INTERVAL;

        Invoke(nameof(SpawnAsteroid), spawnInNSeconds);
    }

    void IncreaseSpawnRate()
    {
        maxSpawnRateInSeconds = Mathf.Max(MIN_SPAWN_INTERVAL, maxSpawnRateInSeconds - 1f);

        // nunca comparar float com ==: 1.5 - 1 = 0.5 nunca seria igual a 1
        if (maxSpawnRateInSeconds <= MIN_SPAWN_INTERVAL)
            CancelInvoke(nameof(IncreaseSpawnRate));
    }

    public void UnscheduleAsteroidSpawner()
    {
        CancelInvoke(nameof(SpawnAsteroid));
        CancelInvoke(nameof(IncreaseSpawnRate));
    }

    public void ScheduleAsteroidSpawner()
    {
        if (DifficultyManager.CurrentDifficulty == DifficultyManager.Difficulty.Normal)
        {
            maxSpawnRateInSeconds = 4f;
        }
        else
        {
            maxSpawnRateInSeconds = 1.5f;
        }

        Invoke(nameof(SpawnAsteroid), maxSpawnRateInSeconds);
        // 1º aumento após SPAWN_RATE_STEP segundos (antes disparava no segundo 0)
        InvokeRepeating(nameof(IncreaseSpawnRate), SPAWN_RATE_STEP, SPAWN_RATE_STEP);
    }

}
