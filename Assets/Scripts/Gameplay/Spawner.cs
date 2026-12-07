using UnityEngine;
using UnityEngine.Serialization;

// Base comum dos spawners (inimigos e asteroides): agenda spawns com intervalo
// aleatório e acelera a cada etapa, até o mínimo da dificuldade.
public abstract class Spawner : MonoBehaviour
{
    [FormerlySerializedAs("EnemyGO"), FormerlySerializedAs("AsteroidGO")]
    [SerializeField] protected GameObject prefab;

    [Tooltip("Intervalo máximo atual (definido pela dificuldade ao iniciar)")]
    [FormerlySerializedAs("maxSpawnRateInSeconds")]
    [SerializeField] protected float maxSpawnInterval = 5f;

    public float MaxSpawnInterval => maxSpawnInterval;
    protected DifficultySettings Settings => DifficultyManager.Current;

    protected abstract float InitialInterval { get; }
    protected abstract void Spawn();

    public void Schedule()
    {
        Unschedule();
        maxSpawnInterval = Mathf.Max(Settings.minSpawnInterval, InitialInterval);
        Invoke(nameof(SpawnTick), maxSpawnInterval);
        // 1º aumento após uma etapa inteira (o original disparava no segundo 0)
        InvokeRepeating(nameof(IncreaseSpawnRate), Settings.spawnRampStep, Settings.spawnRampStep);
    }

    public void Unschedule() => CancelInvoke();

    void SpawnTick()
    {
        Spawn();
        Invoke(nameof(SpawnTick), SpawnRateRules.NextDelay(maxSpawnInterval, Settings.minSpawnInterval, Random.value));
    }

    void IncreaseSpawnRate()
    {
        maxSpawnInterval = SpawnRateRules.NextInterval(maxSpawnInterval, Settings.minSpawnInterval, Settings.spawnRampAmount);
        if (SpawnRateRules.ReachedMinimum(maxSpawnInterval, Settings.minSpawnInterval))
            CancelInvoke(nameof(IncreaseSpawnRate));
    }

    // Posição aleatória logo acima da borda superior da tela.
    protected Vector3 RandomTopPosition(float sideMargin, float above)
    {
        var b = ScreenBounds.Get();
        return new Vector3(Random.Range(b.xMin + sideMargin, b.xMax - sideMargin), b.yMax + above, 0f);
    }
}
