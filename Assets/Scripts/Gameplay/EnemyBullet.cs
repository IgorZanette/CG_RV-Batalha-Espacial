using UnityEngine;

// O contato com o jogador é tratado pelo PlayerControl (que chama TryConsume).
public class EnemyBullet : MonoBehaviour, IPoolable
{
    Vector2 direction;
    float speed;
    bool isReady;
    bool consumed;

    public void Launch(Vector2 dir, float bulletSpeed)
    {
        direction = dir.normalized;
        speed = bulletSpeed;
        isReady = true;
    }

    public void SetDirection(Vector2 dir) => Launch(dir, DifficultyManager.Current.enemyBulletSpeed);

    public bool TryConsume()
    {
        if (consumed) return false;
        consumed = true;
        return true;
    }

    public void OnSpawned()
    {
        isReady = false;
        consumed = false;
    }

    public void OnDespawned() { }

    void Update()
    {
        if (!isReady) return;
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        if (ScreenBounds.IsOutside(transform.position, 0.3f)) Pools.Despawn(gameObject);
    }
}
