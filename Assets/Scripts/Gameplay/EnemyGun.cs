using UnityEngine;

// Tiro periódico na direção do jogador (G1 do plano). Intervalo vem da dificuldade.
public class EnemyGun : MonoBehaviour, IPoolable
{
    public GameObject EnemyBulletGO;

    float cooldown;
    float interval;
    float bulletSpeed;

    public void OnSpawned()
    {
        var s = DifficultyManager.Current;
        interval = s.enemyFireInterval;
        bulletSpeed = s.enemyBulletSpeed;
        cooldown = s.enemyFirstShotDelay;
    }

    public void OnDespawned() { }

    void Update()
    {
        if (interval <= 0f) OnSpawned(); // criado fora do pool
        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;
        cooldown = interval * Random.Range(0.85f, 1.15f);
        Fire();
    }

    void Fire()
    {
        var player = PlayerControl.Instance;
        if (player == null || !player.isActiveAndEnabled) return;
        var b = ScreenBounds.Get();
        Vector3 pos = transform.position;
        if (pos.y > b.yMax || pos.y < player.transform.position.y) return; // fora da tela ou já passou do jogador

        var bullet = Pools.Spawn(EnemyBulletGO, pos, Quaternion.identity);
        if (bullet != null)
            bullet.GetComponent<EnemyBullet>().Launch(player.transform.position - pos, bulletSpeed);
    }
}
