using NUnit.Framework;
using UnityEngine;

public class StageRulesTests
{
    static DifficultySettings Base()
    {
        var d = ScriptableObject.CreateInstance<DifficultySettings>();
        d.matchDuration = 180f;
        d.killsToWin = 5;
        d.enemySpeed = 2f;
        d.enemySpawnInterval = 5f;
        d.asteroidSpawnInterval = 4f;
        d.minSpawnInterval = 1f;
        d.enemyFireInterval = 2.5f;
        d.bossHealth = 12;
        d.portalMinTime = 60f;
        d.portalMaxTime = 120f;
        return d;
    }

    [Test]
    public void Compose_WithoutStage_CopiesWithoutChangingOriginal()
    {
        var b = Base();
        var c = StageRules.Compose(b, null);
        Assert.AreNotSame(b, c);
        Assert.AreEqual(b.killsToWin, c.killsToWin);
        Assert.AreEqual(b.enemySpeed, c.enemySpeed);
    }

    [Test]
    public void Compose_AppliesModifiers_AndKeepsBaseIntact()
    {
        var b = Base();
        var stage = ScriptableObject.CreateInstance<StageDefinition>();
        stage.extraKills = 3;
        stage.enemySpeedMultiplier = 1.5f;
        stage.spawnIntervalMultiplier = 0.5f;
        stage.bossHealthMultiplier = 1.5f;
        var c = StageRules.Compose(b, stage);

        Assert.AreEqual(8, c.killsToWin);
        Assert.AreEqual(3f, c.enemySpeed, 0.001f);
        Assert.AreEqual(2.5f, c.enemySpawnInterval, 0.001f);
        Assert.AreEqual(2f, c.asteroidSpawnInterval, 0.001f);
        Assert.AreEqual(18, c.bossHealth);
        Assert.AreEqual(5, b.killsToWin, "o asset original não pode mudar");
    }

    [Test]
    public void Compose_NeverGoesBelowMinimumSpawnInterval()
    {
        var stage = ScriptableObject.CreateInstance<StageDefinition>();
        stage.spawnIntervalMultiplier = 0.1f;
        var c = StageRules.Compose(Base(), stage);
        Assert.AreEqual(1f, c.enemySpawnInterval);
        Assert.AreEqual(1f, c.asteroidSpawnInterval);
    }

    [Test]
    public void Compose_ShortDuration_KeepsPortalInsideMatch()
    {
        var stage = ScriptableObject.CreateInstance<StageDefinition>();
        stage.durationOverride = 90f;
        var c = StageRules.Compose(Base(), stage);
        Assert.AreEqual(90f, c.matchDuration);
        Assert.LessOrEqual(c.portalMaxTime, 90f - StageRules.PortalSafetyMargin);
        Assert.LessOrEqual(c.portalMinTime, c.portalMaxTime);
    }

    [Test]
    public void IsUnlocked_FirstStageAlwaysOpen()
    {
        Assert.IsTrue(StageRules.IsUnlocked(0, 0));
        Assert.IsTrue(StageRules.IsUnlocked(1, 2));
        Assert.IsFalse(StageRules.IsUnlocked(2, 2));
        Assert.IsFalse(StageRules.IsUnlocked(-1, 3));
    }

    [Test]
    public void StageAssets_GetHarderInOrder()
    {
        var stages = Resources.LoadAll<StageDefinition>("Stages");
        Assert.GreaterOrEqual(stages.Length, 3, "esperava 3 fases em Resources/Stages");
        System.Array.Sort(stages, (a, b) => string.CompareOrdinal(a.name, b.name));
        for (int i = 1; i < stages.Length; i++)
        {
            Assert.GreaterOrEqual(stages[i].extraKills, stages[i - 1].extraKills);
            Assert.LessOrEqual(stages[i].spawnIntervalMultiplier, stages[i - 1].spawnIntervalMultiplier);
            Assert.GreaterOrEqual(stages[i].coinMultiplier, stages[i - 1].coinMultiplier);
        }
        foreach (var s in stages)
        {
            Assert.IsNotEmpty(s.enemySprites, s.name + " sem sprites de inimigo");
            Assert.IsNotNull(s.bossSprite, s.name + " sem sprite de chefe");
        }
    }
}

public class ProgressionRulesTests
{
    [Test]
    public void NewProgress_HasFirstShipAndOneStage()
    {
        var d = new ProgressData();
        Assert.AreEqual(0, d.coins);
        Assert.IsTrue(d.OwnsShip(0));
        Assert.IsFalse(d.OwnsShip(1));
        Assert.AreEqual(1, d.GetUnlocked("Normal"));
        Assert.AreEqual(1, d.GetUnlocked("Hard"));
    }

