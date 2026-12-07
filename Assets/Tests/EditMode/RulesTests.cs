using NUnit.Framework;
using UnityEngine;

public class PortalSpawnRulesTests
{
    [TestCase(0, 0.05f)]
    [TestCase(499, 0.05f)]
    [TestCase(500, 0.10f)]
    [TestCase(1250, 0.20f)]
    [TestCase(2000, 0.40f)]
    [TestCase(99999, 0.40f)]
    public void SpawnChance_FollowsScoreBands(int score, float expected)
    {
        Assert.That(PortalSpawnRules.SpawnChance(score), Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void SpawnChance_JumpsFrom30To40PercentAt2000_Intentional()
    {
        Assert.That(PortalSpawnRules.SpawnChance(1999), Is.EqualTo(0.30f).Within(0.001f));
        Assert.That(PortalSpawnRules.SpawnChance(2000), Is.EqualTo(0.40f).Within(0.001f));
    }

    [Test]
    public void ShouldSpawn_NeverBeforeMinTime()
    {
        Assert.IsFalse(PortalSpawnRules.ShouldSpawn(59.9f, 60f, 120f, 5000, 0f));
    }

    [Test]
    public void ShouldSpawn_AlwaysAfterMaxTime()
    {
        Assert.IsTrue(PortalSpawnRules.ShouldSpawn(120f, 60f, 120f, 0, 1f));
    }

    [Test]
    public void ShouldSpawn_UsesRollBetweenLimits()
    {
        Assert.IsTrue(PortalSpawnRules.ShouldSpawn(90f, 60f, 120f, 0, 0.04f));
        Assert.IsFalse(PortalSpawnRules.ShouldSpawn(90f, 60f, 120f, 0, 0.06f));
    }
}

public class SpawnRateRulesTests
{
    [Test]
    public void NextInterval_NeverGoesBelowMinimum()
    {
        Assert.AreEqual(1f, SpawnRateRules.NextInterval(1.5f, 1f, 1f));
        Assert.AreEqual(1f, SpawnRateRules.NextInterval(1f, 1f, 1f));
    }

    [Test]
    public void HardEnemies_2To1_ReachesMinimum()
    {
        float v = SpawnRateRules.NextInterval(2f, 1f, 1f);
        Assert.AreEqual(1f, v);
        Assert.IsTrue(SpawnRateRules.ReachedMinimum(v, 1f));
    }

    [Test]
    public void HardAsteroids_1_5To1_NeverZeroPointFive()
    {
        // Bug B4: com comparação == o intervalo passava de 1,5 para 0,5 e seguia caindo.
        float v = 1.5f;
        for (int i = 0; i < 10; i++) v = SpawnRateRules.NextInterval(v, 1f, 1f);
        Assert.AreEqual(1f, v);
    }

    [Test]
    public void ReachedMinimum_ToleratesFloatError()
    {
        Assert.IsTrue(SpawnRateRules.ReachedMinimum(1f + 0.00001f, 1f));
        Assert.IsFalse(SpawnRateRules.ReachedMinimum(1.1f, 1f));
    }

    [Test]
    public void IntervalAt_StepsDownOverTime()
    {
        Assert.AreEqual(5f, SpawnRateRules.IntervalAt(5f, 1f, 1f, 30f, 29f));
        Assert.AreEqual(4f, SpawnRateRules.IntervalAt(5f, 1f, 1f, 30f, 30f));
        Assert.AreEqual(1f, SpawnRateRules.IntervalAt(5f, 1f, 1f, 30f, 600f));
    }

    [Test]
    public void NextDelay_StaysInsideRange()
    {
        Assert.AreEqual(1f, SpawnRateRules.NextDelay(4f, 1f, 0f));
        Assert.AreEqual(4f, SpawnRateRules.NextDelay(4f, 1f, 1f));
        Assert.AreEqual(1f, SpawnRateRules.NextDelay(0.5f, 1f, 0.7f));
    }
}

public class TimerFormatTests
{
    [TestCase(180f, "03:00")]
    [TestCase(179.2f, "03:00")]
    [TestCase(61f, "01:01")]
    [TestCase(0.4f, "00:01")]
    [TestCase(0f, "00:00")]
    [TestCase(-5f, "00:00")]
    public void Countdown_RoundsUp(float seconds, string expected)
    {
        Assert.AreEqual(expected, TimerFormat.Countdown(seconds));
    }

    [TestCase(0f, "00:00")]
    [TestCase(59.9f, "00:59")]
    [TestCase(125f, "02:05")]
    public void Elapsed_RoundsDown(float seconds, string expected)
    {
        Assert.AreEqual(expected, TimerFormat.Elapsed(seconds));
    }
}

public class AsteroidRulesTests
{
    [TestCase(1f, 1)]
    [TestCase(2f, 2)]
    [TestCase(3f, 3)]
    [TestCase(4f, 3)]
    [TestCase(10f, 4)]
    [TestCase(0.2f, 1)]
    public void Health_GrowsWithScale(float scale, int expected)
    {
        Assert.AreEqual(expected, AsteroidRules.Health(scale));
    }

    [Test]
    public void Points_AreMultiplesOfFiveAndGrowWithScale()
    {
        int small = AsteroidRules.Points(1f, 25);
        int big = AsteroidRules.Points(3f, 25);
        Assert.AreEqual(25, small);
        Assert.AreEqual(75, big);
        Assert.AreEqual(0, AsteroidRules.Points(1.37f, 25) % 5);
    }

    [Test]
    public void Split_OnlyBigAsteroids_AndNeverBelowMinimum()
    {
        Assert.IsFalse(AsteroidRules.CanSplit(2.4f));
        Assert.IsTrue(AsteroidRules.CanSplit(2.5f));
        Assert.AreEqual(1.5f, AsteroidRules.SplitScale(3f));
        Assert.AreEqual(1f, AsteroidRules.SplitScale(1.2f));
    }
}

public class ScoreRulesTests
{
    [Test]
    public void TimeBonus_UsesWholeSeconds()
    {
        Assert.AreEqual(50, ScoreRules.TimeBonus(10.9f, 5));
        Assert.AreEqual(0, ScoreRules.TimeBonus(-3f, 5));
    }

    [Test]
    public void Format_PadsToSixDigits()
    {
        Assert.AreEqual("000345", ScoreRules.Format(345));
        Assert.AreEqual("000000", ScoreRules.Format(-1));
    }
}

public class RankingTableTests
{
    static RankingEntry E(int score, float time = 60f, string initials = "AAA") =>
        new RankingEntry { score = score, time = time, initials = initials, difficulty = "Normal" };

    [Test]
    public void Insert_KeepsDescendingOrderAndMaxEntries()
    {
        var t = new RankingTable();
        foreach (var s in new[] { 100, 400, 300, 200, 500 }) t.Insert(E(s));
        Assert.AreEqual(RankingTable.MaxEntries, t.entries.Count);
        CollectionAssert.AreEqual(new[] { 500, 400, 300, 200 }, t.entries.ConvertAll(e => e.score));
    }

    [Test]
    public void Insert_TieGoesToLowerTime()
    {
        var t = new RankingTable();
        t.Insert(E(300, 90f, "SLO"));
        int pos = t.Insert(E(300, 45f, "FST"));
        Assert.AreEqual(0, pos);
        Assert.AreEqual("FST", t.entries[0].initials);
    }

    [Test]
    public void Qualifies_RejectsZeroAndLowScoresWhenFull()
    {
        var t = new RankingTable();
        Assert.IsFalse(t.Qualifies(0));
        foreach (var s in new[] { 400, 300, 200, 100 }) t.Insert(E(s));
        Assert.IsFalse(t.Qualifies(100));
        Assert.IsTrue(t.Qualifies(101));
        Assert.AreEqual(-1, t.Insert(E(50)));
    }

    [Test]
    public void Json_RoundTrip()
    {
        var t = new RankingTable();
        t.Insert(E(1234, 77f, "IGZ"));
        var back = RankingTable.FromJson(t.ToJson());
        Assert.AreEqual(1, back.entries.Count);
        Assert.AreEqual(1234, back.entries[0].score);
        Assert.AreEqual("IGZ", back.entries[0].initials);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("{isso nao e json")]
    public void FromJson_SurvivesBadInput(string json)
    {
        Assert.DoesNotThrow(() => RankingTable.FromJson(json));
        Assert.AreEqual(0, RankingTable.FromJson(json).entries.Count);
    }

    [Test]
    public void FromLegacyCsv_MigratesOldFormat()
    {
        var t = RankingTable.FromLegacyCsv("1800,1325,abc,1200", "Normal");
        CollectionAssert.AreEqual(new[] { 1800, 1325, 1200 }, t.entries.ConvertAll(e => e.score));
        Assert.AreEqual("---", t.entries[0].initials);
    }

    [TestCase("igz", "IGZ")]
    [TestCase("a", "A--")]
    [TestCase("ab-c!d", "ABC")]
    [TestCase(null, "---")]
    public void SanitizeInitials(string raw, string expected)
    {
        Assert.AreEqual(expected, RankingTable.SanitizeInitials(raw));
    }
}

public class DifficultyAssetsTests
{
    [TestCase("Normal")]
    [TestCase("Hard")]
    public void DifficultyAsset_IsConsistent(string name)
    {
        var d = Resources.Load<DifficultySettings>("Difficulty/" + name);
        Assert.IsNotNull(d, "Asset Resources/Difficulty/" + name + " não encontrado");
        Assert.Greater(d.matchDuration, 0f);
        Assert.Greater(d.killsToWin, 0);
        Assert.GreaterOrEqual(d.enemySpawnInterval, d.minSpawnInterval);
        Assert.GreaterOrEqual(d.asteroidSpawnInterval, d.minSpawnInterval);
        Assert.Greater(d.minSpawnInterval, 0f);
        Assert.LessOrEqual(d.portalMinTime, d.portalMaxTime);
        Assert.Less(d.portalMaxTime, d.matchDuration, "O portal precisa aparecer antes do fim do tempo");
        Assert.Greater(d.straightWeight + d.sineWeight + d.diagonalWeight + d.diveWeight, 0f);
        Assert.IsFalse(string.IsNullOrEmpty(d.rankingKey));
    }

    [Test]
    public void Hard_IsHarderThanNormal()
    {
        var n = Resources.Load<DifficultySettings>("Difficulty/Normal");
        var h = Resources.Load<DifficultySettings>("Difficulty/Hard");
        Assert.GreaterOrEqual(h.killsToWin, n.killsToWin);
        Assert.LessOrEqual(h.enemySpawnInterval, n.enemySpawnInterval);
        Assert.LessOrEqual(h.asteroidSpawnInterval, n.asteroidSpawnInterval);
        Assert.AreNotEqual(n.rankingKey, h.rankingKey);
    }
}
