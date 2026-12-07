using UnityEngine;

// Único dono de Time.timeScale. A pausa e o hit-stop são estados independentes:
// pausar durante um hit-stop não é desfeito quando o hit-stop termina.
public static class TimeScaleController
{
    static bool paused;
    static float hitStopUntil; // em tempo real (unscaled)
    static TimeScaleRunner runner;

    public static bool IsPaused => paused;
    public static bool IsFrozen => paused || hitStopUntil > 0f;

    public static void SetPaused(bool value)
    {
        paused = value;
        Apply();
    }

    // Congela o jogo por alguns milissegundos ao acertar (sensação de impacto).
    public static void HitStop(float duration)
    {
        if (paused || duration <= 0f) return;
        EnsureRunner();
        hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + duration);
        Apply();
    }

    public static void ResetAll()
    {
        paused = false;
        hitStopUntil = 0f;
        Apply();
    }

    // Chamado a cada frame pelo TimeScaleRunner (Update roda mesmo com timeScale = 0).
    internal static void Tick()
    {
        if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil)
        {
            hitStopUntil = 0f;
            Apply();
        }
    }

    static void Apply() => Time.timeScale = (paused || hitStopUntil > 0f) ? 0f : 1f;

    static void EnsureRunner()
    {
        if (runner != null) return;
        var go = new GameObject("[TimeScaleController]") { hideFlags = HideFlags.HideInHierarchy };
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<TimeScaleRunner>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        paused = false;
        hitStopUntil = 0f;
        runner = null;
    }

}
