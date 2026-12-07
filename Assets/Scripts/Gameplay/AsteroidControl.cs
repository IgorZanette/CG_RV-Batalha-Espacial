using UnityEngine;

// Vida e pontos proporcionais ao tamanho; os grandes se partem em dois (G5 do plano).
public class AsteroidControl : MonoBehaviour, IPoolable
{
    public GameObject ExplosionGO;

    [SerializeField] float splitDriftSpeed = 1.2f;
    [Tooltip("Variações de sprite sorteadas a cada spawn (vazio = mantém o sprite do prefab)")]
    [SerializeField] Sprite[] variants;

    float speed;
    float scale = 1f;
    int health;
    bool isDestroyed;
    Vector2 drift;
    float spin;
    SpriteFlash flash;
    PooledObject pooled;

    public float Scale => scale;
    public int Health => health;

    void Awake()
    {
        flash = GetComponent<SpriteFlash>();
        pooled = GetComponent<PooledObject>();
    }

    public void OnSpawned()
    {
        if (pooled == null) pooled = GetComponent<PooledObject>();
        speed = DifficultyManager.Current.asteroidSpeed;
        isDestroyed = false;
        drift = Vector2.zero;
        spin = Random.Range(-40f, 40f);
        if (variants != null && variants.Length > 0 && TryGetComponent(out SpriteRenderer sr))
            sr.sprite = variants[Random.Range(0, variants.Length)];
        SetScale(1f);
    }

    public void OnDespawned() { }

    public void SetScale(float s)
    {
        scale = Mathf.Max(AsteroidRules.MinScale, s);
        Vector3 baseScale = pooled != null ? pooled.BaseScale : Vector3.one;
        transform.localScale = baseScale * scale;
        health = AsteroidRules.Health(scale);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        transform.position += (Vector3)((Vector2.down * speed + drift) * dt);
        transform.Rotate(0f, 0f, spin * dt);
        if (ScreenBounds.IsBelow(transform.position, 0.6f * scale) || ScreenBounds.IsOutside(transform.position, 2f * scale))
            Pools.Despawn(gameObject);
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (isDestroyed || !col.CompareTag("PlayerBulletTag")) return;
        var bullet = col.GetComponent<PlayerBullet>();
        if (bullet != null && !bullet.TryConsume()) return;
        if (bullet != null) Pools.Despawn(bullet.gameObject);

        health--;
        if (health > 0)
        {
            if (flash != null) flash.Flash();
            return;
        }
        Break(true);
    }

    // Colidir com a nave destrói o asteroide sem dar pontos (dano tratado pelo PlayerControl).
    public bool HitByPlayerShip()
    {
        if (isDestroyed) return false;
        Break(false);
        return true;
    }

    void Break(bool shotByPlayer)
    {
        isDestroyed = true;
        Vector3 pos = transform.position;
        var explosion = Pools.Spawn(ExplosionGO, pos, Quaternion.identity);
        if (explosion != null) explosion.transform.localScale *= scale;

        if (shotByPlayer)
        {
            int points = AsteroidRules.Points(scale, DifficultyManager.Current.asteroidBasePoints);
            GameEvents.AsteroidDestroyed(points, pos);
            FloatingText.Show("+" + points, pos, FloatingText.ScoreColor);

            if (AsteroidRules.CanSplit(scale))
            {
                float child = AsteroidRules.SplitScale(scale);
                SpawnFragment(pos, child, -1f);
                SpawnFragment(pos, child, 1f);
            }
        }
        Pools.Despawn(gameObject);
    }

    void SpawnFragment(Vector3 pos, float childScale, float side)
    {
        if (pooled == null || pooled.prefab == null) return;
        var go = Pools.Spawn(pooled.prefab, pos + new Vector3(side * 0.2f * childScale, 0f, 0f), Quaternion.identity);
        var a = go.GetComponent<AsteroidControl>();
        a.SetScale(childScale);
        a.drift = new Vector2(side * splitDriftSpeed, 0.4f);
    }
}
