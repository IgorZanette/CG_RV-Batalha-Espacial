using UnityEngine;

// Decide quando o portal aparece. Se a dificuldade tiver chefe, ele vem antes
// e o portal só surge quando o chefe é derrotado (G10 do plano).
public class PortalSpawner : MonoBehaviour
{
    public GameObject PortalGO;
    [SerializeField] GameObject bossPrefab;
    [SerializeField] float spawnCheckInterval = 5f;

    float elapsed;     // usa deltaTime: não conta o tempo em pausa (o original usava Time.time)
    float nextCheck;
    bool triggered;
    bool waitingBoss;

    void OnEnable() => GameEvents.OnBossDefeated += HandleBossDefeated;
    void OnDisable() => GameEvents.OnBossDefeated -= HandleBossDefeated;

    public void Schedule()
    {
        elapsed = 0f;
        nextCheck = spawnCheckInterval;
        triggered = false;
        waitingBoss = false;
        enabled = true;
    }

    public void Unschedule()
    {
        triggered = true;
        waitingBoss = false;
    }

    void Update()
    {
        if (triggered) return;
        elapsed += Time.deltaTime;
        var s = DifficultyManager.Current;
        if (elapsed < s.portalMinTime) return;

        bool forced = elapsed >= s.portalMaxTime;
        if (!forced && elapsed < nextCheck) return;
        nextCheck = elapsed + spawnCheckInterval;

        int score = GameSession.Instance != null ? GameSession.Instance.Score : 0;
        if (!PortalSpawnRules.ShouldSpawn(elapsed, s.portalMinTime, s.portalMaxTime, score, Random.value)) return;

        triggered = true;
        if (s.bossEnabled && bossPrefab != null) SpawnBoss();
        else SpawnPortal();
    }

    void SpawnBoss()
    {
        waitingBoss = true;
        var b = ScreenBounds.Get();
        var pos = new Vector3((b.xMin + b.xMax) * 0.5f, b.yMax + 1.2f, 0f);
        Pools.Spawn(bossPrefab, pos, Quaternion.identity);
        GameEvents.BossSpawned(pos);
        FloatingText.Show("ALERTA: CHEFE!", new Vector3(pos.x, b.center.y + 1f, 0f), FloatingText.DangerColor, 1.6f, 1.6f);
    }

    void HandleBossDefeated(Vector3 _)
    {
        if (!waitingBoss) return;
        waitingBoss = false;
        SpawnPortal();
    }

    public void SpawnPortal()
    {
        if (PortalGO == null) return;
        Pools.Spawn(PortalGO, GetRandomSpawnPosition(), Quaternion.identity);
    }

    Vector3 GetRandomSpawnPosition()
    {
        var b = ScreenBounds.Get();
        float centerY = b.center.y;
        float verticalRange = b.height * 0.3f;
        float y = Random.Range(centerY - verticalRange, centerY + verticalRange);
        float x = Random.value < 0.5f
            ? Random.Range(b.xMin + 1f, b.xMin + 2.5f)   // lateral esquerda
            : Random.Range(b.xMax - 2.5f, b.xMax - 1f);  // lateral direita
        return new Vector3(x, y, 0f);
    }
}
