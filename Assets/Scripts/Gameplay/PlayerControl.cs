using System.Collections;
using UnityEngine;

public enum PowerUpType { Shield, TripleShot, ExtraLife }

public class PlayerControl : MonoBehaviour
{
    public static PlayerControl Instance { get; private set; }

    public GameObject PlayerBulletGO;
    public GameObject BulletPosition01;
    public GameObject BulletPosition02;
    public GameObject ExplosionGO;
    public GameObject HealthBar;

    [Header("Movimento")]
    public float speed = 5f;
    public float boostMultiplier = 1.6f;   // velocidade máxima com Shift (+60%)
    public float boostSpeed = 2f;          // rapidez da transição do boost

    [Header("Tiro")]
    public float bulletSpeed = 10f;
    [Tooltip("Segure para atirar; intervalo mínimo entre disparos")]
    [SerializeField] float fireCooldown = 0.2f;
    [SerializeField] float tripleShotAngle = 12f;

    [Header("Dano")]
    [SerializeField] float invulnerableTime = 1.5f;
    [SerializeField] float blinkInterval = 0.1f;

    [Header("Power-ups")]
    [SerializeField] SpriteRenderer shieldRenderer;
    [SerializeField] float shieldDuration = 10f;
    [SerializeField] float tripleShotDuration = 8f;
    [SerializeField] int extraLifeBonusWhenFull = 100;

    [Header("Naves (loja)")]
    [Tooltip("Um sprite por nave de ProgressionRules.Ships")]
    [SerializeField] Sprite[] shipSprites;
    [Tooltip("Ícone de vida do HUD para cada nave")]
    [SerializeField] Sprite[] lifeIcons;

    GameObject[] healthDots;
    int lives;
    int maxLives = ProgressionRules.BaseLives;
    float baseSpeed;
    float baseFireCooldown;
    float effectiveFireCooldown;
    float speedMultiplier = 1f;
    float fireTimer;
    bool isInvulnerable;
    float shieldTimer;
    float tripleShotTimer;
    SpriteRenderer spriteRenderer;
    AudioSource shootAudio;
    Coroutine invulnerability;

    public float CurrentSpeed { get; private set; }
    public int Lives => lives;
    public int MaxLives => maxLives;
    public bool IsInvulnerable => isInvulnerable;
    public bool HasShield => shieldTimer > 0f;
    public bool HasTripleShot => tripleShotTimer > 0f;

    void Awake()
    {
        Instance = this;
        spriteRenderer = GetComponent<SpriteRenderer>();
        shootAudio = GetComponent<AudioSource>();
        baseSpeed = speed;
        baseFireCooldown = fireCooldown;
    }

    // Melhorias da loja e nave escolhida.
    void ApplyProgression()
    {
        var data = ProgressManager.Data;
        var ship = ProgressManager.SelectedShip;
        maxLives = ProgressionRules.MaxLives(data.livesLevel);
        speed = baseSpeed * ProgressionRules.SpeedMultiplier(data.speedLevel, ship.speedBonus);
        effectiveFireCooldown = ProgressionRules.FireCooldown(baseFireCooldown, data.fireRateLevel, ship.fireRateBonus);

        int index = data.selectedShip;
        if (shipSprites != null && index < shipSprites.Length && shipSprites[index] != null)
        {
            if (TryGetComponent(out Animator animator)) animator.enabled = false; // o Animator trocaria o sprite de volta
            spriteRenderer.sprite = shipSprites[index];
        }
    }

