using TMPro;
using UnityEngine;

// Timer regressivo (mm:ss). Fica vermelho no último minuto e pisca nos últimos 30 s.
public class GameTimer : MonoBehaviour
{
    public TMP_Text timerText;
    public GameObject timerUI;

    [SerializeField] float warningRemaining = 60f;
    [SerializeField] float criticalRemaining = 30f;
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color warningColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] float blinkInterval = 0.5f;

    float duration = 180f;
    float elapsedTime;
    bool isRunning;
    float blinkTimer;

    public float Duration => duration;
    public float Elapsed => elapsedTime;
    public float Remaining => Mathf.Max(0f, duration - elapsedTime);
    public float Progress => duration > 0f ? Mathf.Clamp01(elapsedTime / duration) : 0f;
    public bool IsRunning => isRunning;

    void Update()
    {
        if (!isRunning) return;

        elapsedTime += Time.deltaTime;
        UpdateDisplay();

        if (elapsedTime >= duration)
        {
            isRunning = false;
            GameEvents.TimeUp();
        }
    }

    void UpdateDisplay()
    {
        if (timerText == null) return;
        timerText.text = TimerFormat.Countdown(Remaining);

        float remaining = Remaining;
        if (remaining <= criticalRemaining && !AccessibilitySettings.ReduceFlashing)
        {
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                timerText.color = timerText.color == warningColor ? normalColor : warningColor;
            }
        }
        else
        {
            timerText.color = remaining <= warningRemaining ? warningColor : normalColor;
        }
    }

    public void StartTimer(float matchDuration)
    {
        duration = Mathf.Max(1f, matchDuration);
        elapsedTime = 0f;
        blinkTimer = 0f;
        isRunning = true;
        if (timerUI != null) timerUI.SetActive(true);
        if (timerText != null) timerText.color = normalColor;
        UpdateDisplay();
    }

    public void StopTimer()
    {
        isRunning = false;
        if (timerUI != null) timerUI.SetActive(false);
    }

    public void ResetTimer()
    {
        isRunning = false;
        elapsedTime = 0f;
        blinkTimer = 0f;
        if (timerText != null)
        {
            timerText.color = normalColor;
            timerText.text = TimerFormat.Countdown(duration);
        }
        if (timerUI != null) timerUI.SetActive(false);
    }

    public float GetTime() => elapsedTime;
}
