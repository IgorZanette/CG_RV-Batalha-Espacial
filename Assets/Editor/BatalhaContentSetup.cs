using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using static BatalhaSetup;

// Segunda etapa do setup: arte da Kenney (Space Shooter Redux, CC0), fases da campanha,
// loja e as telas novas. Idempotente, como o BatalhaSetup.
// Menu: Batalha > Configurar fases, loja e arte
public static class BatalhaContentSetup
{
    const string ScenePath = "Assets/Scenes/Space-Battle.unity";
    const string KenneyDir = "Assets/Art/Kenney";
    const string StagesDir = "Assets/Resources/Stages";
    const string PrefabDir = "Assets/Prefabs";
    const string UIPrefabDir = "Assets/Prefabs/UI";

    static readonly List<string> log = new List<string>();

    [MenuItem("Batalha/Configurar fases, loja e arte")]
    public static void RunFromMenu() => Debug.Log("[BatalhaContentSetup]\n" + Run());

    public static string Run()
    {
        log.Clear();
        if (EditorApplication.isPlaying) return "Saia do Play Mode antes de rodar o setup.";

        ConfigureKenneyImports();
        var font = CreateKenneyFont();
        CreateStages();
        UpdatePrefabs();

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
        var canvas = Find(scene, "Canvas");

        SetupPlayer(scene, canvas);
        SetupBackground(scene);
        var banner = SetupStageBanner(canvas, font);
        var stageSelect = SetupStageSelect(scene, canvas);
        var shop = SetupShop(scene, canvas);
        SetupEndScreen(canvas);
        UpdateHowToPlay(canvas);
        UpdateHudFonts(canvas, font);
        WireManagers(scene, banner, stageSelect, shop);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        SavePanelPrefabs(canvas);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        log.Add("Cena salva.");
        return string.Join("\n", log);
    }

    // ------------------------------------------------------------------ importação

    static float PixelsPerUnit(string path)
    {
        string file = System.IO.Path.GetFileNameWithoutExtension(path);
        if (path.Contains("/Backgrounds/")) return 200f;
        if (file.StartsWith("ufo")) return 155f;
        if (file.StartsWith("playerShip")) return 165f;
        if (path.Contains("/Enemies/")) return 170f;
        if (file == "laserRed08") return 240f;
        if (path.Contains("/Lasers/")) return 180f;
        if (path.Contains("/Meteors/")) return 240f;
        if (file.StartsWith("pill")) return 70f;
        if (path.Contains("/PowerUps/")) return 85f;
        if (file == "shield1") return 140f;
        return 100f;
    }

    static void ConfigureKenneyImports()
    {
        int changed = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { KenneyDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png") || !(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
            float ppu = PixelsPerUnit(path);
            bool background = path.Contains("/Backgrounds/");
            var wrap = background ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (ti.textureType == TextureImporterType.Sprite && Mathf.Approximately(ti.spritePixelsPerUnit, ppu) && ti.wrapMode == wrap) continue;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = wrap;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = background ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
            changed++;
        }
        log.Add($"Sprites da Kenney configurados ({changed} alterados)");
    }

