using UnityEngine;

// Preferências de acessibilidade salvas entre sessões.
public static class AccessibilitySettings
{
    const string ShakeKey = "Access_ScreenShake";
    const string FlashKey = "Access_ReduceFlashing";

    public static bool ScreenShake
    {
        get => PlayerPrefs.GetInt(ShakeKey, 1) == 1;
        set { PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Desliga o piscar intenso (timer crítico, flash branco, nave piscando).
    public static bool ReduceFlashing
    {
        get => PlayerPrefs.GetInt(FlashKey, 0) == 1;
        set { PlayerPrefs.SetInt(FlashKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
