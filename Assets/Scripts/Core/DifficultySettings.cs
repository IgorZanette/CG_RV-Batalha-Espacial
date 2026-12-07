using UnityEngine;

// Dados de balanceamento de uma dificuldade. Cada dificuldade é um asset
// (Assets/Resources/Difficulty/*.asset): ajustar o jogo é editar o asset no
// Inspector, sem recompilar.
[CreateAssetMenu(menuName = "Batalha/Dificuldade", fileName = "Difficulty")]
public class DifficultySettings : ScriptableObject
{
    [Header("Identificação")]
    public string displayName = "Normal";
    [Tooltip("Chave usada para separar o ranking por dificuldade")]
    public string rankingKey = "Normal";

    [Header("Partida")]
    public float matchDuration = 180f;
    public int killsToWin = 5;

    [Header("Inimigos")]
    public float enemySpawnInterval = 5f;
    public float enemySpeed = 2f;
    public float enemyFirstShotDelay = 1f;
    public float enemyFireInterval = 2.5f;
    public float enemyBulletSpeed = 4f;
    public int enemyPoints = 50;

    [Header("Padrões de movimento (pesos relativos)")]
    [Min(0)] public float straightWeight = 4f;
    [Min(0)] public float sineWeight = 2f;
    [Min(0)] public float diagonalWeight = 2f;
    [Min(0)] public float diveWeight = 1f;

    [Header("Asteroides")]
    public float asteroidSpawnInterval = 4f;
    public float asteroidSpeed = 2f;
    [Tooltip("Escala máxima do asteroide (o original ia até 12x)")]
    public float asteroidMaxScale = 4f;
    public int asteroidBasePoints = 25;

    [Header("Progressão do spawn")]
    public float minSpawnInterval = 1f;
    [Tooltip("A cada N segundos o intervalo máximo de spawn diminui")]
    public float spawnRampStep = 30f;
    public float spawnRampAmount = 1f;

    [Header("Portal")]
    public float portalMinTime = 60f;
    public float portalMaxTime = 120f;

    [Header("Chefe (aparece antes do portal)")]
    public bool bossEnabled = true;
    public int bossHealth = 15;
    public int bossPoints = 500;
    public float bossFireInterval = 1.4f;

    [Header("Power-ups")]
    [Range(0f, 1f)] public float powerUpDropChance = 0.15f;

    [Header("Bônus")]
    [Tooltip("Pontos por segundo restante ao vencer")]
    public int timeBonusPerSecond = 5;

    void OnValidate()
    {
        matchDuration = Mathf.Max(10f, matchDuration);
        killsToWin = Mathf.Max(1, killsToWin);
        minSpawnInterval = Mathf.Max(0.1f, minSpawnInterval);
        enemySpawnInterval = Mathf.Max(minSpawnInterval, enemySpawnInterval);
        asteroidSpawnInterval = Mathf.Max(minSpawnInterval, asteroidSpawnInterval);
        asteroidMaxScale = Mathf.Max(1f, asteroidMaxScale);
        portalMaxTime = Mathf.Max(portalMinTime, portalMaxTime);
        bossHealth = Mathf.Max(1, bossHealth);
    }
}
