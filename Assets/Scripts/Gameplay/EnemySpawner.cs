using UnityEngine;

public class EnemySpawner : Spawner
{
    protected override float InitialInterval => Settings.enemySpawnInterval;

    protected override void Spawn()
    {
        Pools.Spawn(prefab, RandomTopPosition(0.4f, 0.4f), Quaternion.identity);
    }
}
