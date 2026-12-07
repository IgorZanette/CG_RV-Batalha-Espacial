# 🚀 Batalha Espacial Cabulosa

[Versão em português](README.md)

Final project for the Computer Graphics and Virtual Reality course taught by Prof. Dr. Rafael Rieder. After it was handed in, it was extended with an improvement plan covering architecture, gameplay, visuals and the repository.

> The version handed in for the course is tagged [`v1.0-entrega`](../../tree/v1.0-entrega).

## 🎮 About

Batalha Espacial Cabulosa ("Awesome Space Battle") is a 2D shoot 'em up. You fly a ship through a field of asteroids and enemy ships. To win, you must shoot down a minimum number of enemies, beat the boss and reach the escape portal before time runs out.

![Gameplay](https://github.com/user-attachments/assets/1dbbdbaf-ccaa-48a1-841e-70b5fd519195)

- 🎬 [Demo video (course version)](https://drive.google.com/drive/u/1/folders/1T4GDDxmljB-Ao2YvaejdNopgUALjWgnl)
- 🕹️ Play in the browser: **itch.io link to be added**. CI produces the WebGL build; see [Build](#-build).

## ⚡ Controls

| Action | Keyboard / mouse | Gamepad |
| --- | --- | --- |
| Move | `W A S D` or arrow keys | Left stick / D-pad |
| Shoot (hold) | `Space` or left mouse button | `A` / `RT` |
| Boost | `Shift` | `LT` |
| Pause | `Esc` | `Start` |

## 🎯 Rules

- **Goal:** shoot down the minimum number of enemy ships (5 on Normal, 8 on Hard), defeat the boss and enter the portal.
- **Match length:** 3 minutes. The countdown turns red in the last minute and blinks in the last 30 seconds.
- **Lives:** you have 3. Colliding with an enemy or asteroid, or being shot, costs 1 life and makes you invulnerable for 1.5 seconds.
- **Boss:** appears between 1 and 2 minutes into the match, or earlier if your score is high. The portal spawns once the boss is defeated.
- **Portal:**
  - It stays **locked** until you reach the kill requirement, showing your progress (e.g. "3/5"). Touching a locked portal does not end the match.
  - Once it shows "ENTRE!" ("enter!"), flying into it wins the match.
- **Defeat:** you lose by running out of lives or running out of time.

### Scoring

| Target | Points |
| --- | --- |
| Enemy ship | 50 |
| Asteroid | 25 × size. Big asteroids take more hits and split in two. |
| Boss | 500 (Normal) / 800 (Hard) |
| Victory | Bonus for each second left: 5 on Normal, 8 on Hard |

Ramming an enemy does **not** count as a kill and gives no points.

### Power-ups

Destroyed enemies may drop:
- **Shield:** absorbs one hit.
- **Triple shot:** lasts 8 seconds.
- **Extra life.**

### Difficulty

Every tuning value lives in `Assets/Resources/Difficulty/*.asset`, using the `DifficultySettings` ScriptableObject, so you can change them without touching code.

| | Normal | Hard |
| --- | --- | --- |
| Kills to unlock the portal | 5 | 8 |
| Enemy spawn interval | 5 s → 1 s | 2 s → 1 s |
| Asteroid spawn interval | 4 s → 1 s | 1.5 s → 1 s |
| Boss health | 12 | 20 |

### Leaderboard

There is a top 4 for each difficulty, with 3-letter initials, score and time. It is stored locally in PlayerPrefs as JSON. Leaderboards saved by the older version are migrated automatically.

### Accessibility

The **Settings** menu has:
- Music and SFX volume.
- An option to turn off screen shake.
- A reduced-flashing mode, where the ship turns translucent instead of blinking.

## 🛠️ Tech

- **Unity 6000.2.6f2** (Unity 6.2), URP 17.2 with the 2D Renderer
- Input System 1.14 (keyboard, mouse and gamepad)
- TextMeshPro (via uGUI 2.0)
- Unity Test Framework (EditMode tests)

### Project layout

```
Assets/
├── Scripts/
│   ├── Core/       Pure rules with no MonoBehaviours (asmdef BatalhaEspacial.Core)
│   ├── Systems/    GameManager state machine, GameSession, GameEvents, Pools, SpawnDirector, UIManager, input, time scale
│   ├── Gameplay/   Player, enemies, boss, asteroids, bullets, portal, power-ups, spawners
│   ├── UI/         HUD, leaderboard, end screen, settings
│   ├── Visual/     Camera shake, hit flash, parallax, per-area palette
│   └── Debug/      PlaytestDriver (Editor-only smoke test)
├── Editor/         BatalhaSetup (menu Batalha → Configurar cena e assets), ScreenshotTool
├── Tests/EditMode/ Tests for the Core rules and the difficulty assets
└── ...
```

### Architecture

- **Events:** `GameEvents` publishes kills, player death, boss defeat and similar game events. UI and systems subscribe to them instead of referencing each other.
- **Single owners:**
  - `GameSession` owns the score and the kill count.
  - `TimeScaleController` is the only code that writes `Time.timeScale`, so pause and hit-stop never conflict.
- **Pooling:** enemies, bullets, asteroids, power-ups and floating text all use `ObjectPool`. At the end of a match, everything is returned to its pool.
- **One owner per collision:** targets consume the bullet that hit them, and the player ship handles its own impacts. No contact is counted twice.
- **Visuals:**
  - A perspective camera with background layers at different depths, which gives real parallax.
  - Fog, 2D lights and particles.
  - Post-processing: bloom, vignette and color adjustments.
  - A color palette that shifts as the match timer runs down.

## 🧪 Tests

- **EditMode, 50 tests:** open `Window → General → Test Runner → EditMode → Run All`.
- **Match smoke test:**
  - In Play Mode, add the `PlaytestDriver` component to any GameObject.
  - It plays a scripted match and writes the results to `Temp/playtest.log`.

## 📦 Build

- **Local:** open `File → Build Profiles` and use the `Space-Battle` scene. WebGL builds require the *WebGL Build Support* module, installed from Unity Hub.
- **CI:** `.github/workflows/ci.yml` runs the EditMode tests and builds WebGL with [GameCI](https://game.ci).
  - It needs the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` repository secrets.

## 🎨 Credits and 👥 team

See the Portuguese [README](README.md#-créditos) for asset credits and team contributions.

## 📄 License

The code is released under the [MIT License](LICENSE). Third-party assets keep their own licenses.
