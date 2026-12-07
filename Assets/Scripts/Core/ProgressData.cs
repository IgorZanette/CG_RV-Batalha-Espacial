using System;
using UnityEngine;

public enum UpgradeType { MaxLives, FireRate, Speed }

// Progresso salvo entre partidas: moedas, fases liberadas, melhorias e naves.
[Serializable]
public class ProgressData
{
    public int version = 1;
    public int coins;
    public int totalCoinsEarned;
    public int unlockedNormal = 1;   // quantas fases estão liberadas (mínimo 1)
    public int unlockedHard = 1;
    public int livesLevel;
    public int fireRateLevel;
    public int speedLevel;
    public int ownedShipsMask = 1;   // bit i = nave i comprada (a nave 0 já vem liberada)
    public int selectedShip;

    public int GetLevel(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.MaxLives: return livesLevel;
            case UpgradeType.FireRate: return fireRateLevel;
            default: return speedLevel;
        }
    }

    public void SetLevel(UpgradeType type, int level)
    {
        switch (type)
        {
            case UpgradeType.MaxLives: livesLevel = level; break;
            case UpgradeType.FireRate: fireRateLevel = level; break;
            default: speedLevel = level; break;
        }
    }

    public bool IsHard(string rankingKey) => rankingKey == "Hard";

    public int GetUnlocked(string rankingKey) => Mathf.Max(1, IsHard(rankingKey) ? unlockedHard : unlockedNormal);

    public void SetUnlocked(string rankingKey, int count)
    {
        if (IsHard(rankingKey)) unlockedHard = Mathf.Max(1, count);
        else unlockedNormal = Mathf.Max(1, count);
    }

    public bool OwnsShip(int index) => index >= 0 && index < 31 && (ownedShipsMask & (1 << index)) != 0;

    public void AddShip(int index)
    {
        if (index >= 0 && index < 31) ownedShipsMask |= 1 << index;
    }

    public string ToJson() => JsonUtility.ToJson(this);

    public static ProgressData FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new ProgressData();
        try
        {
            var d = JsonUtility.FromJson<ProgressData>(json) ?? new ProgressData();
            d.Sanitize();
            return d;
        }
        catch (ArgumentException)
        {
            return new ProgressData(); // save corrompido: recomeça em vez de travar o menu
        }
    }

    // Garante valores válidos mesmo com um save editado à mão ou de versão antiga.
    public void Sanitize()
    {
        coins = Mathf.Max(0, coins);
        totalCoinsEarned = Mathf.Max(coins, totalCoinsEarned);
        unlockedNormal = Mathf.Max(1, unlockedNormal);
        unlockedHard = Mathf.Max(1, unlockedHard);
        foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType)))
            SetLevel(t, Mathf.Clamp(GetLevel(t), 0, ProgressionRules.MaxLevel(t)));
        ownedShipsMask |= 1;
        if (!OwnsShip(selectedShip) || selectedShip >= ProgressionRules.Ships.Length) selectedShip = 0;
    }
}
