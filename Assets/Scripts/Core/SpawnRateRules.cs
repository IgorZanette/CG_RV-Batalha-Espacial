using UnityEngine;

// Progressão do intervalo de spawn: a cada etapa o intervalo máximo diminui
// até um mínimo. Nunca compara float com == (bug B4 do plano).
public static class SpawnRateRules
{
    const float Epsilon = 0.0001f;

    public static float NextInterval(float current, float min, float amount)
    {
        return Mathf.Max(min, current - amount);
    }

    public static bool ReachedMinimum(float current, float min)
    {
        return current <= min + Epsilon;
    }

    // Intervalo máximo após "elapsed" segundos de partida (primeira redução em "step" segundos).
    public static float IntervalAt(float initial, float min, float amount, float step, float elapsed)
    {
        if (step <= 0f) return Mathf.Max(min, initial);
        int steps = Mathf.FloorToInt(elapsed / step);
        return Mathf.Max(min, initial - steps * amount);
    }

    // Atraso até o próximo spawn. roll: número aleatório em [0, 1].
    public static float NextDelay(float maxInterval, float min, float roll)
    {
        if (maxInterval <= min) return min;
        return Mathf.Lerp(min, maxInterval, Mathf.Clamp01(roll));
    }
}
