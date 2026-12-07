using UnityEngine;

public enum EnemyMovePattern { Straight, Sine, Diagonal, Dive }

public class EnemyControl : MonoBehaviour, IPoolable
{
    public GameObject ExplosionGO;

    [Header("Padrões de movimento")]
    [SerializeField] float sineAmplitude = 1.2f;
    [SerializeField] float sineFrequency = 0.6f;
    [SerializeField] float diagonalSpeedX = 1.4f;
    [Tooltip("Fração da altura da tela, a partir do topo, em que o mergulho começa")]
    [SerializeField] float diveStartFraction = 0.3f;
    [SerializeField] float diveSpeedMultiplier = 2.2f;

    float speed;
    bool isDestroyed;
    EnemyMovePattern pattern;
    float age;
    float originX;
    float dirX;
    bool diving;
    Vector2 diveDir;
    SpriteRenderer sr;

    public EnemyMovePattern Pattern => pattern;

    BoxCollider2D box;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
    }

    // Sprite da fase atual (cada fase tem a sua frota); a hitbox acompanha o sprite.
    void ApplyStageSprite()
    {
        var sprite = StageVisuals.RandomEnemySprite();
        if (sprite == null || sr == null) return;
        sr.sprite = sprite;
        if (box != null) box.size = (Vector2)sprite.bounds.size * 0.7f;
    }

    public void OnSpawned()
    {
        var s = DifficultyManager.Current;
        speed = s.enemySpeed;
        ApplyStageSprite();
        isDestroyed = false;
        pattern = PickPattern(s);
        age = 0f;
        originX = transform.position.x;
        dirX = Random.value < 0.5f ? -1f : 1f;
        diving = false;
    }

    public void OnDespawned() { }

    // Permite forçar um padrão (testes e ondas especiais).
    public void SetPattern(EnemyMovePattern p) => pattern = p;

    static EnemyMovePattern PickPattern(DifficultySettings s)
    {
        float total = s.straightWeight + s.sineWeight + s.diagonalWeight + s.diveWeight;
        if (total <= 0f) return EnemyMovePattern.Straight;
        float r = Random.value * total;
        if ((r -= s.straightWeight) < 0f) return EnemyMovePattern.Straight;
        if ((r -= s.sineWeight) < 0f) return EnemyMovePattern.Sine;
        if ((r -= s.diagonalWeight) < 0f) return EnemyMovePattern.Diagonal;
        return EnemyMovePattern.Dive;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        var b = ScreenBounds.Get();
        float halfW = sr != null ? sr.bounds.extents.x : 0.3f;
        Vector3 p = transform.position;

        switch (pattern)
        {
            case EnemyMovePattern.Straight:
                p.y -= speed * dt;
                break;

            case EnemyMovePattern.Sine:
                p.y -= speed * dt;
                p.x = originX + Mathf.Sin(age * sineFrequency * Mathf.PI * 2f) * sineAmplitude;
                p.x = Mathf.Clamp(p.x, b.xMin + halfW, b.xMax - halfW);
                break;

            case EnemyMovePattern.Diagonal:
                p.y -= speed * dt;
                p.x += dirX * diagonalSpeedX * dt;
                if (p.x < b.xMin + halfW) { p.x = b.xMin + halfW; dirX = 1f; }
                else if (p.x > b.xMax - halfW) { p.x = b.xMax - halfW; dirX = -1f; }
                break;

            case EnemyMovePattern.Dive:
                if (!diving)
                {
                    p.y -= speed * 0.7f * dt;
                    if (p.y <= b.yMax - b.height * diveStartFraction) StartDive(p);
                }
                else
                {
                    p += (Vector3)(diveDir * speed * diveSpeedMultiplier * dt);
                }
                break;
        }

        transform.position = p;

        if (p.y < b.yMin - 0.6f || p.x < b.xMin - 1.5f || p.x > b.xMax + 1.5f)
            Pools.Despawn(gameObject);
    }

    void StartDive(Vector3 from)
    {
        diving = true;
        var player = PlayerControl.Instance;
        Vector2 target = player != null && player.isActiveAndEnabled ? (Vector2)player.transform.position : (Vector2)from + Vector2.down;
        diveDir = (target - (Vector2)from).normalized;
        if (diveDir.y > -0.4f) diveDir = new Vector2(diveDir.x, -0.4f).normalized; // sempre desce
    }

    // Só o tiro do jogador conta como abate (regra de vitória). A colisão com a nave
    // é tratada pelo PlayerControl, que chama HitByPlayerShip.
    void OnTriggerEnter2D(Collider2D col)
    {
        if (isDestroyed || !col.CompareTag("PlayerBulletTag")) return;
        var bullet = col.GetComponent<PlayerBullet>();
        if (bullet != null && !bullet.TryConsume()) return;
        if (bullet != null) Pools.Despawn(bullet.gameObject);

        Explode();
        int points = DifficultyManager.Current.enemyPoints;
        GameEvents.EnemyKilled(points, transform.position);
        FloatingText.Show("+" + points, transform.position, FloatingText.ScoreColor);
        TimeScaleController.HitStop(0.04f);
        Pools.Despawn(gameObject);
    }

    // Colidir com a nave destrói o inimigo, mas não conta abate nem dá pontos.
    public bool HitByPlayerShip()
    {
        if (isDestroyed) return false;
        Explode();
        Pools.Despawn(gameObject);
        return true;
    }

    void Explode()
    {
        isDestroyed = true;
        Pools.Spawn(ExplosionGO, transform.position, Quaternion.identity);
    }
}
