using UnityEngine;

// Economia da campanha: moedas por partida, preços da loja e efeito das melhorias.
public static class ProgressionRules
{
    public const int BaseLives = 3;

    public struct ShipInfo
    {
        public string name;
        public int cost;
        public float speedBonus;      // 0.1 = +10% de velocidade
        public float fireRateBonus;   // 0.1 = 10% menos tempo entre tiros
        public bool startsWithShield;
        public string perk;
    }

    public static readonly ShipInfo[] Ships =
    {
        new ShipInfo { name = "Falcão", cost = 0, perk = "Equilibrada" },
        new ShipInfo { name = "Vespa", cost = 250, speedBonus = 0.12f, perk = "+12% velocidade" },
        new ShipInfo { name = "Brasa", cost = 400, fireRateBonus = 0.12f, perk = "+12% cadência" },
        new ShipInfo { name = "Guardiã", cost = 600, startsWithShield = true, perk = "Começa com escudo" },
    };

    public static int MaxLevel(UpgradeType type) => type == UpgradeType.MaxLives ? 2 : 3;

    public static string DisplayName(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.MaxLives: return "Vida máxima";
            case UpgradeType.FireRate: return "Cadência de tiro";
            default: return "Motor";
        }
    }

    static int BaseCost(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.MaxLives: return 200;
            case UpgradeType.FireRate: return 100;
            default: return 80;
        }
    }

    // Preço para subir do nível atual para o próximo; -1 se já está no máximo.
    public static int UpgradeCost(UpgradeType type, int currentLevel)
    {
        if (currentLevel >= MaxLevel(type)) return -1;
        return BaseCost(type) * (Mathf.Max(0, currentLevel) + 1);
    }

    public static bool TryBuyUpgrade(ProgressData data, UpgradeType type)
    {
        int level = data.GetLevel(type);
        int cost = UpgradeCost(type, level);
        if (cost < 0 || data.coins < cost) return false;
        data.coins -= cost;
        data.SetLevel(type, level + 1);
        return true;
    }

    public static bool TryBuyShip(ProgressData data, int index)
    {
        if (index < 0 || index >= Ships.Length || data.OwnsShip(index)) return false;
        int cost = Ships[index].cost;
        if (data.coins < cost) return false;
        data.coins -= cost;
        data.AddShip(index);
        data.selectedShip = index;
        return true;
    }

    public static bool SelectShip(ProgressData data, int index)
    {
        if (!data.OwnsShip(index) || index >= Ships.Length) return false;
        data.selectedShip = index;
        return true;
    }

    // Moedas: 1 a cada 20 pontos, mais um bônus por vitória que cresce com a fase.
    public static int CoinsForMatch(int score, bool victory, int stageIndex, float coinMultiplier)
    {
        float coins = Mathf.Max(0, score) / 20f;
        if (victory) coins += 30 + 20 * Mathf.Max(0, stageIndex);
        return Mathf.Max(0, Mathf.RoundToInt(coins * Mathf.Max(0f, coinMultiplier)));
    }

    public static void AddCoins(ProgressData data, int amount)
    {
        if (amount <= 0) return;
        data.coins += amount;
        data.totalCoinsEarned += amount;
    }

    // Vitória numa fase libera a próxima. Devolve true se uma fase nova foi liberada.
    public static bool RegisterVictory(ProgressData data, string rankingKey, int stageIndex, int stageCount)
    {
        int before = data.GetUnlocked(rankingKey);
        int after = Mathf.Clamp(stageIndex + 2, before, Mathf.Max(1, stageCount));
        data.SetUnlocked(rankingKey, after);
        return after > before;
    }

    public static int MaxLives(int livesLevel) => BaseLives + Mathf.Max(0, livesLevel);

    public static float FireCooldown(float baseCooldown, int fireRateLevel, float shipBonus)
    {
        float reduction = 0.1f * Mathf.Max(0, fireRateLevel) + Mathf.Max(0f, shipBonus);
        return baseCooldown * Mathf.Max(0.4f, 1f - reduction);
    }

    public static float SpeedMultiplier(int speedLevel, float shipBonus)
    {
        return 1f + 0.08f * Mathf.Max(0, speedLevel) + Mathf.Max(0f, shipBonus);
    }
}