    public void Init()
    {
        gameObject.SetActive(true);
        ApplyProgression();
        lives = maxLives;

        // desativar o GO interrompe a corrotina de invencibilidade no meio: resetar o estado
        StopAllCoroutines();
        invulnerability = null;
        isInvulnerable = false;
        SetVisible(true);
        shieldTimer = 0f;
        tripleShotTimer = 0f;
        if (shieldRenderer != null) shieldRenderer.enabled = false;

        healthDots = new GameObject[HealthBar.transform.childCount];
        var icon = lifeIcons != null && ProgressManager.Data.selectedShip < lifeIcons.Length ? lifeIcons[ProgressManager.Data.selectedShip] : null;
        for (int i = 0; i < healthDots.Length; i++)
        {
            healthDots[i] = HealthBar.transform.GetChild(i).gameObject;
            if (icon != null && healthDots[i].TryGetComponent(out UnityEngine.UI.Image img)) img.sprite = icon;
        }
        RefreshHealthDots();

        if (ProgressManager.SelectedShip.startsWithShield)
        {
            shieldTimer = shieldDuration;
            if (shieldRenderer != null) shieldRenderer.enabled = true;
        }

        transform.position = Vector3.zero;
        speedMultiplier = 1f;
        CurrentSpeed = speed;
        fireTimer = 0f;
        GameEvents.LivesChanged(lives);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Boost gradativo
        float targetMultiplier = GameInput.SprintHeld ? boostMultiplier : 1f;
        speedMultiplier = Mathf.Lerp(speedMultiplier, targetMultiplier, dt * boostSpeed);
        CurrentSpeed = speed * speedMultiplier;
        Move(GameInput.Move, CurrentSpeed);

        // Segurar para atirar, com cadência limitada
        fireTimer -= dt;
        if (fireTimer <= 0f && GameInput.FireHeld && !TimeScaleController.IsFrozen)
        {
            fireTimer = effectiveFireCooldown;
            Shoot();
        }

        UpdatePowerUps(dt);
    }

    void Shoot()
    {
        if (shootAudio != null && shootAudio.clip != null)
        {
            shootAudio.pitch = Random.Range(0.95f, 1.05f); // evita o efeito "metralhadora robótica"
            shootAudio.PlayOneShot(shootAudio.clip);       // PlayOneShot permite sobreposição
        }

        ShootBullet(BulletPosition01.transform.position, 0f);
        ShootBullet(BulletPosition02.transform.position, 0f);
        if (HasTripleShot)
        {
            Vector3 center = (BulletPosition01.transform.position + BulletPosition02.transform.position) * 0.5f;
            ShootBullet(center, tripleShotAngle);
            ShootBullet(center, -tripleShotAngle);
        }
    }

    void ShootBullet(Vector3 startPos, float angle)
    {
        var rot = Quaternion.Euler(0f, 0f, angle);
        var bullet = Pools.Spawn(PlayerBulletGO, startPos, rot);
        if (bullet == null) return;
        var pb = bullet.GetComponent<PlayerBullet>();
        Vector2 velocity = rot * Vector2.up * bulletSpeed;
        if (pb != null) pb.Launch(velocity);
        else if (bullet.TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = velocity;
    }

    void Move(Vector2 direction, float currentSpeed)
    {
        var b = ScreenBounds.Get();
        // Limites pelo tamanho do sprite, não por margens fixas: funciona em 16:9, 16:10 e 21:9
        Vector2 ext = spriteRenderer != null ? (Vector2)spriteRenderer.bounds.extents : new Vector2(0.25f, 0.3f);

        Vector2 pos = transform.position;
        pos += direction * currentSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, b.xMin + ext.x, b.xMax - ext.x);
        pos.y = Mathf.Clamp(pos.y, b.yMin + ext.y, b.yMax - ext.y);
        transform.SetPositionAndRotation(pos, Quaternion.identity);
    }

    // ---------- Colisões: o jogador trata o contato com naves, asteroides e tiros inimigos ----------

    void OnTriggerEnter2D(Collider2D col)
    {
        if (lives <= 0) return;

        if (col.CompareTag("EnemyShipTag"))
        {
            var enemy = col.GetComponent<EnemyControl>();
            if (enemy != null && !enemy.HitByPlayerShip()) return; // inimigo já destruído
            TryDamage();
        }
        else if (col.CompareTag("AsteroidEntityTag"))
        {
            var asteroid = col.GetComponent<AsteroidControl>();
            if (asteroid != null && !asteroid.HitByPlayerShip()) return;
            TryDamage();
        }
        else if (col.CompareTag("EnemyBulletTag"))
        {
            if (isInvulnerable && !HasShield) return; // durante a invencibilidade o tiro atravessa
            var bullet = col.GetComponent<EnemyBullet>();
            if (bullet != null && !bullet.TryConsume()) return;
            Pools.Despawn(col.gameObject);
            TryDamage();
        }
    }

