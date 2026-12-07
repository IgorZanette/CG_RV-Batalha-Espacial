using UnityEngine;
using UnityEngine.Audio;

// Máquina de estados da partida. Painéis ficam no UIManager, pontos no GameSession,
// spawners no SpawnDirector e o Time.timeScale no TimeScaleController.
public class GameManager : MonoBehaviour
{
    public enum GameManagerState { Opening, Gameplay, GameOver, Pause, Victory }

    public static GameManager Instance { get; private set; }

    [Header("Sistemas")]
    [SerializeField] UIManager ui;
    [SerializeField] GameSession session;
    [SerializeField] SpawnDirector spawns;
    [SerializeField] PlayerControl player;
    public GameTimer gameTimer;
    public RankingManager rankingManager;
    [SerializeField] AudioMixer audioMixer;

    [Header("Opções")]
    [Tooltip("Pausa sozinho quando a janela perde o foco")]
    public bool pauseOnFocusLoss = true;

    [Header("Debug (só no Editor e em development builds)")]
    [Tooltip("Ex.: Debug.asset com 1 abate exigido, para testar a vitória rápido")]
    [SerializeField] DifficultySettings debugDifficultyOverride;

    GameManagerState state = GameManagerState.Opening;
    public GameManagerState State => state;

    void Awake()
    {
        Instance = this;
        DifficultyManager.LoadSaved();
    }

    void OnEnable()
    {
        GameEvents.OnPlayerDied += HandlePlayerDied;
        GameEvents.OnTimeUp += HandleTimeUp;
        GameEvents.OnPortalEntered += HandlePortalEntered;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        GameEvents.OnTimeUp -= HandleTimeUp;
        GameEvents.OnPortalEntered -= HandlePortalEntered;
    }

    void Start()
    {
        TimeScaleController.ResetAll();
        SoundSettings.ApplySaved(audioMixer);
        EnterOpening();
    }

    void Update()
    {
        if (!GameInput.PausePressed) return;

        if (ui.CloseTopPanel()) return; // ESC fecha Configurações, Ranking e Como jogar
        if (state == GameManagerState.Gameplay) PauseGame();
        else if (state == GameManagerState.Pause) ResumeGame();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && pauseOnFocusLoss && state == GameManagerState.Gameplay) PauseGame();
    }

    // ---------- Transições ----------

    void EnterOpening()
    {
        state = GameManagerState.Opening;
        ui.ShowMainMenu();
    }

    void StartMatch()
    {
        ResetMatch();

        var settings = ApplyDifficulty();
        state = GameManagerState.Gameplay;
        ui.ShowGameplay();
        player.Init();
        session.ResetSession(settings);
        spawns.ScheduleAll();
        gameTimer.StartTimer(settings.matchDuration);
        GameEvents.MatchStarted();
    }

    // Um único reset para toda partida nova e para a volta ao menu.
    void ResetMatch()
    {
        CancelInvoke();
        TimeScaleController.ResetAll();
        spawns.ClearPlayfield();
        gameTimer.ResetTimer();
        player.gameObject.SetActive(false);
    }

    void EndMatch(MatchResult result)
    {
        if (state != GameManagerState.Gameplay) return; // evita fim duplo (ex.: morte e tempo no mesmo frame)

        state = result == MatchResult.Victory ? GameManagerState.Victory : GameManagerState.GameOver;
        float elapsed = gameTimer.Elapsed;
        float remaining = gameTimer.Remaining;
        var settings = DifficultyManager.Current;

        int timeBonus = 0;
        if (result == MatchResult.Victory)
        {
            timeBonus = ScoreRules.TimeBonus(remaining, settings.timeBonusPerSecond);
            session.AddScore(timeBonus);
        }

        gameTimer.StopTimer();
        spawns.ClearPlayfield();
        player.gameObject.SetActive(false);

        var summary = new MatchSummary
        {
            result = result,
            score = session.Score,
            kills = session.Kills,
            killsRequired = session.KillsRequired,
            elapsed = elapsed,
            timeBonus = timeBonus,
            difficulty = settings,
            isHighScore = rankingManager != null && rankingManager.Qualifies(settings.rankingKey, session.Score)
        };
        ui.ShowEndScreen(summary);
        GameEvents.MatchEnded(result);
    }

    DifficultySettings ApplyDifficulty()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DifficultyManager.Override = debugDifficultyOverride;
#else
        DifficultyManager.Override = null;
#endif
        return DifficultyManager.Current;
    }

    void HandlePlayerDied() => EndMatch(MatchResult.GameOver);
    void HandleTimeUp() => EndMatch(MatchResult.GameOver);

    void HandlePortalEntered()
    {
        if (session.PortalUnlocked) EndMatch(MatchResult.Victory);
    }

    // ---------- Chamados pelos botões da UI ----------

    public void StartGamePlay() => StartMatch();

    public void ReplayGame() => StartMatch();

    public void ReturnToMainMenu()
    {
        ResetMatch();
        EnterOpening();
    }

    public void PauseGame()
    {
        if (state != GameManagerState.Gameplay) return;
        state = GameManagerState.Pause;
        TimeScaleController.SetPaused(true);
        ui.ShowPause(true);
    }

    public void ResumeGame()
    {
        if (state != GameManagerState.Pause) return;
        state = GameManagerState.Gameplay;
        TimeScaleController.SetPaused(false);
        ui.ShowPause(false);
    }

    public void ExitGame()
    {
        Debug.Log("Fechando o jogo...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void OpenSettingsMenu() => ui.OpenSettings();
    public void CloseSettingsMenu() => ui.CloseSettings();
    public void OpenRankingMenu() => ui.OpenRanking();
    public void CloseRankingMenu() => ui.CloseRanking();
    public void OpenHowToPlay() => ui.OpenHowToPlay();
    public void CloseHowToPlay() => ui.CloseHowToPlay();

    // Mantidos por compatibilidade; os botões chamam DifficultySelector.
    public void SetNormalDifficulty() => DifficultyManager.Select(DifficultyManager.Difficulty.Normal);
    public void SetHardDifficulty() => DifficultyManager.Select(DifficultyManager.Difficulty.Hard);

    public void SetGameManagerState(GameManagerState newState)
    {
        switch (newState)
        {
            case GameManagerState.Opening: ReturnToMainMenu(); break;
            case GameManagerState.Gameplay: if (state == GameManagerState.Pause) ResumeGame(); else StartMatch(); break;
            case GameManagerState.Pause: PauseGame(); break;
            case GameManagerState.GameOver: EndMatch(MatchResult.GameOver); break;
            case GameManagerState.Victory: EndMatch(MatchResult.Victory); break;
        }
    }
}

public struct MatchSummary
{
    public MatchResult result;
    public int score;
    public int kills;
    public int killsRequired;
    public float elapsed;
    public int timeBonus;
    public DifficultySettings difficulty;
    public bool isHighScore;
}
