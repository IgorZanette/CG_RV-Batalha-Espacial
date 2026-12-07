using UnityEngine;

// Tremor curto de câmera ao levar dano. Pode ser desligado nas configurações (acessibilidade).
public class CameraShake : MonoBehaviour
{
    static CameraShake instance;

    Vector3 basePosition;
    float timeLeft;
    float duration;
    float magnitude;

    void Awake()
    {
        instance = this;
        basePosition = transform.localPosition;
    }

    public static void Shake(float duration, float magnitude)
    {
        if (instance == null || !AccessibilitySettings.ScreenShake) return;
        instance.duration = duration;
        instance.timeLeft = Mathf.Max(instance.timeLeft, duration);
        instance.magnitude = Mathf.Max(instance.magnitude, magnitude);
    }

    void LateUpdate()
    {
        if (timeLeft <= 0f) return;
        if (TimeScaleController.IsPaused) return;

        timeLeft -= Time.unscaledDeltaTime; // continua durante o hit-stop
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            magnitude = 0f;
            transform.localPosition = basePosition;
            return;
        }
        float strength = magnitude * (timeLeft / Mathf.Max(0.01f, duration));
        transform.localPosition = basePosition + (Vector3)(Random.insideUnitCircle * strength);
    }

    // Permite reposicionar a câmera (ex.: ferramenta de setup) sem o tremor desfazer.
    public void Rebase() => basePosition = transform.localPosition;
}
