using System;
using UnityEngine;

// Carrega e salva o ProgressData em PlayerPrefs (JSON). Avisa a UI quando algo muda.
public static class ProgressManager
{
    const string Key = "Progress_v1";

    static ProgressData data;

    public static event Action OnChanged;

    public static ProgressData Data
    {
        get
        {
            if (data == null) data = ProgressData.FromJson(PlayerPrefs.GetString(Key, ""));
            return data;
        }
    }

    public static ProgressionRules.ShipInfo SelectedShip => ProgressionRules.Ships[Mathf.Clamp(Data.selectedShip, 0, ProgressionRules.Ships.Length - 1)];

    public static void Save()
    {
        PlayerPrefs.SetString(Key, Data.ToJson());
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    // Relê o save do PlayerPrefs (usado pelo PlaytestDriver para restaurar o progresso).
    public static void Reload()
    {
        data = null;
        OnChanged?.Invoke();
    }

    // Apaga todo o progresso.
    public static void ResetAll()
    {
        data = new ProgressData();
        Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        data = null;
        OnChanged = null;
    }
}