    static Sprite K(string relativePath)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{KenneyDir}/{relativePath}.png");
        if (sprite == null) throw new System.Exception("Sprite da Kenney não encontrado: " + relativePath);
        return sprite;
    }

    static Sprite[] Ks(params string[] paths)
    {
        var result = new Sprite[paths.Length];
        for (int i = 0; i < paths.Length; i++) result[i] = K(paths[i]);
        return result;
    }

    static AudioClip Sfx(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{KenneyDir}/Sounds/{name}.ogg");

    static TMP_FontAsset CreateKenneyFont()
    {
        string path = $"{KenneyDir}/Fonts/kenvector_future SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;

        var source = AssetDatabase.LoadAssetAtPath<Font>($"{KenneyDir}/Fonts/kenvector_future.ttf");
        var fa = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        fa.name = "kenvector_future SDF";
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = "kenvector_future Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = "kenvector_future Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        // Caracteres que a fonte não tiver caem na Liberation Sans
        fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        fa.HasCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789:!-+/%. ÇÃÕÁÉÍÓÚÂÊÔçãõáéíóúâêô", out uint[] missing, false, true);
        EditorUtility.SetDirty(fa);
        log.Add("Fonte TMP kenvector_future criada" + (missing != null && missing.Length > 0 ? $" (sem {missing.Length} caracteres; usa a Liberation Sans)" : ""));
        return fa;
    }

    // ------------------------------------------------------------------ fases

    static void CreateStages()
    {
        if (!AssetDatabase.IsValidFolder(StagesDir)) AssetDatabase.CreateFolder("Assets/Resources", "Stages");

        MakeStage("Stage1", s =>
        {
            s.displayName = "Fase 1";
            s.subtitle = "Cinturão de asteroides";
            s.enemySprites = Ks("Enemies/enemyGreen1", "Enemies/enemyGreen2", "Enemies/enemyGreen3", "Enemies/enemyGreen4", "Enemies/enemyGreen5");
            s.bossSprite = K("Ships/ufoGreen");
            s.background = K("Backgrounds/darkPurple");
            s.backgroundTint = Color.white;
            s.colorFilter = Color.white;
        });
        MakeStage("Stage2", s =>
        {
            s.displayName = "Fase 2";
            s.subtitle = "Nebulosa azul";
            s.extraKills = 2;
            s.enemySpeedMultiplier = 1.15f;
            s.spawnIntervalMultiplier = 0.85f;
            s.enemyFireIntervalMultiplier = 0.9f;
            s.asteroidSpeedMultiplier = 1.1f;
            s.bossHealthMultiplier = 1.35f;
            s.sineWeightBonus = 2f;
            s.coinMultiplier = 1.3f;
            s.enemySprites = Ks("Enemies/enemyBlue1", "Enemies/enemyBlue2", "Enemies/enemyBlue3", "Enemies/enemyBlue4", "Enemies/enemyBlue5");
            s.bossSprite = K("Ships/ufoBlue");
            s.background = K("Backgrounds/blue");
            s.backgroundTint = new Color(0.85f, 0.9f, 1f);
            s.colorFilter = new Color(0.9f, 0.96f, 1.05f);
        });
        MakeStage("Stage3", s =>
        {
            s.displayName = "Fase 3";
            s.subtitle = "Frota vermelha";
            s.extraKills = 4;
            s.enemySpeedMultiplier = 1.3f;
            s.spawnIntervalMultiplier = 0.7f;
            s.enemyFireIntervalMultiplier = 0.8f;
            s.asteroidSpeedMultiplier = 1.2f;
            s.bossHealthMultiplier = 1.7f;
            s.diveWeightBonus = 2f;
            s.coinMultiplier = 1.6f;
            s.enemySprites = Ks("Enemies/enemyRed1", "Enemies/enemyRed2", "Enemies/enemyRed3", "Enemies/enemyRed4", "Enemies/enemyRed5");
            s.bossSprite = K("Ships/ufoRed");
            s.background = K("Backgrounds/purple");
            s.backgroundTint = new Color(1f, 0.85f, 0.85f);
            s.colorFilter = new Color(1.05f, 0.92f, 0.92f);
        });
    }

    static void MakeStage(string name, System.Action<StageDefinition> init)
    {
        string path = $"{StagesDir}/{name}.asset";
        var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageDefinition>();
            AssetDatabase.CreateAsset(stage, path);
        }
        init(stage);
        EditorUtility.SetDirty(stage);
        if (isNew) log.Add("Fase criada: " + path);
    }

    // ------------------------------------------------------------------ prefabs

    static void UpdatePrefabs()
    {
        EditPrefab(PrefabDir + "/EnemyGO.prefab", go =>
        {
            if (go.TryGetComponent(out Animator anim)) anim.enabled = false; // a animação trocaria o sprite
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = K("Enemies/enemyGreen1");
            sr.flipY = false;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            go.GetComponent<BoxCollider2D>().size = (Vector2)sr.sprite.bounds.size * 0.7f;
            return true;
        });

        EditPrefab(PrefabDir + "/BossGO.prefab", go =>
        {
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = K("Ships/ufoGreen");
            go.GetComponent<BoxCollider2D>().size = (Vector2)sr.sprite.bounds.size * 0.8f;
            return true;
        });

        EditPrefab(PrefabDir + "/PlayerBulletGO.prefab", go =>
        {
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = K("Lasers/laserBlue01");
            go.GetComponent<BoxCollider2D>().size = sr.sprite.bounds.size;
            return true;
        });

        EditPrefab(PrefabDir + "/EnemyBulletGO.prefab", go =>
        {
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = K("Lasers/laserRed08");
            go.GetComponent<CircleCollider2D>().radius = sr.sprite.bounds.extents.x * 0.6f;
            return true;
        });

        EditPrefab(PrefabDir + "/AsteroidGO.prefab", go =>
        {
            var sr = go.GetComponent<SpriteRenderer>();
            var variants = Ks("Meteors/meteorBrown_big1", "Meteors/meteorBrown_big2", "Meteors/meteorBrown_big3", "Meteors/meteorBrown_big4");
            sr.sprite = variants[0];
            go.GetComponent<CircleCollider2D>().radius = 0.17f;
            var so = new SerializedObject(go.GetComponent<AsteroidControl>());
            SetArray(so.FindProperty("variants"), variants);
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        });

        EditPrefab(PrefabDir + "/PowerUpGO.prefab", go =>
        {
            var pu = go.GetComponent<PowerUp>();
            var so = new SerializedObject(pu);
            var icons = Ks("PowerUps/powerupBlue_shield", "PowerUps/powerupYellow_bolt", "PowerUps/pill_green");
            SetArray(so.FindProperty("icons"), icons);
            so.ApplyModifiedPropertiesWithoutUndo();
            var body = go.transform.Find("Body").GetComponent<SpriteRenderer>();
            body.sprite = icons[0];
            body.color = Color.white;
            return true;
        });

        // Explosões em partículas (as animações eram pixel art, destoavam da arte nova)
        MakeExplosion("EnemyExplosionGO", 32, 1f, new Color(1f, 0.85f, 0.35f), new Color(1f, 0.35f, 0.1f));
        MakeExplosion("PlayerExplosionGO", 40, 1.2f, new Color(0.6f, 0.9f, 1f), new Color(1f, 0.5f, 0.2f));
        MakeExplosion("AsteroidExplosionGO", 22, 0.9f, new Color(0.75f, 0.55f, 0.35f), new Color(0.45f, 0.35f, 0.3f));
    }

    static void MakeExplosion(string prefabName, int sparks, float size, Color a, Color b)
    {
        EditPrefab($"{PrefabDir}/{prefabName}.prefab", go =>
        {
            if (go.transform.Find("Sparks") != null) return false;
            if (go.TryGetComponent(out Animator anim)) anim.enabled = false;
            if (go.TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
            GetOrAdd<AutoDespawn>(go);

            var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            var softDot = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Generated/SoftDot.png");
            Burst(go.transform, "Fire", softDot, unlit, 10, new Vector2(0.35f, 0.6f) * size, new Vector2(0.5f, 2f) * size, new Vector2(0.25f, 0.45f), a, b, 9);
            Burst(go.transform, "Sparks", K("Effects/star1"), unlit, sparks, new Vector2(0.06f, 0.16f) * size, new Vector2(1.5f, 4.5f) * size, new Vector2(0.3f, 0.7f), a, b, 10);
            return true;
        });
    }

    static void Burst(Transform parent, string name, Sprite sprite, Material mat, int count, Vector2 sizeRange, Vector2 speedRange, Vector2 lifeRange, Color a, Color b, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.duration = 0.5f;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeRange.x, lifeRange.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedRange.x, speedRange.y);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count + 5;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.08f;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var colorLife = ps.colorOverLifetime;
        colorLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        colorLife.color = grad;

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        if (sheet.spriteCount == 0) sheet.AddSprite(sprite); else sheet.SetSprite(0, sprite);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = order;
    }

    // ------------------------------------------------------------------ cena: nave e fundo

    static void SetupPlayer(Scene scene, Transform canvas)
    {
        var player = Find(scene, "PlayerGO");
        if (player.TryGetComponent(out Animator anim)) anim.enabled = false;
        var sr = player.GetComponent<SpriteRenderer>();
        sr.sprite = K("Ships/playerShip1_blue");
        player.GetComponent<BoxCollider2D>().size = (Vector2)sr.sprite.bounds.size * 0.6f;
        player.Find("BulletPosition_01").localPosition = new Vector3(-0.17f, 0.2f, 0f);
        player.Find("BulletPosition_02").localPosition = new Vector3(0.17f, 0.2f, 0f);

        var shield = player.Find("Shield").GetComponent<SpriteRenderer>();
        shield.sprite = K("Effects/shield1");
        shield.color = new Color(0.75f, 0.9f, 1f, 0.9f);
        shield.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        var pc = player.GetComponent<PlayerControl>();
        var so = new SerializedObject(pc);
        SetArray(so.FindProperty("shipSprites"), Ks("Ships/playerShip1_blue", "Ships/playerShip2_green", "Ships/playerShip3_orange", "Ships/playerShip1_red"));
        SetArray(so.FindProperty("lifeIcons"), Ks("UI/playerLife1_blue", "UI/playerLife2_green", "UI/playerLife3_orange", "UI/playerLife1_red"));
        so.ApplyModifiedPropertiesWithoutUndo();

        // HUD de vidas: até 5 ícones (3 + 2 níveis da melhoria de vida)
        var bar = canvas.Find("HealthBarUI");
        var template = bar.Find("HealthDot1");
        for (int i = bar.childCount; i < ProgressionRules.MaxLives(ProgressionRules.MaxLevel(UpgradeType.MaxLives)); i++)
        {
            var dot = Object.Instantiate(template.gameObject, bar);
            dot.name = "HealthDot" + (i + 1);
        }
        for (int i = 0; i < bar.childCount; i++)
        {
            var rt = (RectTransform)bar.GetChild(i);
            rt.anchoredPosition = new Vector2(-150f + i * 62f, 0f);
            rt.sizeDelta = new Vector2(46f, 36f);
            var img = rt.GetComponent<Image>();
            img.sprite = K("UI/playerLife1_blue");
            img.preserveAspect = true;
            img.color = Color.white;
        }
        log.Add("Nave do jogador e HUD de vidas atualizados");
    }

    static void SetupBackground(Scene scene)
    {
        var bgRoot = Find(scene, "Background");
        var layer1 = bgRoot.Find("layer1");
        if (layer1.TryGetComponent(out Animator anim)) anim.enabled = false;
        var sr = layer1.GetComponent<SpriteRenderer>();
        sr.sprite = K("Backgrounds/darkPurple");
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        // Mudar o drawMode no Editor converte a escala; fixa de novo a escala usada pela profundidade
        layer1.localScale = new Vector3(21f, 21f, 1f);
        sr.size = new Vector2(8f, 8f);
        var parallax = GetOrAdd<ParallaxBackground>(layer1.gameObject);
        var pso = new SerializedObject(parallax);
        pso.FindProperty("moveSpeed").floatValue = -0.012f;
        pso.FindProperty("depthScale").floatValue = layer1.localScale.y;
        pso.ApplyModifiedPropertiesWithoutUndo();

        // Planetas e camadas em pixel art destoam dos sprites vetoriais da Kenney
        foreach (var name in new[] { "CelestialBody", "layer4" })
        {
            var t = bgRoot.Find(name);
            if (t != null) t.gameObject.SetActive(false);
        }

        var visuals = GetOrAdd<StageVisuals>(bgRoot.gameObject);
        SetRef(visuals, "background", sr);
        var killIcon = Find(scene, "Canvas/EnemyCountUI/EnemyImageUI", false);
        if (killIcon != null)
        {
            var img = killIcon.GetComponent<Image>();
            img.sprite = K("Enemies/enemyGreen1");
            img.preserveAspect = true;
            ((RectTransform)killIcon).sizeDelta = new Vector2(56f, 56f);
            SetRef(visuals, "killCounterIcon", img);
        }

        // Detritos de primeiro plano: silhuetas dos meteoros novos
        var debris = Find(scene, "Atmosphere/ForegroundDebris", false);
        if (debris != null)
        {
            var sheet = debris.GetComponent<ParticleSystem>().textureSheetAnimation;
            if (sheet.spriteCount > 0) sheet.SetSprite(0, K("Meteors/meteorBrown_big3"));
        }
        log.Add("Fundo da Kenney aplicado (planetas em pixel art desativados)");
    }

    // ------------------------------------------------------------------ UI

    static StageBanner SetupStageBanner(Transform canvas, TMP_FontAsset font)
    {
        var t = canvas.Find("StageBannerUI");
        if (t == null)
        {
            var rt = NewUI("StageBannerUI", canvas);
            rt.anchoredPosition = new Vector2(0f, 180f);
            rt.sizeDelta = new Vector2(1200f, 220f);
            var text = CreateText(rt, "Text", "FASE 1", 84f, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.35f));
            text.font = font;
            Stretch(text.rectTransform, Vector2.zero, Vector2.zero);
            var banner = rt.gameObject.AddComponent<StageBanner>();
            SetRef(banner, "text", text);
            t = rt;
            log.Add("Faixa de nome da fase criada");
        }
        return t.GetComponent<StageBanner>();
    }

    static Button TextButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        var rt = NewUI(name, parent);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.85f, 0.4f);
        colors.selectedColor = new Color(1f, 0.85f, 0.4f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        btn.colors = colors;
        var label = CreateText(rt, "Caption", caption, fontSize, TextAlignmentOptions.Center, Color.white);
        label.fontStyle = FontStyles.Bold;
        Stretch(label.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
        return btn;
    }

    static readonly Color PanelButtonColor = new Color(0.16f, 0.08f, 0.35f, 0.92f);
    static readonly Color Gold = new Color(1f, 0.84f, 0.29f);

    static RectTransform NewPanel(Transform canvas, string name, string title, out Button close)
    {
        var settingsPanel = canvas.Find("SettingsMenuUI");
        var rt = NewUI(name, canvas);
        rt.sizeDelta = new Vector2(600f, 900f);
        rt.gameObject.AddComponent<Image>().sprite = settingsPanel.GetComponent<Image>().sprite;
        var titleText = CreateText(rt, "Title", title, 52f, TextAlignmentOptions.Center, Gold);
        titleText.fontStyle = FontStyles.Bold;
        titleText.rectTransform.anchoredPosition = new Vector2(0f, 372f);
        titleText.rectTransform.sizeDelta = new Vector2(500f, 70f);

        var closeSource = settingsPanel.Find("ExitButtonUI").GetComponent<Button>();
        close = CreateImageButton(rt, "CloseButtonUI", closeSource.image.sprite, new Vector2(206f, -359f), new Vector2(90f, 90f));
        CopyButtonLook(closeSource, close);
        return rt;
    }

    static StageSelectUI SetupStageSelect(Scene scene, Transform canvas)
    {
        var existing = canvas.Find("StageSelectMenuUI");
        if (existing != null) { existing.gameObject.SetActive(false); return existing.GetComponent<StageSelectUI>(); }

        var rt = NewPanel(canvas, "StageSelectMenuUI", "FASES", out var close);
        var difficulty = CreateText(rt, "Difficulty", "Dificuldade: Normal", 26f, TextAlignmentOptions.Center, Color.white);
        difficulty.rectTransform.anchoredPosition = new Vector2(0f, 318f);
        difficulty.rectTransform.sizeDelta = new Vector2(500f, 36f);
        var coins = CreateText(rt, "Coins", "Moedas: 0", 28f, TextAlignmentOptions.Center, Gold);
        coins.fontStyle = FontStyles.Bold;
        coins.rectTransform.anchoredPosition = new Vector2(0f, 280f);
        coins.rectTransform.sizeDelta = new Vector2(500f, 36f);

        var buttons = new Button[3];
        var labels = new TMP_Text[3];
        var previews = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var b = TextButton(rt, $"Stage{i + 1}Button", "", new Vector2(0f, 165f - i * 150f), new Vector2(480f, 130f), 30f, PanelButtonColor);
            var caption = b.transform.Find("Caption").GetComponent<TextMeshProUGUI>();
            caption.alignment = TextAlignmentOptions.Left;
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.rectTransform.offsetMin = new Vector2(140f, 6f);
            var preview = NewUI("Preview", b.transform);
            preview.anchorMin = preview.anchorMax = new Vector2(0f, 0.5f);
            preview.anchoredPosition = new Vector2(72f, 0f);
            preview.sizeDelta = new Vector2(96f, 90f);
            var img = preview.gameObject.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            buttons[i] = b;
            labels[i] = caption;
            previews[i] = img;
        }

        var shop = TextButton(rt, "ShopButton", "LOJA", new Vector2(-40f, -290f), new Vector2(300f, 76f), 34f, new Color(0.55f, 0.38f, 0.05f, 0.95f));

        var ui = rt.gameObject.AddComponent<StageSelectUI>();
        var so = new SerializedObject(ui);
        SetArray(so.FindProperty("stageButtons"), buttons);
        SetArray(so.FindProperty("stageLabels"), labels);
        SetArray(so.FindProperty("stagePreviews"), previews);
        so.FindProperty("coinsText").objectReferenceValue = coins;
        so.FindProperty("difficultyText").objectReferenceValue = difficulty;
        so.FindProperty("shopButton").objectReferenceValue = shop;
        so.FindProperty("backButton").objectReferenceValue = close;
        so.ApplyModifiedPropertiesWithoutUndo();

        rt.gameObject.SetActive(false);
        log.Add("Painel de seleção de fase criado");
        return ui;
    }

    static ShopUI SetupShop(Scene scene, Transform canvas)
    {
        var existing = canvas.Find("ShopMenuUI");
        if (existing != null) { existing.gameObject.SetActive(false); return existing.GetComponent<ShopUI>(); }

        var rt = NewPanel(canvas, "ShopMenuUI", "LOJA", out var close);
        var coins = CreateText(rt, "Coins", "Moedas: 0", 30f, TextAlignmentOptions.Center, Gold);
        coins.fontStyle = FontStyles.Bold;
        coins.rectTransform.anchoredPosition = new Vector2(0f, 312f);
        coins.rectTransform.sizeDelta = new Vector2(500f, 40f);

        var upgradesHeader = CreateText(rt, "UpgradesHeader", "MELHORIAS", 28f, TextAlignmentOptions.Center, new Color(0.7f, 0.85f, 1f));
        upgradesHeader.rectTransform.anchoredPosition = new Vector2(0f, 260f);
        upgradesHeader.rectTransform.sizeDelta = new Vector2(500f, 36f);

        var so = new SerializedObject(rt.gameObject.AddComponent<ShopUI>());
        var types = new[] { UpgradeType.MaxLives, UpgradeType.FireRate, UpgradeType.Speed };
        var upgrades = so.FindProperty("upgrades");
        upgrades.arraySize = types.Length;
        for (int i = 0; i < types.Length; i++)
        {
            float y = 190f - i * 95f;
            var label = CreateText(rt, $"Upgrade{i}Label", "", 26f, TextAlignmentOptions.Left, Color.white);
            label.rectTransform.anchoredPosition = new Vector2(-70f, y);
            label.rectTransform.sizeDelta = new Vector2(340f, 80f);
            var buy = TextButton(rt, $"Upgrade{i}Buy", "100", new Vector2(185f, y), new Vector2(130f, 64f), 28f, new Color(0.55f, 0.38f, 0.05f, 0.95f));
            var el = upgrades.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("type").enumValueIndex = (int)types[i];
            el.FindPropertyRelative("label").objectReferenceValue = label;
            el.FindPropertyRelative("buyButton").objectReferenceValue = buy;
            el.FindPropertyRelative("buyLabel").objectReferenceValue = buy.transform.Find("Caption").GetComponent<TMP_Text>();
        }

        var shipsHeader = CreateText(rt, "ShipsHeader", "NAVES", 28f, TextAlignmentOptions.Center, new Color(0.7f, 0.85f, 1f));
        shipsHeader.rectTransform.anchoredPosition = new Vector2(0f, -70f);
        shipsHeader.rectTransform.sizeDelta = new Vector2(500f, 36f);

        var shipSprites = Ks("Ships/playerShip1_blue", "Ships/playerShip2_green", "Ships/playerShip3_orange", "Ships/playerShip1_red");
        var ships = so.FindProperty("ships");
        ships.arraySize = shipSprites.Length;
        for (int i = 0; i < shipSprites.Length; i++)
        {
            float x = -186f + i * 124f;
            var imgRt = NewUI($"Ship{i}Image", rt);
            imgRt.anchoredPosition = new Vector2(x, -135f);
            imgRt.sizeDelta = new Vector2(84f, 64f);
            var img = imgRt.gameObject.AddComponent<Image>();
            img.sprite = shipSprites[i];
            img.preserveAspect = true;
            img.raycastTarget = false;
            var label = CreateText(rt, $"Ship{i}Label", "", 19f, TextAlignmentOptions.Center, Color.white);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.rectTransform.anchoredPosition = new Vector2(x, -200f);
            label.rectTransform.sizeDelta = new Vector2(122f, 60f);
            var btn = TextButton(rt, $"Ship{i}Button", "Usar", new Vector2(x, -258f), new Vector2(112f, 50f), 22f, PanelButtonColor);
            var el = ships.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("image").objectReferenceValue = img;
            el.FindPropertyRelative("label").objectReferenceValue = label;
            el.FindPropertyRelative("button").objectReferenceValue = btn;
            el.FindPropertyRelative("buttonLabel").objectReferenceValue = btn.transform.Find("Caption").GetComponent<TMP_Text>();
        }
        SetArray(so.FindProperty("shipSprites"), shipSprites);
        so.FindProperty("coinsText").objectReferenceValue = coins;
        so.FindProperty("backButton").objectReferenceValue = close;

        var audio = rt.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.clip = Sfx("sfx_twoTone");
        var mixerGroup = FindSfxGroup(canvas);
        if (mixerGroup != null) audio.outputAudioMixerGroup = mixerGroup;
        so.FindProperty("buySound").objectReferenceValue = audio;
        so.ApplyModifiedPropertiesWithoutUndo();

        rt.gameObject.SetActive(false);
        log.Add("Painel da loja criado");
        return rt.GetComponent<ShopUI>();
    }

    // Usa o mesmo grupo de mixer dos efeitos já existentes (para o volume de efeitos valer na loja).
    static UnityEngine.Audio.AudioMixerGroup FindSfxGroup(Transform canvas)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/EnemyExplosionGO.prefab");
        var source = prefab != null ? prefab.GetComponent<AudioSource>() : null;
        return source != null ? source.outputAudioMixerGroup : null;
    }

    static void SetupEndScreen(Transform canvas)
    {
        var end = canvas.Find("EndScreenUI");
        if (end == null || end.Find("NextStageButtonUI") != null) return;
        var playSource = canvas.Find("PauseMenuUI/PlayButtonUI").GetComponent<Button>();
        var next = CreateImageButton(end, "NextStageButtonUI", playSource.image.sprite, new Vector2(170f, -205f), new Vector2(110f, 110f));
        CopyButtonLook(playSource, next);
        var label = CreateText(next.transform, "Caption", "Próxima fase", 24f, TextAlignmentOptions.Center, Color.white);
        label.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        label.rectTransform.sizeDelta = new Vector2(220f, 34f);
        next.gameObject.SetActive(false);
        SetRef(end.GetComponent<EndScreenUI>(), "nextStageButton", next);

        // Mais linhas no resumo (fase, moedas, fase liberada)
        var stats = end.Find("Stats") as RectTransform;
        if (stats != null)
        {
            stats.anchoredPosition = new Vector2(0f, 112f);
            stats.sizeDelta = new Vector2(560f, 280f);
            stats.GetComponent<TMP_Text>().fontSize = 30f;
        }
        log.Add("Botão 'Próxima fase' adicionado à tela de fim de partida");
    }

    static void UpdateHowToPlay(Transform canvas)
    {
        var body = canvas.Find("HowToPlayMenuUI/Body");
        if (body == null) return;
        var normal = DifficultyManager.Get(DifficultyManager.Difficulty.Normal);
        var hard = DifficultyManager.Get(DifficultyManager.Difficulty.Hard);
        body.GetComponent<TMP_Text>().text =
            "<b><color=#FFD84D>OBJETIVO</color></b>\n" +
            $"Abata {normal.killsToWin} naves ({hard.killsToWin} no Hard; mais nas fases seguintes), derrote o chefe e entre no portal antes de o tempo acabar.\n\n" +
            "<b><color=#FFD84D>CAMPANHA</color></b>\n" +
            "3 fases. Vencer uma libera a próxima. Cada partida dá moedas para a loja: vida máxima, cadência, motor e naves novas.\n\n" +
            "<b><color=#FFD84D>CONTROLES</color></b>\n" +
            "Mover: WASD, setas ou analógico\n" +
            "Atirar (segure): Espaço, clique, A ou RT\n" +
            "Turbo: Shift ou LT     Pausar: Esc ou Start\n\n" +
            "<b><color=#FFD84D>POWER-UPS</color></b>\n" +
            "<color=#59BFFF>Escudo</color>   <color=#FFBF40>Raio: tiro triplo</color>   <color=#66FF80>Pílula: vida</color>\n\n" +
            "Bater em naves e asteroides tira vida e não conta abate.";
        body.GetComponent<TMP_Text>().fontSize = 23f;
    }

    static void UpdateHudFonts(Transform canvas, TMP_FontAsset font)
    {
        // Só o timer: na pontuação a fonte larga invadia o rótulo "SCORE" da moldura
        var score = canvas.Find("ScoreImageUI/TextScoreUI");
        if (score != null) score.GetComponent<TMP_Text>().font = TMP_Settings.defaultFontAsset;
        foreach (var path in new[] { "TimerUI/TimerText" })
        {
            var t = canvas.Find(path);
            if (t == null) continue;
            var text = t.GetComponent<TMP_Text>();
            text.font = font;
        }
    }

    static void WireManagers(Scene scene, StageBanner banner, StageSelectUI stageSelect, ShopUI shop)
    {
        var gmGo = Find(scene, "GameManagerGO").gameObject;
        var gm = gmGo.GetComponent<GameManager>();
        SetRef(gm, "stageVisuals", Find(scene, "Background").GetComponent<StageVisuals>());
        SetRef(gm, "stageBanner", banner);
        var ui = gmGo.GetComponent<UIManager>();
        SetRef(ui, "stageSelectMenu", stageSelect.gameObject);
        SetRef(ui, "shopMenu", shop.gameObject);
        log.Add("GameManager e UIManager ligados às fases, loja e faixa");
    }

    static void SavePanelPrefabs(Transform canvas)
    {
        foreach (var name in new[] { "StageSelectMenuUI", "ShopMenuUI" })
        {
            var t = canvas.Find(name);
            if (t == null || PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) continue;
            PrefabUtility.SaveAsPrefabAssetAndConnect(t.gameObject, $"{UIPrefabDir}/{name}.prefab", InteractionMode.AutomatedAction);
            log.Add($"Prefab de UI: {UIPrefabDir}/{name}.prefab");
        }
        foreach (var name in new[] { "EndScreenUI", "HowToPlayMenuUI" })
        {
            var t = canvas.Find(name);
            if (t != null && PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && PrefabUtility.HasPrefabInstanceAnyOverrides(t.gameObject, false))
            {
                PrefabUtility.ApplyPrefabInstance(t.gameObject, InteractionMode.AutomatedAction);
                log.Add("Prefab de UI atualizado: " + name);
            }
        }
    }
}
