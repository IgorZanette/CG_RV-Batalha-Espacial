using UnityEngine;

public static class TimerFormat
{
    // Tempo restante em mm:ss, arredondando para cima: 179,2 s -> "03:00", 0,4 s -> "00:01".
    public static string Countdown(float remainingSeconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds - 0.0001f));
        return $"{total / 60:00}:{total % 60:00}";
    }

    // Tempo decorrido em mm:ss, arredondando para baixo.
    public static string Elapsed(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }
}
