using UnityEngine;

// O movimento vem do Rigidbody2D (velocidade definida pelo PlayerControl).
// Quem acerta o tiro (inimigo, asteroide, chefe) chama TryConsume e devolve o tiro ao pool.
public class PlayerBullet : MonoBehaviour, IPoolable
{
    Rigidbody2D rb;
    bool consumed;

    void Awake() => rb = GetComponent<Rigidbody2D>();

    public void Launch(Vector2 velocity)
    {
        if (rb != null) rb.linearVelocity = velocity;
    }

    public bool TryConsume()
    {
        if (consumed) return false;
        consumed = true;
        return true;
    }

    public void OnSpawned() => consumed = false;

    public void OnDespawned()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    void Update()
    {
        if (ScreenBounds.IsOutside(transform.position, 0.3f)) Pools.Despawn(gameObject);
    }
}
