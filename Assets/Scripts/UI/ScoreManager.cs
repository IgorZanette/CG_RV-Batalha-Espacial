using TMPro;
using UnityEngine;

// Mostra a pontuação. Só escuta eventos: quem soma pontos é o GameSession.
public class ScoreManager : MonoBehaviour
{
    [SerializeField] TMP_Text scoreText;

    void Awake()
    {
        if (scoreText == null) scoreText = GetComponent<TMP_Text>();
    }

    void OnEnable() => GameEvents.OnScoreChanged += UpdateScoreText;
    void OnDisable() => GameEvents.OnScoreChanged -= UpdateScoreText;

    void UpdateScoreText(int score)
    {
        if (scoreText != null) scoreText.text = ScoreRules.Format(score);
    }
}