    void TryDamage()
    {
        if (isInvulnerable) return; // ignora dano durante a janela de invencibilidade

        if (HasShield)
        {
            shieldTimer = 0f;
            if (shieldRenderer != null) shieldRenderer.enabled = false;
            FloatingText.Show("Escudo!", transform.position, FloatingText.InfoColor);
            StartInvulnerability(0.5f);
            return;
        }

        TakeDamage();
    }

    void TakeDamage()
    {
        PlayExplosion();
        lives--;
        RefreshHealthDots();
        GameEvents.LivesChanged(lives);
        GameEvents.PlayerDamaged();
        CameraShake.Shake(0.25f, 0.18f);
        TimeScaleController.HitStop(0.08f);

        if (lives <= 0)
        {
            GameEvents.PlayerDied();
            gameObject.SetActive(false);
            return;
        }

        StartInvulnerability(invulnerableTime);
    }

    void StartInvulnerability(float duration)
    {
        if (invulnerability != null) StopCoroutine(invulnerability);
        invulnerability = StartCoroutine(InvulnerabilityRoutine(duration));
    }

    IEnumerator InvulnerabilityRoutine(float duration)
    {
        isInvulnerable = true;
        bool reduceFlashing = AccessibilitySettings.ReduceFlashing;
        float elapsed = 0f;
        bool visible = true;
        while (elapsed < duration)
        {
            if (reduceFlashing) SetAlpha(0.45f); // sem piscar: só fica translúcida
            else { visible = !visible; SetVisible(visible); }
            yield return new WaitForSeconds(blinkInterval); // respeita a pausa
            elapsed += blinkInterval;
        }
        SetVisible(true);
        isInvulnerable = false;
        invulnerability = null;
    }

    void SetVisible(bool visible)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.enabled = visible;
        SetAlpha(1f);
    }

    void SetAlpha(float a)
    {
        if (spriteRenderer == null) return;
        var c = spriteRenderer.color;
        c.a = a;
        spriteRenderer.color = c;
    }

    void RefreshHealthDots()
    {
        if (healthDots == null) return;
        for (int i = 0; i < healthDots.Length; i++)
            healthDots[i].SetActive(i < lives);
    }

    void PlayExplosion()
    {
        Pools.Spawn(ExplosionGO, transform.position, Quaternion.identity);
    }

    // ---------- Power-ups (G9) ----------

    public void ApplyPowerUp(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Shield:
                shieldTimer = shieldDuration;
                if (shieldRenderer != null) shieldRenderer.enabled = true;
                FloatingText.Show("Escudo", transform.position, FloatingText.InfoColor);
                break;

            case PowerUpType.TripleShot:
                tripleShotTimer = tripleShotDuration;
                FloatingText.Show("Tiro triplo", transform.position, FloatingText.InfoColor);
                break;

            case PowerUpType.ExtraLife:
                if (lives < maxLives)
                {
                    lives++;
                    RefreshHealthDots();
                    GameEvents.LivesChanged(lives);
                    FloatingText.Show("+1 vida", transform.position, FloatingText.InfoColor);
                }
                else
                {
                    GameEvents.BonusPoints(extraLifeBonusWhenFull, transform.position);
                    FloatingText.Show("+" + extraLifeBonusWhenFull, transform.position, FloatingText.ScoreColor);
                }
                break;
        }
    }

    void UpdatePowerUps(float dt)
    {
        if (tripleShotTimer > 0f) tripleShotTimer -= dt;
        if (shieldTimer > 0f)
        {
            shieldTimer -= dt;
            if (shieldRenderer != null)
            {
                // pisca nos últimos 2 s para avisar que vai acabar
                bool ending = shieldTimer < 2f && !AccessibilitySettings.ReduceFlashing;
                shieldRenderer.enabled = shieldTimer > 0f && (!ending || Mathf.Repeat(shieldTimer, 0.3f) > 0.15f);
            }
        }
    }
}