    [Test]
    public void Coins_FromScoreAndVictory()
    {
        Assert.AreEqual(50, ProgressionRules.CoinsForMatch(1000, false, 0, 1f));
        Assert.AreEqual(80, ProgressionRules.CoinsForMatch(1000, true, 0, 1f));
        Assert.AreEqual(100, ProgressionRules.CoinsForMatch(1000, true, 1, 1f));
        Assert.AreEqual(130, ProgressionRules.CoinsForMatch(1000, true, 1, 1.3f));
        Assert.AreEqual(0, ProgressionRules.CoinsForMatch(-50, false, 0, 1f));
    }

    [Test]
    public void BuyUpgrade_SpendsCoinsAndStopsAtMax()
    {
        var d = new ProgressData { coins = 10000 };
        int max = ProgressionRules.MaxLevel(UpgradeType.MaxLives);
        for (int i = 0; i < max; i++) Assert.IsTrue(ProgressionRules.TryBuyUpgrade(d, UpgradeType.MaxLives));
        Assert.IsFalse(ProgressionRules.TryBuyUpgrade(d, UpgradeType.MaxLives));
        Assert.AreEqual(-1, ProgressionRules.UpgradeCost(UpgradeType.MaxLives, max));
        Assert.AreEqual(10000 - 200 - 400, d.coins);
        Assert.AreEqual(5, ProgressionRules.MaxLives(d.livesLevel));
    }

    [Test]
    public void BuyUpgrade_FailsWithoutCoins()
    {
        var d = new ProgressData { coins = 50 };
        Assert.IsFalse(ProgressionRules.TryBuyUpgrade(d, UpgradeType.FireRate));
        Assert.AreEqual(50, d.coins);
        Assert.AreEqual(0, d.fireRateLevel);
    }

    [Test]
    public void Ships_BuySelectsAndOnlyOwnedCanBeSelected()
    {
        var d = new ProgressData { coins = 300 };
        Assert.IsFalse(ProgressionRules.SelectShip(d, 1));
        Assert.IsTrue(ProgressionRules.TryBuyShip(d, 1));
        Assert.AreEqual(1, d.selectedShip);
        Assert.AreEqual(50, d.coins);
        Assert.IsFalse(ProgressionRules.TryBuyShip(d, 1), "não compra a mesma nave duas vezes");
        Assert.IsTrue(ProgressionRules.SelectShip(d, 0));
        Assert.AreEqual(0, d.selectedShip);
    }

    [Test]
    public void Victory_UnlocksNextStage_PerDifficulty()
    {
        var d = new ProgressData();
        Assert.IsTrue(ProgressionRules.RegisterVictory(d, "Normal", 0, 3));
        Assert.AreEqual(2, d.GetUnlocked("Normal"));
        Assert.AreEqual(1, d.GetUnlocked("Hard"), "Hard tem progresso separado");
        Assert.IsFalse(ProgressionRules.RegisterVictory(d, "Normal", 0, 3), "repetir a fase 1 não libera mais nada");
        Assert.IsTrue(ProgressionRules.RegisterVictory(d, "Normal", 1, 3));
        Assert.IsFalse(ProgressionRules.RegisterVictory(d, "Normal", 2, 3), "não passa do número de fases");
        Assert.AreEqual(3, d.GetUnlocked("Normal"));
    }

    [Test]
    public void Upgrades_ChangeStats()
    {
        Assert.AreEqual(0.2f, ProgressionRules.FireCooldown(0.2f, 0, 0f), 0.0001f);
        Assert.AreEqual(0.14f, ProgressionRules.FireCooldown(0.2f, 3, 0f), 0.0001f);
        Assert.GreaterOrEqual(ProgressionRules.FireCooldown(0.2f, 3, 5f), 0.2f * 0.4f - 0.0001f, "cadência tem limite");
        Assert.AreEqual(1.24f, ProgressionRules.SpeedMultiplier(3, 0f), 0.0001f);
    }

    [Test]
    public void Json_RoundTripAndSanitize()
    {
        var d = new ProgressData { coins = 77, livesLevel = 2, unlockedHard = 3 };
        d.AddShip(2);
        d.selectedShip = 2;
        var back = ProgressData.FromJson(d.ToJson());
        Assert.AreEqual(77, back.coins);
        Assert.AreEqual(2, back.livesLevel);
        Assert.AreEqual(3, back.GetUnlocked("Hard"));
        Assert.AreEqual(2, back.selectedShip);

        var hacked = ProgressData.FromJson("{\"coins\":-5,\"livesLevel\":99,\"selectedShip\":3,\"ownedShipsMask\":0}");
        Assert.AreEqual(0, hacked.coins);
        Assert.AreEqual(ProgressionRules.MaxLevel(UpgradeType.MaxLives), hacked.livesLevel);
        Assert.AreEqual(0, hacked.selectedShip, "nave não comprada volta para a padrão");
        Assert.IsTrue(hacked.OwnsShip(0));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("{quebrado")]
    public void FromJson_SurvivesBadInput(string json)
    {
        Assert.DoesNotThrow(() => ProgressData.FromJson(json));
        Assert.AreEqual(0, ProgressData.FromJson(json).coins);
    }
}
