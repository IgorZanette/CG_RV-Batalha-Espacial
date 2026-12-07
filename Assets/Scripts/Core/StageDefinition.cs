using UnityEngine;

// Uma fase da campanha. Os números são modificadores aplicados por cima da dificuldade
// escolhida (Normal/Hard), então cada fase fica mais difícil nas duas dificuldades.
[CreateAssetMenu(menuName = "Batalha Espacial/Fase", fileName = "Stage")]
public class StageDefinition : ScriptableObject
{
    [Header("Identificação")]
    public string displayName = "Fase 1";
    public string subtitle = "Cinturão de asteroides";

    [Header("Modificadores (1 = igual à dificuldade)")]
    [Tooltip("0 = usa a duração da dificuldade")]
    public float durationOverride = 0f;
    [Tooltip("Abates a mais exigidos para liberar o portal")]
    public int extraKills = 0;
    public float enemySpeedMultiplier = 1f;
    [Tooltip("< 1 = inimigos e asteroides aparecem mais rápido")]
    public float spawnIntervalMultiplier = 1f;
    [Tooltip("< 1 = inimigos atiram com mais frequência")]
    public float enemyFireIntervalMultiplier = 1f;
    public float asteroidSpeedMultiplier = 1f;
    public float bossHealthMultiplier = 1f;
    public float sineWeightBonus = 0f;
    public float diveWeightBonus = 0f;
    [Tooltip("Multiplica as moedas ganhas na fase")]
    public float coinMultiplier = 1f;

    [Header("Visual")]
    public Sprite[] enemySprites;
    public Sprite bossSprite;
    public Sprite background;
    public Color backgroundTint = Color.white;
    [Tooltip("Filtro de cor do pós-processamento (multiplica a paleta por área)")]
    public Color colorFilter = Color.white;

    void OnValidate()
    {
        durationOverride = Mathf.Max(0f, durationOverride);
        extraKills = Mathf.Max(0, extraKills);
        enemySpeedMultiplier = Mathf.Max(0.1f, enemySpeedMultiplier);
        spawnIntervalMultiplier = Mathf.Max(0.1f, spawnIntervalMultiplier);
        enemyFireIntervalMultiplier = Mathf.Max(0.1f, enemyFireIntervalMultiplier);
        asteroidSpeedMultiplier = Mathf.Max(0.1f, asteroidSpeedMultiplier);
        bossHealthMultiplier = Mathf.Max(0.1f, bossHealthMultiplier);
        coinMultiplier = Mathf.Max(0f, coinMultiplier);
    }
}
