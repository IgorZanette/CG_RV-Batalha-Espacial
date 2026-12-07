# 🚀 Batalha Espacial Cabulosa

[English version](README.en.md)

Trabalho final da disciplina de Computação Gráfica e Realidade Virtual, ministrada pelo Prof. Dr. Rafael Rieder, ampliado depois da entrega com um plano de melhorias (arquitetura, gameplay, visual e repositório).

> A versão entregue na disciplina está marcada com a tag [`v1.0-entrega`](../../tree/v1.0-entrega).

## 🎮 Sobre o jogo

Batalha Espacial Cabulosa é um shoot 'em up 2D. Você pilota uma nave por um campo de asteroides e naves inimigas, precisa abater um número mínimo de inimigos, vencer o chefe e entrar no portal de escape antes que o tempo acabe.

![Gameplay](https://github.com/user-attachments/assets/1dbbdbaf-ccaa-48a1-841e-70b5fd519195)

- 🎬 [Vídeo demonstrativo (versão da entrega)](https://drive.google.com/drive/u/1/folders/1T4GDDxmljB-Ao2YvaejdNopgUALjWgnl)
- 🕹️ Jogar no navegador: **itch.io — link a definir** (a build WebGL é gerada pelo CI; veja [Build](#-build))

## ⚡ Controles

| Ação | Teclado / mouse | Controle |
| --- | --- | --- |
| Mover | `W A S D` ou setas | Analógico esquerdo / direcional |
| Atirar (segure) | `Espaço` ou botão esquerdo do mouse | `A` / `RT` |
| Boost | `Shift` | `LT` |
| Pausar | `Esc` | `Start` |

## 🎯 Regras

- **Objetivo:** abater o número mínimo de naves inimigas (5 no Normal, 8 no Hard, mais nas fases seguintes), derrotar o chefe e entrar no portal.
- **Partida:** 3 minutos. O timer é regressivo, fica vermelho no último minuto e pisca nos últimos 30 s.
- **Vidas:** 3 (até 5 com melhorias da loja). Colidir com inimigos ou asteroides, ou levar um tiro, tira 1 vida e deixa a nave invencível por 1,5 s.
- **Chefe:** aparece entre 1 e 2 minutos de partida (antes, se a pontuação for alta). O portal surge quando ele é derrotado.
- **Portal:** fica **trancado** (mostra "3/5") até você atingir o mínimo de abates. Tocar no portal trancado não encerra a partida. Depois de liberado ("ENTRE!"), entrar nele dá a vitória.
- **Derrota:** perder todas as vidas ou deixar o tempo acabar.

### Campanha

São 3 fases, escolhidas na tela **Fases** (botão Jogar). Vencer uma fase libera a próxima, com progresso separado para Normal e Hard. Cada fase tem a própria frota, chefe, fundo e paleta, e aplica modificadores por cima da dificuldade (`Assets/Resources/Stages/*.asset`, ScriptableObject `StageDefinition`):

| | Fase 1: Cinturão de asteroides | Fase 2: Nebulosa azul | Fase 3: Frota vermelha |
| --- | --- | --- | --- |
| Abates a mais | 0 | +2 | +4 |
| Velocidade dos inimigos | 100% | 115% | 130% |
| Intervalo de spawn | 100% | 85% | 70% |
| Vida do chefe | 100% | 135% | 170% |
| Moedas | ×1 | ×1,3 | ×1,6 |

### Moedas e loja

Toda partida dá moedas: 1 a cada 20 pontos, mais um bônus por vitória (30 + 20 por fase). Na **Loja** (pela tela Fases) elas compram melhorias permanentes e naves:

| Melhoria | Níveis | Efeito por nível | Preço |
| --- | --- | --- | --- |
| Vida máxima | 2 | +1 vida | 200, 400 |
| Cadência de tiro | 3 | -10% de tempo entre tiros | 100, 200, 300 |
| Motor | 3 | +8% de velocidade | 80, 160, 240 |

| Nave | Preço | Vantagem |
| --- | --- | --- |
| Falcão | inicial | equilibrada |
| Vespa | 250 | +12% de velocidade |
| Brasa | 400 | +12% de cadência |
| Guardiã | 600 | começa com escudo |

O progresso fica salvo em PlayerPrefs (JSON, chave `Progress_v1`).

### Pontuação

| Alvo | Pontos |
| --- | --- |
| Nave inimiga | 50 |
| Asteroide | 25 × tamanho (os grandes aguentam mais tiros e se partem em dois) |
| Chefe | 500 (Normal) / 800 (Hard) |
| Vitória | bônus por segundo restante (5 no Normal, 8 no Hard) |

Colidir com um inimigo **não** conta abate nem dá pontos.

### Power-ups

Inimigos abatidos podem soltar: **escudo** (absorve um impacto), **tiro triplo** (8 s) e **vida extra**.

### Dificuldades

Todos os parâmetros ficam em `Assets/Resources/Difficulty/*.asset` (ScriptableObject `DifficultySettings`), editáveis sem mexer no código.

| | Normal | Hard |
| --- | --- | --- |
| Abates para liberar o portal | 5 | 8 |
| Intervalo de inimigos | 5 s → 1 s | 2 s → 1 s |
| Intervalo de asteroides | 4 s → 1 s | 1,5 s → 1 s |
| Vida do chefe | 12 | 20 |

### Ranking

Top 4 por dificuldade, com iniciais de 3 letras, pontuação e tempo. Fica salvo localmente (PlayerPrefs, em JSON). Os rankings no formato antigo são migrados automaticamente.

### Acessibilidade

Em **Configurações**: volumes de música e efeitos, desligar o tremor de câmera e reduzir flashes (a nave fica translúcida em vez de piscar).

## 🛠️ Tecnologia

- **Unity 6000.2.6f2** (Unity 6.2), URP 17.2 com Renderer 2D
- Input System 1.14 (teclado, mouse e controle)
- TextMeshPro (via uGUI 2.0)
- Unity Test Framework (testes EditMode)

### Estrutura

```
Assets/
├── Scripts/
│   ├── Core/       Regras puras, sem MonoBehaviour (asmdef BatalhaEspacial.Core): spawn, portal,
│   │               timer, pontuação, asteroides, ranking, fases, progressão e loja
│   ├── Systems/    GameManager (máquina de estados), GameSession, GameEvents, Pools,
│   │               SpawnDirector, UIManager, GameInput, TimeScaleController, ScreenBounds,
│   │               StageManager, ProgressManager
│   ├── Gameplay/   Nave, inimigos, chefe, asteroides, tiros, portal, power-ups, spawners
│   ├── UI/         HUD, ranking, tela de fim de partida, configurações, seleção de fase, loja
│   ├── Visual/     Tremor de câmera, flash de dano, parallax, paleta por área
│   └── Debug/      PlaytestDriver (teste de fumaça da partida, só no Editor)
├── Editor/         BatalhaSetup e BatalhaContentSetup (menu Batalha), ScreenshotTool
├── Tests/EditMode/ Testes das regras do Core e dos assets de dificuldade
├── Resources/      Dificuldades, fases (Stages) e material de flash
├── Art/Kenney/     Sprites, fontes e sons do Space Shooter Redux (CC0)
├── Prefabs/        Nave, inimigos, chefe, asteroide, portal, power-up e painéis de UI
└── Scenes/         Space-Battle.unity
```

### Arquitetura

- **Eventos:** `GameEvents` publica abates, morte da nave, chefe derrotado e afins. HUD, pontuação e drops de power-up escutam, sem referências diretas entre si.
- **Estado único:** `GameSession` é o único dono de pontos e abates; `TimeScaleController` é o único que mexe em `Time.timeScale` (pausa e hit-stop não brigam).
- **Pooling:** inimigos, tiros, asteroides, power-ups e textos flutuantes usam `ObjectPool`. Ao fim da partida, `SpawnDirector.ClearPlayfield` devolve tudo ao pool.
- **Uma colisão, um responsável:** os alvos consomem o tiro que os acertou e a nave do jogador trata os próprios impactos. Assim nenhum contato é contado duas vezes.
- **Visual:** câmera em perspectiva com camadas de fundo em profundidade (parallax real), neblina, luzes 2D, partículas, pós-processamento (bloom, vinheta, ajuste de cor) e paleta que muda conforme o tempo de partida.

## 🧪 Testes

- **EditMode (67 testes):** `Window → General → Test Runner → EditMode → Run All`. Cobrem as regras do portal, do spawn (incluindo a correção do intervalo que caía para 0,5 s no Hard), do timer, dos asteroides, da pontuação, do ranking, das fases, das moedas e da loja, e validam os assets de dificuldade e de fase.
- **Teste de fumaça da partida:** em Play Mode, adicione o componente `PlaytestDriver` a qualquer objeto. Ele joga uma partida roteirizada (fase bloqueada, colisões, invencibilidade, power-ups, pausa, chefe, portal trancado e liberado, vitória, moedas, replay), com o teclado bloqueado e o progresso do jogador preservado, e grava o resultado em `Temp/playtest.log`.

## 📦 Build

- **Local:** `File → Build Profiles`, cena `Space-Battle`. Para WebGL é preciso instalar o módulo *WebGL Build Support* no Unity Hub.
- **CI:** `.github/workflows/ci.yml` roda os testes EditMode e gera a build WebGL com [GameCI](https://game.ci). Exige os secrets `UNITY_LICENSE`, `UNITY_EMAIL` e `UNITY_PASSWORD`.

## 🎨 Créditos

### Arte da Kenney

Naves, inimigos, chefes, tiros, meteoros, power-ups, escudo, fundos, a fonte Kenvector Future e o som da loja vêm do pacote **[Space Shooter Redux](https://kenney.nl/assets/space-shooter-redux)**, de Kenney Vleugels ([kenney.nl](https://www.kenney.nl)), licença **CC0** (domínio público; crédito opcional, mas feito aqui por gentileza). A cópia foi baixada da [página oficial no OpenGameArt](https://opengameart.org/content/space-shooter-redux) e o `License.txt` original está em `Assets/Art/Kenney/`.

### Demais assets

> ⚠️ As origens abaixo foram deduzidas pelos nomes dos arquivos e **precisam ser confirmadas** pela equipe antes de publicar o jogo.

| Asset | Origem provável | Licença |
| --- | --- | --- |
| `arcade-boss-funk-type-beat-378908.mp3`, `explosion-312361.mp3`, `sci-fi-portal-jump-04-416161.mp3` | Pixabay (a confirmar) | Pixabay Content License (a confirmar) |
| `mixkit-falling-hit-757.wav` | Mixkit (a confirmar) | Mixkit Free License (a confirmar) |
| `Laser_Shoot16.wav`, `Explosion2.wav` | gerados com bfxr/jsfxr (a confirmar) | — |
| `06. Level Complete.mp3`, `09. Game Over.mp3` | a confirmar | a confirmar |
| Sprites da UI (menu, botões, molduras, título), portal e planetas (desativados) | a confirmar | a confirmar |
| Fonte Liberation Sans (padrão do TextMeshPro) | Red Hat | SIL Open Font License 1.1 |
| Fonte Roboto Bold | Google | Apache 2.0 |

## 👥 Equipe

> Contribuições resumidas a partir do histórico do git. **Revisar** antes de publicar.

- **Marco A. Santolin:** base do jogo (nave, inimigos, explosões, asteroides, fundo com planetas), menu, sons e música, pausa, seleção de dificuldade, ranking, barra de vida, contador de abates e portal.
- **Igor Zanette:** menu principal e opções, timer, boost de velocidade, ajustes de HUD e o plano de melhorias pós-entrega (correção de bugs, arquitetura, gameplay, visual, testes e CI).
- **Marcos Paulo de Medeiros:** velocímetro.

## 📄 Licença

Código sob a licença [MIT](LICENSE). Os assets de terceiros mantêm as próprias licenças (veja [Créditos](#-créditos)).
