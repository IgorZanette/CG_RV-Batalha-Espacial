using UnityEngine;

public class AsteroidSpawner : Spawner
{
    protected override float InitialInterval => Settings.asteroidSpawnInterval;

    protected override void Spawn()
    {
        var go = Pools.Spawn(prefab, RandomTopPosition(0.3f, 0.8f), Quaternion.identity);
        var asteroid = go.GetComponent<AsteroidControl>();
        if (asteroid != null) asteroid.SetScale(Random.Range(1f, Settings.asteroidMaxScale));
    }
}
