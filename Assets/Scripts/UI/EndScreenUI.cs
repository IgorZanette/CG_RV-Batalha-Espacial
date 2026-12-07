using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tela de fim de partida: resultado, pontos, abates, tempo, novo recorde (com iniciais)
// e botões "Jogar de novo" e "Menu". Substitui o retorno automático por Invoke.
public class EndScreenUI : MonoBehaviour
{
    [SerializeField] TMP_Text statsText;
    [SerializeField] GameObject newRecordGroup;
    [SerializeField] TMP_InputField initialsInput;
    [SerializeField] Button replayButton;
    [SerializeField] Button menuButton;
    [SerializeField] RankingManager rankingManager;

    MatchSummary summary;
    bool pendingRecord;

    const string LastInitialsKey = "LastInitials";

    void Awake()
    {
        if (replayButton != null) replayButton.onClick.AddListener(OnReplay);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
        if (initialsInput != null)
        {
            initialsInput.characterLimit = 3;
            initialsInput.onValidateInput += (text, index, c) =>
            {
                c = char.ToUpperInvariant(c);
                return (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ? c : '\0';
            };
            initialsInput.onSubmit.AddListener(_ => SubmitRecord());
        }
    }

    public void Show(MatchSummary s)
    {
        summary = s;
        pendingRecord = s.isHighScore;
        gameObject.SetActive(true);

        string time = TimerFormat.Elapsed(s.elapsed);
        string kills = s.kills >= s.killsRequired ? $"{s.kills}/{s.killsRequired} OK" : $"{s.kills}/{s.killsRequired}";
        string text = $"Pontuação: {ScoreRules.Format(s.score)}\nAbates: {kills}\nTempo: {time}";
        if (s.timeBonus > 0) text += $"\nBônus de tempo: +{s.timeBonus}";
        if (s.difficulty != null) text += $"\nDificuldade: {s.difficulty.displayName}";
        if (statsText != null) statsText.text = text;

        if (newRecordGroup != null) newRecordGroup.SetActive(pendingRecord);
        if (pendingRecord && initialsInput != null)
        {
            initialsInput.text = PlayerPrefs.GetString(LastInitialsKey, "");
            initialsInput.Select();
            initialsInput.ActivateInputField();
        }
        else if (replayButton != null)
        {
            replayButton.Select();
        }
    }

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // Salva o recorde com as iniciais digitadas (ou "---" se o jogador sair sem digitar).
    public void SubmitRecord()
    {
        if (!pendingRecord) return;
        pendingRecord = false;

        string initials = RankingTable.SanitizeInitials(initialsInput != null ? initialsInput.text : "");
        if (initials != "---") PlayerPrefs.SetString(LastInitialsKey, initials);

        if (rankingManager != null && summary.difficulty != null)
        {
            rankingManager.AddEntry(summary.difficulty.rankingKey, new RankingEntry
            {
                initials = initials,
                score = summary.score,
                time = summary.elapsed,
                difficulty = summary.difficulty.rankingKey,
                victory = summary.result == MatchResult.Victory
            });
        }
        if (newRecordGroup != null) newRecordGroup.SetActive(false);
        if (replayButton != null) replayButton.Select();
    }

    void OnReplay()
    {
        SubmitRecord();
        GameManager.Instance.ReplayGame();
    }

    void OnMenu()
    {
        SubmitRecord();
        GameManager.Instance.ReturnToMainMenu();
    }
}
