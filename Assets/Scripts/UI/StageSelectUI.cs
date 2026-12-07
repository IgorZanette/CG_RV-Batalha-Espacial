using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Seleção de fase: mostra as fases da campanha, quais estão liberadas na dificuldade atual,
// as moedas e o acesso à loja.
public class StageSelectUI : MonoBehaviour
{
    [SerializeField] Button[] stageButtons;
    [SerializeField] TMP_Text[] stageLabels;
    [SerializeField] Image[] stagePreviews;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] TMP_Text difficultyText;
    [SerializeField] Button shopButton;
    [SerializeField] Button backButton;

    void Awake()
    {
        for (int i = 0; i < stageButtons.Length; i++)
        {
            int index = i;
            if (stageButtons[i] != null) stageButtons[i].onClick.AddListener(() => GameManager.Instance.PlayStage(index));
        }
        if (shopButton != null) shopButton.onClick.AddListener(() => GameManager.Instance.OpenShop());
        if (backButton != null) backButton.onClick.AddListener(() => GameManager.Instance.CloseStageSelect());
    }

    void OnEnable()
    {
        ProgressManager.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable() => ProgressManager.OnChanged -= Refresh;

    public void Refresh()
    {
        var difficulty = DifficultyManager.Get(DifficultyManager.CurrentDifficulty);
        var data = ProgressManager.Data;
        int unlocked = data.GetUnlocked(difficulty.rankingKey);
        var stages = StageManager.Stages;

        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool exists = i < stages.Count;
            if (stageButtons[i] != null) stageButtons[i].gameObject.SetActive(exists);
            if (!exists) continue;

            bool open = StageRules.IsUnlocked(i, unlocked);
            var stage = stages[i];
            if (stageButtons[i] != null) stageButtons[i].interactable = open;
            if (i < stageLabels.Length && stageLabels[i] != null)
                stageLabels[i].text = open
                    ? $"<size=120%>{stage.displayName}</size>\n<size=80%>{stage.subtitle}</size>"
                    : $"<size=120%>{stage.displayName}</size>\n<size=80%>Bloqueada: vença a fase anterior</size>";
            if (i < stagePreviews.Length && stagePreviews[i] != null)
            {
                var sprite = stage.enemySprites != null && stage.enemySprites.Length > 0 ? stage.enemySprites[0] : null;
                stagePreviews[i].sprite = sprite;
                stagePreviews[i].enabled = sprite != null;
                stagePreviews[i].color = open ? Color.white : new Color(0f, 0f, 0f, 0.6f);
            }
        }

        if (coinsText != null) coinsText.text = $"Moedas: {data.coins}";
        if (difficultyText != null) difficultyText.text = $"Dificuldade: {difficulty.displayName}";

        // Foco no último nível liberado, para jogar só com teclado ou controle
        int focus = Mathf.Clamp(unlocked - 1, 0, Mathf.Max(0, stages.Count - 1));
        if (focus < stageButtons.Length && stageButtons[focus] != null && stageButtons[focus].gameObject.activeInHierarchy)
            stageButtons[focus].Select();
    }
}
