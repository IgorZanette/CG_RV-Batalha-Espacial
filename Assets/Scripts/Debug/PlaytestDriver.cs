#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

// Roteiro de teste de fumaça da partida inteira, só no Editor (não entra na build).
// Uso: em Play Mode, adicione este componente a qualquer objeto; o resultado vai para o log
// e para o arquivo indicado em outputPath.
public class PlaytestDriver : MonoBehaviour
{
    public string outputPath = "Temp/playtest.log";

    readonly List<string> lines = new List<string>();
    int failures;

    void Start() => StartCoroutine(Run());

    void Check(bool ok, string what)
    {
        if (!ok) failures++;
        string line = (ok ? "[OK]   " : "[FAIL] ") + what;
        lines.Add(line);
        Debug.Log("[PLAYTEST] " + line);
    }

    static T Field<T>(object target, string name)
    {
        var f = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        if (f == null && target.GetType().BaseType != null)
            f = target.GetType().BaseType.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        return (T)f.GetValue(target);
    }

    static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).SetValue(target, value);
    }

    IEnumerator Run()
    {
        var gm = GameManager.Instance;
        var session = GameSession.Instance;
        var player = FindFirstObjectByType<PlayerControl>(FindObjectsInactive.Include);
        var enemyPrefab = Field<GameObject>(FindFirstObjectByType<EnemySpawner>(), "prefab");
        var asteroidPrefab = Field<GameObject>(FindFirstObjectByType<AsteroidSpawner>(), "prefab");
        var bulletPrefab = player.PlayerBulletGO;
        var enemyBulletPrefab = enemyPrefab.GetComponentInChildren<EnemyGun>().EnemyBulletGO;
        var powerUpPrefab = Field<GameObject>(FindFirstObjectByType<PowerUpDropper>(), "powerUpPrefab");
        var debugSettings = Resources.Load<DifficultySettings>("Difficulty/Debug");

        gm.pauseOnFocusLoss = false;
        SetField(gm, "debugDifficultyOverride", debugSettings);

        // Bloqueia o teclado/controle durante o teste para o jogador não interferir
        var actions = UnityEngine.InputSystem.InputSystem.actions;
        if (actions != null) actions.Disable();

        // Progresso limpo durante o teste (o do jogador é restaurado no fim)
        string savedProgress = PlayerPrefs.GetString("Progress_v1", "");
        ProgressManager.ResetAll();
        Check(ProgressManager.Data.coins == 0 && ProgressManager.Data.GetUnlocked("Normal") == 1, "Progresso novo começa com 0 moedas e 1 fase");

        // ---------- início ----------
        gm.ReturnToMainMenu();
        yield return new WaitForSecondsRealtime(0.3f);
        gm.PlayStage(1);
        yield return null;
        Check(gm.State == GameManager.GameManagerState.Opening, "Fase 2 bloqueada não começa");
        gm.PlayStage(0);
        yield return new WaitForSeconds(0.3f);
        Check(gm.State == GameManager.GameManagerState.Gameplay, "Partida começa no estado Gameplay");
        Check(player.gameObject.activeSelf && player.Lives == player.MaxLives, "Nave ativa com vidas cheias (" + player.Lives + ")");
        Check(session.Score == 0 && session.Kills == 0, "Pontos e abates zerados");
        Check(gm.gameTimer.IsRunning && gm.gameTimer.Remaining < gm.gameTimer.Duration, "Timer regressivo rodando");
        Check(gm.gameTimer.timerText.text.StartsWith("02:") || gm.gameTimer.timerText.text == "03:00", "Timer em mm:ss: " + gm.gameTimer.timerText.text);
        // Para o spawn automático para o teste controlar o que aparece
        FindFirstObjectByType<SpawnDirector>().UnscheduleAll();
        Pools.DespawnAll();

        // ---------- B1: colisão com inimigo tira vida e não conta abate ----------
        player.transform.position = Vector3.zero;
        Pools.Spawn(enemyPrefab, player.transform.position, Quaternion.identity);
        yield return new WaitForSeconds(0.25f);
        Check(player.Lives == player.MaxLives - 1, "B1: colidir com inimigo tira 1 vida (vidas = " + player.Lives + ")");
        Check(session.Kills == 0 && session.Score == 0, "B1: colisão não conta abate nem pontos");

        // ---------- B2: invencibilidade ----------
        Check(player.IsInvulnerable, "B2: nave invencível logo após o dano");
        Pools.Spawn(enemyBulletPrefab, player.transform.position, Quaternion.identity).GetComponent<EnemyBullet>().Launch(Vector2.down, 0.01f);
        yield return new WaitForSeconds(0.2f);
        Check(player.Lives == player.MaxLives - 1, "B2: tiro durante a invencibilidade não tira vida");
        Pools.DespawnAll();
        yield return new WaitForSeconds(1.6f);
        Check(!player.IsInvulnerable, "B2: invencibilidade termina");

        // ---------- abate pelo tiro ----------
        var enemyPos = new Vector3(0f, 1.5f, 0f);
        var enemy = Pools.Spawn(enemyPrefab, enemyPos, Quaternion.identity);
        enemy.GetComponent<EnemyControl>().SetPattern(EnemyMovePattern.Straight);
        var shot = Pools.Spawn(bulletPrefab, enemy.transform.position, Quaternion.identity);
        shot.GetComponent<PlayerBullet>().Launch(Vector2.zero);
        yield return new WaitForSeconds(0.25f);
        Check(session.Kills == 1, "Tiro do jogador conta abate (abates = " + session.Kills + ")");
        Check(session.Score == debugSettings.enemyPoints, "Abate dá " + debugSettings.enemyPoints + " pontos (pontos = " + session.Score + ")");
        Check(!enemy.activeSelf, "Inimigo abatido volta ao pool");
        Check(!shot.activeSelf, "Tiro que acertou volta ao pool");

        // ---------- G5: asteroide grande aguenta tiros e se parte ----------
        int scoreBefore = session.Score;
        var asteroidGo = Pools.Spawn(asteroidPrefab, new Vector3(-2f, 1.5f, 0f), Quaternion.identity);
        var asteroid = asteroidGo.GetComponent<AsteroidControl>();
        asteroid.SetScale(3f);
        int hp = asteroid.Health;
        Check(hp == AsteroidRules.Health(3f) && hp > 1, "Asteroide 3x tem " + hp + " de vida");
        for (int i = 0; i < hp; i++)
        {
            var b = Pools.Spawn(bulletPrefab, asteroidGo.transform.position, Quaternion.identity);
            b.GetComponent<PlayerBullet>().Launch(Vector2.zero);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
        }
        yield return new WaitForSeconds(0.1f);
        Check(!asteroidGo.activeSelf || asteroid.Scale < 3f, "Asteroide destruído após " + hp + " tiros");
        Check(session.Score - scoreBefore == AsteroidRules.Points(3f, debugSettings.asteroidBasePoints), "Pontos proporcionais ao tamanho (+" + (session.Score - scoreBefore) + ")");
        int fragments = 0;
        foreach (var a in FindObjectsByType<AsteroidControl>(FindObjectsSortMode.None)) if (a.gameObject.activeSelf && a.Scale < 3f) fragments++;
        Check(fragments == 2, "Asteroide grande se parte em 2 (fragmentos = " + fragments + ")");
        Pools.DespawnAll();

        // ---------- G9: power-up ----------
        var pu = Pools.Spawn(powerUpPrefab, player.transform.position, Quaternion.identity);
        pu.GetComponent<PowerUp>().Setup(PowerUpType.TripleShot);
        yield return new WaitForSeconds(0.2f);
        Check(player.HasTripleShot, "Power-up de tiro triplo coletado");
        pu = Pools.Spawn(powerUpPrefab, player.transform.position, Quaternion.identity);
        pu.GetComponent<PowerUp>().Setup(PowerUpType.ExtraLife);
        yield return new WaitForSeconds(0.2f);
        Check(player.Lives == player.MaxLives, "Power-up de vida extra devolve a vida (vidas = " + player.Lives + ")");
        pu = Pools.Spawn(powerUpPrefab, player.transform.position, Quaternion.identity);
        pu.GetComponent<PowerUp>().Setup(PowerUpType.Shield);
        yield return new WaitForSeconds(0.2f);
        Check(player.HasShield, "Power-up de escudo coletado");
        Pools.Spawn(enemyPrefab, player.transform.position, Quaternion.identity);
        yield return new WaitForSeconds(0.25f);
        Check(player.Lives == player.MaxLives && !player.HasShield, "Escudo absorve uma colisão");
        Pools.DespawnAll();
        yield return new WaitForSeconds(0.6f);

        // ---------- pausa ----------
        gm.PauseGame();
        Check(Time.timeScale == 0f && gm.State == GameManager.GameManagerState.Pause, "Pausa congela o jogo");
        TimeScaleController.HitStop(0.05f);
        yield return new WaitForSecondsRealtime(0.1f);
        Check(Time.timeScale == 0f, "Hit-stop durante a pausa não despausa o jogo");
        gm.ResumeGame();
        Check(Time.timeScale == 1f && gm.State == GameManager.GameManagerState.Gameplay, "Despausar volta ao normal");

        // ---------- G10 + G3: chefe, portal trancado e vitória ----------
        var portalSpawner = FindFirstObjectByType<PortalSpawner>();
        portalSpawner.Schedule();
        // força o tempo mínimo do portal da dificuldade Debug
        SetField(portalSpawner, "elapsed", debugSettings.portalMaxTime + 0.1f);
        yield return null;
        yield return null;
        var boss = FindFirstObjectByType<BossControl>();
        Check(boss != null && boss.gameObject.activeSelf, "Chefe aparece antes do portal");
        if (boss != null)
        {
            int guard = 0;
            while (boss.gameObject.activeSelf && guard++ < 60)
            {
                var b = Pools.Spawn(bulletPrefab, boss.transform.position, Quaternion.identity);
                b.GetComponent<PlayerBullet>().Launch(Vector2.zero);
                yield return new WaitForSeconds(0.08f);
                // o chefe atira de volta: mantém a nave longe e invencível para o teste não morrer
                player.transform.position = new Vector3(0f, -2.8f, 0f);
            }
            Check(!boss.gameObject.activeSelf, "Chefe derrotado com tiros");
        }
        yield return null;
        var portal = FindFirstObjectByType<PortalControl>();
        Check(portal != null && portal.gameObject.activeSelf, "Portal aparece depois do chefe");
        int killsNow = session.Kills;
        Check(portal != null && portal.Unlocked == (killsNow >= session.KillsRequired), "Portal trancado/liberado conforme abates (" + killsNow + "/" + session.KillsRequired + ")");

        if (portal != null)
        {
            player.transform.position = portal.transform.position;
            yield return new WaitForSeconds(0.3f);
        }
        Check(gm.State == GameManager.GameManagerState.Victory, "Entrar no portal liberado dá vitória (estado = " + gm.State + ")");
        var end = FindFirstObjectByType<EndScreenUI>(FindObjectsInactive.Include);
        Check(end != null && end.gameObject.activeSelf, "Tela de fim de partida aparece");
        Check(ProgressManager.Data.coins > 0, "Vitória dá moedas (" + ProgressManager.Data.coins + ")");
        Check(ProgressManager.Data.GetUnlocked("Normal") == 1, "Vitória com dificuldade de debug não libera fase");
        Check(Pools.ActiveCount == 0, "Área de jogo limpa após a vitória (ativos = " + Pools.ActiveCount + ")");
        yield return new WaitForSeconds(5f);
        Check(gm.State == GameManager.GameManagerState.Victory, "Sem retorno automático ao menu (B7)");

        // ---------- portal trancado com Normal ----------
        SetField(gm, "debugDifficultyOverride", null);
        gm.ReplayGame();
        yield return new WaitForSeconds(0.2f);
        Check(gm.State == GameManager.GameManagerState.Gameplay && session.Kills == 0, "Jogar de novo reinicia a partida");
        FindFirstObjectByType<SpawnDirector>().UnscheduleAll();
        Pools.DespawnAll();
        portalSpawner.SpawnPortal();
        yield return null;
        portal = FindFirstObjectByType<PortalControl>();
        Check(portal != null && !portal.Unlocked, "Portal nasce trancado com 0 abates");
        player.transform.position = portal.transform.position;
        yield return new WaitForSeconds(0.3f);
        Check(gm.State == GameManager.GameManagerState.Gameplay, "Tocar no portal trancado não encerra a partida (G3)");

        // ---------- volta ao menu ----------
        gm.ReturnToMainMenu();
        yield return null;
        Check(gm.State == GameManager.GameManagerState.Opening && Pools.ActiveCount == 0 && !player.gameObject.activeSelf, "Volta ao menu limpa tudo");

        lines.Add(failures == 0 ? "RESULTADO: todos os testes passaram" : $"RESULTADO: {failures} falha(s)");
        Debug.Log("[PLAYTEST] " + lines[lines.Count - 1]);
        File.WriteAllLines(outputPath, lines);

        if (actions != null) actions.Enable();
        PlayerPrefs.SetString("Progress_v1", savedProgress);
        ProgressManager.Reload();
    }
}
#endif
