using UnityEngine;

// Liga e desliga os painéis conforme o estado do jogo.
public class UIManager : MonoBehaviour
{
    [Header("Menu principal")]
    [SerializeField] GameObject gameTitle;
    [SerializeField] GameObject playButton;
    [SerializeField] GameObject exitButton;
    [SerializeField] GameObject settingsButton;
    [SerializeField] GameObject rankingButton;
    [SerializeField] GameObject howToPlayButton;

    [Header("HUD")]
    [SerializeField] GameObject pauseButton;
    [SerializeField] GameObject healthBar;
    [SerializeField] GameObject enemyCountUI;
    [SerializeField] GameObject speedometerUI;
    [SerializeField] GameObject timerUI;

    [Header("Painéis")]
    [SerializeField] GameObject settingsMenu;
    [SerializeField] GameObject pauseMenu;
    [SerializeField] GameObject rankingMenu;
    [SerializeField] GameObject howToPlayMenu;
    [SerializeField] EndScreenUI endScreen;
    [SerializeField] GameObject stageSelectMenu;
    [SerializeField] GameObject shopMenu;

    public bool HasStageSelect => stageSelectMenu != null;

    [Header("Cabeçalhos de fim de partida (mundo)")]
    [SerializeField] GameObject gameOverGO;
    [SerializeField] GameObject youWinGO;

    public void ShowMainMenu()
    {
        SetMainMenu(true);
        SetHud(false);
        SetActive(pauseMenu, false);
        SetActive(settingsMenu, false);
        SetActive(rankingMenu, false);
        SetActive(howToPlayMenu, false);
        SetActive(stageSelectMenu, false);
        SetActive(shopMenu, false);
        HideEndScreen();
    }

    public void ShowGameplay()
    {
        SetMainMenu(false);
        SetHud(true);
        SetActive(pauseMenu, false);
        SetActive(settingsMenu, false);
        SetActive(rankingMenu, false);
        SetActive(howToPlayMenu, false);
        SetActive(stageSelectMenu, false);
        SetActive(shopMenu, false);
        HideEndScreen();
    }

    public void ShowPause(bool paused)
    {
        SetActive(pauseMenu, paused);
        SetActive(pauseButton, !paused);
    }

    public void ShowEndScreen(MatchSummary summary)
    {
        SetHud(false);
        SetActive(pauseMenu, false);
        bool victory = summary.result == MatchResult.Victory;
        SetActive(youWinGO, victory);
        SetActive(gameOverGO, !victory);
        if (endScreen != null) endScreen.Show(summary);
    }

    public void HideEndScreen()
    {
        SetActive(youWinGO, false);
        SetActive(gameOverGO, false);
        if (endScreen != null) endScreen.Hide();
    }

    public void OpenSettings() => SetActive(settingsMenu, true);
    public void CloseSettings() => SetActive(settingsMenu, false);
    public void OpenRanking() => SetActive(rankingMenu, true);
    public void CloseRanking() => SetActive(rankingMenu, false);
    public void OpenHowToPlay() => SetActive(howToPlayMenu, true);
    public void CloseHowToPlay() => SetActive(howToPlayMenu, false);
    public void OpenStageSelect() => SetActive(stageSelectMenu, true);
    public void CloseStageSelect() => SetActive(stageSelectMenu, false);
    public void OpenShop() => SetActive(shopMenu, true);
    public void CloseShop() => SetActive(shopMenu, false);

    // Fecha o painel de cima (ESC). Devolve true se fechou algo.
    public bool CloseTopPanel()
    {
        if (IsActive(shopMenu)) { CloseShop(); return true; }
        if (IsActive(stageSelectMenu)) { CloseStageSelect(); return true; }
        if (IsActive(howToPlayMenu)) { CloseHowToPlay(); return true; }
        if (IsActive(settingsMenu)) { CloseSettings(); return true; }
        if (IsActive(rankingMenu)) { CloseRanking(); return true; }
        return false;
    }

    void SetMainMenu(bool on)
    {
        SetActive(gameTitle, on);
        SetActive(playButton, on);
        SetActive(exitButton, on);
        SetActive(settingsButton, on);
        SetActive(rankingButton, on);
        SetActive(howToPlayButton, on);
    }

    void SetHud(bool on)
    {
        SetActive(pauseButton, on);
        SetActive(healthBar, on);
        SetActive(enemyCountUI, on);
        SetActive(speedometerUI, on);
        SetActive(timerUI, on);
    }

    static bool IsActive(GameObject go) => go != null && go.activeSelf;

    static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
