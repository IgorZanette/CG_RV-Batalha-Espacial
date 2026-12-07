using UnityEngine;

// Chefe que aparece antes do portal: entra pelo topo, se move de um lado a outro e
// dispara em leque. Derrotá-lo conta como abate e libera o portal (G10 do plano).
public class BossControl : MonoBehaviour, IPoolable
{
    [SerializeField] GameObject bulletPrefab;
    [SerializeField] GameObject explosionPrefab;
    [SerializeField] Transform healthBarFill;
    [SerializeField] float entrySpeed = 1.2f;
    [SerializeField] float hoverOffsetFromTop = 1.3f;
    [SerializeField] float moveFrequency = 0.12f;
    [SerializeField] float spreadAngle = 18f;

    int maxHealth;
    int health;
    float fireTimer;
    bool entering;
    bool dead;
    float age;
    SpriteFlash flash;
    SpriteRenderer sr;

    public int Health => health;

    void Awake()
    {
        flash = GetComponent<SpriteFlash>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void OnSpawned()
    {
        var s = DifficultyManager.Current;
        maxHealth = health = Mathf.Max(1, s.bossHealth);
        var stage = StageVisuals.Current;
        if (stage != null && stage.bossSprite != null && sr != null)
        {
            sr.sprite = stage.bossSprite;
            if (TryGetComponent(out BoxCollider2D box)) box.size = (Vector2)stage.bossSprite.bounds.size * 0.8f;
        }
        entering = true;
        dead = false;
        age = 0f;
        fireTimer = 1.5f;
        UpdateBar();
    }

    public void OnDespawned() { }

    void Update()
    {
        float dt = Time.deltaTime;
        var b = ScreenBounds.Get();
        var p = transform.position;

        if (entering)
        {
            p.y -= entrySpeed * dt;
            if (p.y <= b.yMax - hoverOffsetFromTop) entering = false;
        }
        else
        {
            age += dt;
            float halfW = sr != null ? sr.bounds.extents.x : 1f;
            float range = Mathf.Max(0f, b.width * 0.5f - halfW - 0.2f);
            p.x = b.center.x + Mathf.Sin(age * moveFrequency * Mathf.PI * 2f) * range;

            fireTimer -= dt;
            if (fireTimer <= 0f)
            {
                fireTimer = DifficultyManager.Current.bossFireInterval;
                FireSpread();
            }
        }
        transform.position = p;
    }

    void FireSpread()
    {
        var player = PlayerControl.Instance;
        Vector2 aim = player != null && player.isActiveAndEnabled
            ? (Vector2)(player.transform.position - transform.position)
            : Vector2.down;
        float speed = DifficultyManager.Current.enemyBulletSpeed * 0.9f;
        for (int i = -1; i <= 1; i++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, i * spreadAngle) * aim;
            var bullet = Pools.Spawn(bulletPrefab, transform.position + Vector3.down * 0.4f, Quaternion.identity);
            if (bullet != null) bullet.GetComponent<EnemyBullet>().Launch(dir, speed);
        }
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (dead || !col.CompareTag("PlayerBulletTag")) return;
        var bullet = col.GetComponent<PlayerBullet>();
        if (bullet != null && !bullet.TryConsume()) return;
        if (bullet != null) Pools.Despawn(bullet.gameObject);

        health--;
        UpdateBar();
        if (flash != null) flash.Flash();
        if (health <= 0) Die();
    }

    void Die()
    {
        dead = true;
        Vector3 pos = transform.position;
        for (int i = 0; i < 5; i++)
        {
            var offset = (Vector3)(Random.insideUnitCircle * 0.8f);
            var e = Pools.Spawn(explosionPrefab, pos + offset, Quaternion.identity);
            if (e != null) e.transform.localScale *= Random.Range(1.2f, 2f);
        }
        CameraShake.Shake(0.5f, 0.3f);
        TimeScaleController.HitStop(0.15f);

        int points = DifficultyManager.Current.bossPoints;
        GameEvents.EnemyKilled(points, pos);
        FloatingText.Show("+" + points, pos, FloatingText.ScoreColor, 1.4f);
        GameEvents.BossDefeated(pos);
        Pools.Despawn(gameObject);
    }

    void UpdateBar()
    {
        if (healthBarFill == null) return;
        var s = healthBarFill.localScale;
        s.x = maxHealth > 0 ? (float)health / maxHealth : 0f;
        healthBarFill.localScale = s;
    }
}
