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
    [SerializeField] Button nextStageButton;
    [SerializeField] RankingManager rankingManager;

    MatchSummary summary;
    bool pendingRecord;

    const string LastInitialsKey = "LastInitials";

    void Awake()
    {
        if (replayButton != null) replayButton.onClick.AddListener(OnReplay);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
        if (nextStageButton != null) nextStageButton.onClick.AddListener(OnNextStage);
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
        string header = string.IsNullOrEmpty(s.stageName) ? "" : s.stageName;
        if (s.difficulty != null) header += (header.Length > 0 ? " - " : "") + s.difficulty.displayName;
        string text = header.Length > 0 ? $"<size=80%>{header}</size>\n" : "";
        text += $"Pontuação: {ScoreRules.Format(s.score)}\nAbates: {kills}   Tempo: {time}";
        if (s.timeBonus > 0) text += $"\nBônus de tempo: +{s.timeBonus}";
        text += $"\n<color=#FFD54A>Moedas: +{s.coinsEarned}</color>";
        if (s.unlockedNextStage) text += "\n<color=#7CFF9A>Nova fase liberada!</color>";
        if (statsText != null) statsText.text = text;

        if (nextStageButton != null)
        {
            nextStageButton.gameObject.SetActive(s.canPlayNextStage);
            // Dois botões centralizados, ou três quando há "Próxima fase"
            float spread = s.canPlayNextStage ? 170f : 95f;
            SetX(replayButton, -spread);
            SetX(menuButton, s.canPlayNextStage ? 0f : spread);
            SetX(nextStageButton, spread);
        }
        if (newRecordGroup != null) newRecordGroup.SetActive(pendingRecord);
        if (pendingRecord && initialsInput != null)
        {
            initialsInput.text = PlayerPrefs.GetString(LastInitialsKey, "");
            initialsInput.Select();
            initialsInput.ActivateInputField();
        }
        else if (s.canPlayNextStage && nextStageButton != null)
        {
            nextStageButton.Select();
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

    static void SetX(Button b, float x)
    {
        if (b == null) return;
        var rt = (RectTransform)b.transform;
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
    }

    void OnNextStage()
    {
        SubmitRecord();
        GameManager.Instance.PlayNextStage();
    }

    void OnMenu()
    {
        SubmitRecord();
        GameManager.Instance.ReturnToMainMenu();
    }
}
