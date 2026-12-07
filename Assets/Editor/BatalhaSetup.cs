using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ferramenta que aplica o plano de melhorias à cena e aos assets.
// É idempotente: pode ser executada de novo sem duplicar nada.
// Menu: Batalha > Configurar cena e assets
public static class BatalhaSetup
{
    const string ScenePath = "Assets/Scenes/Space-Battle.unity";
    const string GeneratedDir = "Assets/Art/Generated";
    const string ResourcesDir = "Assets/Resources";
    const string PrefabDir = "Assets/Prefabs";
    const string UIPrefabDir = "Assets/Prefabs/UI";
    const float CameraFov = 25f;
    const float OrthoHalfHeight = 3.2f; // tamanho ortográfico original: a área jogável continua igual

    static readonly List<string> log = new List<string>();

    [MenuItem("Batalha/Configurar cena e assets")]
    public static void RunFromMenu()
    {
        Debug.Log("[BatalhaSetup]\n" + Run());
    }

    public static string Run()
    {
        log.Clear();
        if (EditorApplication.isPlaying) { log.Add("Saia do Play Mode antes de rodar o setup."); return Report(); }

        EnsureFolders();
        var sprites = CreateGeneratedSprites();
        var flashMat = CreateFlashMaterial();
        CreateDifficultyAssets();

        var powerUpPrefab = CreatePowerUpPrefab(sprites);
        var bossPrefab = CreateBossPrefab(sprites, flashMat);
        UpgradeExistingPrefabs(flashMat);

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);

        ConvertLegacyTexts(scene);
        var canvas = Find(scene, "Canvas");
        ConfigureCanvasScaler(canvas);
        SetupGameplayObjects(scene, sprites, powerUpPrefab, bossPrefab);
        SetupHud(canvas);
        SetupSettings(canvas);
        SetupRanking(scene, canvas);
        var howTo = SetupHowToPlay(scene, canvas);
        var endScreen = SetupEndScreen(scene, canvas);
        SetupManagers(scene, canvas, howTo, endScreen);
        SetupVisuals(scene, sprites);
        SetupRendererSorting();
        ConfigureWebGL();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        SaveUIPrefabs(canvas);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        log.Add("Cena salva.");
        return Report();
    }

    static string Report() => string.Join("\n", log);

    // ------------------------------------------------------------------ assets

    static void EnsureFolders()
    {
        foreach (var dir in new[] { GeneratedDir, ResourcesDir + "/Difficulty", ResourcesDir + "/Materials", UIPrefabDir, "Assets/Settings" })
        {
            if (AssetDatabase.IsValidFolder(dir)) continue;
            var parts = dir.Split('/');
            string path = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = path + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(path, parts[i]);
                path = next;
            }
        }
    }

    public class GeneratedSprites
    {
        public Sprite whitePixel, softDot, ring, orb;
    }

    static GeneratedSprites CreateGeneratedSprites()
    {
        return new GeneratedSprites
        {
            // 8 px a 8 ppu = 1 unidade, pivô à esquerda (usado em barras que esvaziam para a esquerda)
            whitePixel = MakeSprite("WhitePixel", 8, 8f, new Vector2(0f, 0.5f), (x, y, s) => 1f),
            softDot = MakeSprite("SoftDot", 64, 64f, new Vector2(0.5f, 0.5f), (x, y, s) =>
            {
                float d = Radial(x, y, s);
                return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
            }),
            ring = MakeSprite("Ring", 128, 110f, new Vector2(0.5f, 0.5f), (x, y, s) =>
            {
                float d = Radial(x, y, s);
                float edge = Mathf.Abs(d - 0.86f);
                return Mathf.Clamp01(1f - edge / 0.08f) + Mathf.Clamp01(1f - d) * 0.15f;
            }),
            orb = MakeSprite("Orb", 64, 128f, new Vector2(0.5f, 0.5f), (x, y, s) =>
            {
                float d = Radial(x, y, s);
                return d > 1f ? 0f : Mathf.Clamp01((1f - d) * 6f) * (0.55f + 0.45f * (1f - d));
            }),
        };
    }

    static float Radial(int x, int y, int size)
    {
        float c = (size - 1) / 2f;
        return Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / (size / 2f);
    }

    // Gera um PNG branco com alfa calculado e importa como Sprite (a cor vem do SpriteRenderer).
    static Sprite MakeSprite(string name, int size, float ppu, Vector2 pivot, System.Func<int, int, int, float> alpha)
    {
        string path = $"{GeneratedDir}/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x, y, size))));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            log.Add("Sprite gerado: " + path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        bool changed = importer.textureType != TextureImporterType.Sprite
            || !Mathf.Approximately(importer.spritePixelsPerUnit, ppu)
            || settings.spriteAlignment != (int)SpriteAlignment.Custom
            || settings.spritePivot != pivot;
        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Material CreateFlashMaterial()
    {
        string path = ResourcesDir + "/Materials/SpriteFlash.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        var shader = Shader.Find("Batalha/SpriteFlash");
        if (shader == null) { log.Add("AVISO: shader Batalha/SpriteFlash não encontrado."); return null; }
        mat = new Material(shader) { name = "SpriteFlash" };
        AssetDatabase.CreateAsset(mat, path);
        log.Add("Material criado: " + path);
        return mat;
    }

    static void CreateDifficultyAssets()
    {
        MakeDifficulty("Normal", d =>
        {
            d.displayName = "Normal"; d.rankingKey = "Normal";
            d.matchDuration = 180f; d.killsToWin = 5;
            d.enemySpawnInterval = 5f; d.enemySpeed = 2f; d.enemyFirstShotDelay = 1f; d.enemyFireInterval = 2.5f; d.enemyBulletSpeed = 4f; d.enemyPoints = 50;
            d.straightWeight = 4f; d.sineWeight = 2f; d.diagonalWeight = 2f; d.diveWeight = 1f;
            d.asteroidSpawnInterval = 4f; d.asteroidSpeed = 2f; d.asteroidMaxScale = 4f; d.asteroidBasePoints = 25;
            d.minSpawnInterval = 1f; d.spawnRampStep = 30f; d.spawnRampAmount = 1f;
            d.portalMinTime = 60f; d.portalMaxTime = 120f;
            d.bossEnabled = true; d.bossHealth = 12; d.bossPoints = 500; d.bossFireInterval = 1.6f;
            d.powerUpDropChance = 0.15f; d.timeBonusPerSecond = 5;
        });
        MakeDifficulty("Hard", d =>
        {
            d.displayName = "Hard"; d.rankingKey = "Hard";
            d.matchDuration = 180f; d.killsToWin = 8;
            d.enemySpawnInterval = 2f; d.enemySpeed = 2.6f; d.enemyFirstShotDelay = 0.8f; d.enemyFireInterval = 1.6f; d.enemyBulletSpeed = 5f; d.enemyPoints = 50;
            d.straightWeight = 3f; d.sineWeight = 2f; d.diagonalWeight = 2f; d.diveWeight = 2f;
            d.asteroidSpawnInterval = 1.5f; d.asteroidSpeed = 2.5f; d.asteroidMaxScale = 4f; d.asteroidBasePoints = 25;
            d.minSpawnInterval = 1f; d.spawnRampStep = 30f; d.spawnRampAmount = 1f;
            d.portalMinTime = 60f; d.portalMaxTime = 120f;
            d.bossEnabled = true; d.bossHealth = 20; d.bossPoints = 800; d.bossFireInterval = 1.1f;
            d.powerUpDropChance = 0.1f; d.timeBonusPerSecond = 8;
        });
        MakeDifficulty("Debug", d =>
        {
            d.displayName = "Debug"; d.rankingKey = "Debug";
            d.matchDuration = 180f; d.killsToWin = 1;
            d.enemySpawnInterval = 1.5f; d.enemySpeed = 2f; d.enemyFirstShotDelay = 1f; d.enemyFireInterval = 2.5f; d.enemyBulletSpeed = 4f; d.enemyPoints = 50;
            d.asteroidSpawnInterval = 1.5f; d.asteroidSpeed = 2f; d.asteroidMaxScale = 4f;
            d.minSpawnInterval = 1f; d.spawnRampStep = 30f; d.spawnRampAmount = 1f;
            d.portalMinTime = 8f; d.portalMaxTime = 12f;
            d.bossEnabled = true; d.bossHealth = 3; d.bossPoints = 500; d.bossFireInterval = 2f;
            d.powerUpDropChance = 0.5f; d.timeBonusPerSecond = 5;
        });
    }

    static void MakeDifficulty(string name, System.Action<DifficultySettings> init)
    {
        string path = $"{ResourcesDir}/Difficulty/{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<DifficultySettings>(path) != null) return; // não sobrescreve ajustes manuais
        var d = ScriptableObject.CreateInstance<DifficultySettings>();
        init(d);
        AssetDatabase.CreateAsset(d, path);
        log.Add("Dificuldade criada: " + path);
    }

    // ------------------------------------------------------------------ prefabs

    static GameObject CreatePowerUpPrefab(GeneratedSprites sprites)
    {
        string path = PrefabDir + "/PowerUpGO.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        var root = new GameObject("PowerUpGO");
        var col = root.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.28f;

        var body = new GameObject("Body").AddComponent<SpriteRenderer>();
        body.transform.SetParent(root.transform, false);
        body.sprite = sprites.orb;
        body.sortingLayerName = "GamePlay";
        body.sortingOrder = 1;

        var label = new GameObject("Label").AddComponent<TextMeshPro>();
        label.transform.SetParent(root.transform, false);
        label.rectTransform.sizeDelta = new Vector2(1f, 1f);
        label.text = "E";
        label.fontSize = 3f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.08f, 0.05f, 0.2f);
        label.sortingLayerID = SortingLayer.NameToID("GamePlay");
        label.sortingOrder = 2;

        AddPointLight(root.transform, new Color(0.7f, 0.9f, 1f), 0.9f, 0.6f);

        var pu = root.AddComponent<PowerUp>();
        var so = new SerializedObject(pu);
        so.FindProperty("body").objectReferenceValue = body;
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        log.Add("Prefab criado: " + path);
        return prefab;
    }

    static GameObject CreateBossPrefab(GeneratedSprites sprites, Material flashMat)
    {
        string path = PrefabDir + "/BossGO.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/EnemyGO.prefab");
        var bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/EnemyBulletGO.prefab");
        var explosionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/EnemyExplosionGO.prefab");
        var enemySprite = enemyPrefab.GetComponent<SpriteRenderer>().sprite;

        var root = new GameObject("BossGO") { tag = "EnemyShipTag" };
        root.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = enemySprite;
        sr.color = new Color(1f, 0.72f, 0.72f);
        sr.sortingLayerName = "GamePlay";
        sr.sortingOrder = 1;
        var col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = enemySprite.bounds.size * 0.75f;

        // Barra de vida: o "pivot" fica na borda esquerda; escalar X esvazia para a esquerda
        const float barWidth = 0.6f;
        var barPos = new Vector3(-barWidth / 2f, 0.42f, 0f);
        var barBg = new GameObject("HealthBarBG").AddComponent<SpriteRenderer>();
        barBg.transform.SetParent(root.transform, false);
        barBg.transform.localPosition = barPos;
        barBg.transform.localScale = new Vector3(barWidth, 0.05f, 1f);
        barBg.sprite = sprites.whitePixel;
        barBg.color = new Color(0.1f, 0.05f, 0.1f, 0.85f);
        barBg.sortingLayerName = "Effects";
        barBg.sortingOrder = 5;

        var fillPivot = new GameObject("HealthBarFillPivot").transform;
        fillPivot.SetParent(root.transform, false);
        fillPivot.localPosition = barPos;
        var fill = new GameObject("HealthBarFill").AddComponent<SpriteRenderer>();
        fill.transform.SetParent(fillPivot, false);
        fill.transform.localScale = new Vector3(barWidth, 0.035f, 1f);
        fill.sprite = sprites.whitePixel;
        fill.color = new Color(1f, 0.3f, 0.3f);
        fill.sortingLayerName = "Effects";
        fill.sortingOrder = 6;

        AddPointLight(root.transform, new Color(1f, 0.3f, 0.25f), 1.1f, 0.9f);

        var flash = root.AddComponent<SpriteFlash>();
        SetRef(flash, "flashMaterial", flashMat);

        var boss = root.AddComponent<BossControl>();
        var so = new SerializedObject(boss);
        so.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
        so.FindProperty("explosionPrefab").objectReferenceValue = explosionPrefab;
        so.FindProperty("healthBarFill").objectReferenceValue = fillPivot;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        log.Add("Prefab criado: " + path);
        return prefab;
    }

    static void UpgradeExistingPrefabs(Material flashMat)
    {
        EditPrefab(PrefabDir + "/AsteroidGO.prefab", root =>
        {
            if (root.GetComponent<SpriteFlash>() != null) return false;
            var flash = root.AddComponent<SpriteFlash>();
            SetRef(flash, "flashMaterial", flashMat);
            return true;
        });

        EditPrefab(PrefabDir + "/EnemyGO.prefab", root =>
        {
            if (root.transform.Find("Light") != null) return false;
            AddPointLight(root.transform, new Color(1f, 0.35f, 0.3f), 0.8f, 0.6f);
            return true;
        });

        EditPrefab(PrefabDir + "/PortalGO.prefab", root =>
        {
            if (root.transform.Find("Label") != null) return false;
            var portal = root.GetComponent<PortalControl>();
            float inv = 1f / root.transform.localScale.x; // o portal tem escala 5

            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            label.transform.localScale = Vector3.one * inv;
            label.rectTransform.sizeDelta = new Vector2(3f, 1f);
            label.fontSize = 4.5f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.sortingLayerID = SortingLayer.NameToID("Effects");
            label.sortingOrder = 20;

            var light = AddPointLight(root.transform, new Color(0.75f, 0.45f, 1f), 2.2f, 0.3f);
            light.transform.localScale = Vector3.one * inv;

            var so = new SerializedObject(portal);
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("glow").objectReferenceValue = light;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        });
    }

    internal static void EditPrefab(string path, System.Func<GameObject, bool> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (edit(root))
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Add("Prefab atualizado: " + path);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Light2D AddPointLight(Transform parent, Color color, float radius, float intensity)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightOuterRadius = radius;
        light.pointLightInnerRadius = radius * 0.15f;
        ApplyToAllSortingLayers(light);
        return light;
    }

    internal static void ApplyToAllSortingLayers(Light2D light)
    {
        var so = new SerializedObject(light);
        var prop = so.FindProperty("m_ApplyToSortingLayers");
        if (prop == null) return;
        var layers = SortingLayer.layers;
        prop.arraySize = layers.Length;
        for (int i = 0; i < layers.Length; i++) prop.GetArrayElementAtIndex(i).intValue = layers[i].id;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ textos

    // A6: padroniza em TextMeshPro, trocando cada UnityEngine.UI.Text e mantendo posição, tamanho, cor e alinhamento.
    static void ConvertLegacyTexts(Scene scene)
    {
        var font = TMP_Settings.defaultFontAsset;
        int count = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                var go = text.gameObject;
                string content = text.text;
                int size = text.fontSize;
                var color = text.color;
                var anchor = text.alignment;
                bool bold = text.fontStyle == FontStyle.Bold || text.fontStyle == FontStyle.BoldAndItalic || (text.font != null && text.font.name.Contains("Bold"));
                bool bestFit = text.resizeTextForBestFit;
                int minSize = text.resizeTextMinSize, maxSize = text.resizeTextMaxSize;
                bool raycast = text.raycastTarget;

                foreach (var effect in go.GetComponents<BaseMeshEffect>()) Object.DestroyImmediate(effect);
                Object.DestroyImmediate(text);

                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.font = font;
                tmp.text = content;
                tmp.fontSize = size;
                tmp.color = color;
                tmp.alignment = MapAlignment(anchor);
                tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.raycastTarget = raycast;
                if (bestFit) { tmp.enableAutoSizing = true; tmp.fontSizeMin = minSize; tmp.fontSizeMax = maxSize; }
                count++;
            }
        }
        if (count > 0) log.Add($"Textos convertidos para TextMeshPro: {count}");
    }

    static TextAlignmentOptions MapAlignment(TextAnchor a)
    {
        switch (a)
        {
            case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
            case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
            case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
            case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
            case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
            case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
            default: return TextAlignmentOptions.Center;
        }
    }

    static void ConfigureCanvasScaler(Transform canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        log.Add("Canvas Scaler: Scale With Screen Size 1920x1080");
    }

    // ------------------------------------------------------------------ gameplay

    static void SetupGameplayObjects(Scene scene, GeneratedSprites sprites, GameObject powerUpPrefab, GameObject bossPrefab)
    {
        var player = Find(scene, "PlayerGO");
        var pc = player.GetComponent<PlayerControl>();
        var shield = player.Find("Shield");
        if (shield == null)
        {
            var sr = new GameObject("Shield").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(player, false);
            sr.sprite = sprites.ring;
            sr.color = new Color(0.45f, 0.85f, 1f, 0.8f);
            sr.sortingLayerName = "GamePlay";
            sr.sortingOrder = 2;
            sr.enabled = false;
            shield = sr.transform;
            AddPointLight(player, new Color(0.5f, 0.85f, 1f), 1.6f, 0.7f);
            log.Add("Nave: escudo e luz adicionados");
        }
        SetRef(pc, "shieldRenderer", shield.GetComponent<SpriteRenderer>());

        var portalSpawner = Find(scene, "PortalSpawnerGO").GetComponent<PortalSpawner>();
        SetRef(portalSpawner, "bossPrefab", bossPrefab);

        var gm = Find(scene, "GameManagerGO").gameObject;
        var dropper = GetOrAdd<PowerUpDropper>(gm);
        SetRef(dropper, "powerUpPrefab", powerUpPrefab);

        var director = GetOrAdd<SpawnDirector>(gm);
        SetRef(director, "enemySpawner", Find(scene, "EnemySpawnerGO").GetComponent<EnemySpawner>());
        SetRef(director, "asteroidSpawner", Find(scene, "AsteroidSpawnerGO").GetComponent<AsteroidSpawner>());
        SetRef(director, "portalSpawner", portalSpawner);

        // Cabeçalhos "You Win / You Lose" sobem para dar lugar à tela de resultado
        foreach (var name in new[] { "GameOverGO", "GameWinGO" })
            Find(scene, name).position = new Vector3(0f, 2.15f, 0f);
    }

    // ------------------------------------------------------------------ HUD

    static void SetupHud(Transform canvas)
    {
        var score = canvas.Find("ScoreImageUI/TextScoreUI");
        SetRef(score.GetComponent<ScoreManager>(), "scoreText", score.GetComponent<TMP_Text>());

        var count = canvas.Find("EnemyCountUI");
        var kc = GetOrAdd<KillCounterUI>(count.gameObject);
        var countText = count.Find("EnemyDestroyedCountUI").GetComponent<TMP_Text>();
        var required = count.Find("EnemyToDestroyUI").GetComponent<TMP_Text>();
        SetRef(kc, "countText", countText);
        SetRef(kc, "requiredText", required);
        // "/ 5 OK" é mais largo que "/  5": auto-size para caber antes do ícone
        var rrt = required.rectTransform;
        rrt.sizeDelta = new Vector2(125f, rrt.sizeDelta.y);
        rrt.anchoredPosition = new Vector2(12f, rrt.anchoredPosition.y);
        required.enableAutoSizing = true;
        required.fontSizeMin = 22f;
        required.fontSizeMax = 50f;
        required.text = "/ 5";
        countText.color = new Color(1f, 0.35f, 0.35f);

        canvas.Find("TimerUI/TimerText").GetComponent<TMP_Text>().text = "03:00";
    }

    // ------------------------------------------------------------------ configurações

    static void SetupSettings(Transform canvas)
    {
        var settings = canvas.Find("SettingsMenuUI");

        // A3: cada botão de dificuldade chamava dois métodos; agora só o DifficultySelector
        foreach (var btnName in new[] { "DifficultyNormalButtonUI", "DifficultyHardButtonUI" })
        {
            var btn = settings.Find(btnName).GetComponent<Button>();
            for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                if (btn.onClick.GetPersistentTarget(i) is GameManager)
                    UnityEventTools.RemovePersistentListener(btn.onClick, i);
        }

        foreach (var panelName in new[] { "SettingsMenuUI", "PauseMenuUI" })
            foreach (var slider in canvas.Find(panelName).GetComponentsInChildren<Slider>(true))
                slider.minValue = 0.0001f;

        if (settings.Find("AccessibilityGroup") == null)
        {
            var group = NewUI("AccessibilityGroup", settings);
            group.anchoredPosition = new Vector2(-75f, -300f);
            group.sizeDelta = new Vector2(380f, 110f);
            var shake = CreateToggle(group, "ScreenShakeToggle", "Tremor de câmera", new Vector2(0f, 26f));
            var flash = CreateToggle(group, "ReduceFlashingToggle", "Reduzir efeitos piscantes", new Vector2(0f, -26f));
            flash.isOn = false;
            var at = GetOrAdd<AccessibilityToggles>(settings.gameObject);
            SetRef(at, "screenShakeToggle", shake);
            SetRef(at, "reduceFlashingToggle", flash);
            log.Add("Configurações: opções de acessibilidade adicionadas");
        }
    }

    static Toggle CreateToggle(Transform parent, string name, string label, Vector2 pos)
    {
        var root = NewUI(name, parent);
        root.anchoredPosition = pos;
        root.sizeDelta = new Vector2(380f, 44f);
        var toggle = root.gameObject.AddComponent<Toggle>();

        var bg = NewUI("Background", root);
        bg.anchorMin = bg.anchorMax = new Vector2(0f, 0.5f);
        bg.pivot = new Vector2(0f, 0.5f);
        bg.anchoredPosition = Vector2.zero;
        bg.sizeDelta = new Vector2(36f, 36f);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.12f, 0.08f, 0.25f, 0.95f);

        var check = NewUI("Checkmark", bg);
        check.anchorMin = Vector2.zero;
        check.anchorMax = Vector2.one;
        check.offsetMin = new Vector2(5f, 5f);
        check.offsetMax = new Vector2(-5f, -5f);
        var checkImg = check.gameObject.AddComponent<Image>();
        checkImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        checkImg.color = new Color(1f, 0.85f, 0.3f);

        var text = CreateText(root, "Caption", label, 26f, TextAlignmentOptions.Left, Color.white);
        Stretch(text.rectTransform, new Vector2(48f, 0f), Vector2.zero);

        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;
        toggle.isOn = true;
        return toggle;
    }

    // ------------------------------------------------------------------ ranking

    static void SetupRanking(Scene scene, Transform canvas)
    {
        var panel = canvas.Find("RankingMenuUI");
        var rm = Find(scene, "RankingManagerGO").GetComponent<RankingManager>();
        var positions = new Object[4];
        var scores = new Object[4];
        for (int i = 0; i < 4; i++)
        {
            var pos = panel.Find("TextPlayer" + (i + 1)).GetComponent<TMP_Text>();
            var score = panel.Find("TextRank" + (i + 1)).GetComponent<TMP_Text>();
            pos.text = (i + 1) + "º";
            score.text = "Sem dados";
            positions[i] = pos;
            scores[i] = score;
        }
        var so = new SerializedObject(rm);
        SetArray(so.FindProperty("positionTexts"), positions);
        SetArray(so.FindProperty("scoreTexts"), scores);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Abas Normal / Hard usando as artes de rótulo que já existem
        var settings = canvas.Find("SettingsMenuUI");
        var normalArt = settings.Find("DifficultyNormalButtonUI").GetComponent<Image>().sprite;
        var hardArt = settings.Find("DifficultyHardButtonUI").GetComponent<Image>().sprite;
        var normalTab = panel.Find("NormalTab");
        if (normalTab == null) normalTab = CreateImageButton(panel, "NormalTab", normalArt, new Vector2(-95f, 345f), new Vector2(160f, 37f)).transform;
        var hardTab = panel.Find("HardTab");
        if (hardTab == null) hardTab = CreateImageButton(panel, "HardTab", hardArt, new Vector2(95f, 345f), new Vector2(160f, 37f)).transform;
        SetRef(rm, "normalTab", normalTab.GetComponent<Button>());
        SetRef(rm, "hardTab", hardTab.GetComponent<Button>());
    }

    // ------------------------------------------------------------------ como jogar

    static GameObject SetupHowToPlay(Scene scene, Transform canvas)
    {
        var gm = Find(scene, "GameManagerGO").GetComponent<GameManager>();
        var settingsPanel = canvas.Find("SettingsMenuUI");
        var windowSprite = settingsPanel.GetComponent<Image>().sprite;
        var closeSource = settingsPanel.Find("ExitButtonUI").GetComponent<Button>();

        var button = canvas.Find("HowToPlayButtonUI");
        if (button == null)
        {
            var rt = NewUI("HowToPlayButtonUI", canvas);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 60f);
            rt.sizeDelta = new Vector2(300f, 64f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = new Color(0.16f, 0.08f, 0.35f, 0.9f);
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.4f);
            btn.colors = colors;
            var label = CreateText(rt, "Caption", "COMO JOGAR", 32f, TextAlignmentOptions.Center, Color.white);
            label.fontStyle = FontStyles.Bold;
            Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            UnityEventTools.AddPersistentListener(btn.onClick, gm.OpenHowToPlay);
            button = rt;
        }
        button.gameObject.SetActive(true);

        var panel = canvas.Find("HowToPlayMenuUI");
        if (panel == null)
        {
            var rt = NewUI("HowToPlayMenuUI", canvas);
            rt.sizeDelta = new Vector2(600f, 900f);
            rt.gameObject.AddComponent<Image>().sprite = windowSprite;

            var title = CreateText(rt, "Title", "COMO JOGAR", 52f, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.3f));
            title.fontStyle = FontStyles.Bold;
            title.rectTransform.anchoredPosition = new Vector2(0f, 360f);
            title.rectTransform.sizeDelta = new Vector2(500f, 70f);

            var normal = DifficultyManager.Get(DifficultyManager.Difficulty.Normal);
            var hard = DifficultyManager.Get(DifficultyManager.Difficulty.Hard);
            string body =
                "<b><color=#FFD84D>OBJETIVO</color></b>\n" +
                $"Destrua {normal.killsToWin} naves inimigas ({hard.killsToWin} no Hard) com tiros e entre no portal antes de o tempo acabar. " +
                "O portal aparece depois do primeiro minuto, protegido por um chefe, e só abre quando a meta de abates é atingida.\n\n" +
                "<b><color=#FFD84D>CONTROLES</color></b>\n" +
                "Mover: WASD, setas ou analógico\n" +
                "Atirar (segure): Espaço, clique, A, X ou RT\n" +
                "Turbo: Shift ou LT\n" +
                "Pausar: Esc ou Start\n\n" +
                "<b><color=#FFD84D>POWER-UPS</color></b>\n" +
                "<color=#59BFFF>E</color> escudo   <color=#FFBF40>3</color> tiro triplo   <color=#66FF80>+</color> vida extra\n\n" +
                "Bater em naves e asteroides tira vida e não conta abate.";
            var text = CreateText(rt, "Body", body, 25f, TextAlignmentOptions.TopLeft, Color.white);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            text.rectTransform.sizeDelta = new Vector2(490f, 560f);

            var close = CreateImageButton(rt, "CloseButtonUI", closeSource.image.sprite, new Vector2(206f, -359f), new Vector2(90f, 90f));
            CopyButtonLook(closeSource, close);
            UnityEventTools.AddPersistentListener(close.onClick, gm.CloseHowToPlay);
            panel = rt;
            log.Add("Painel 'Como jogar' criado");
        }
        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    // ------------------------------------------------------------------ fim de partida

    static EndScreenUI SetupEndScreen(Scene scene, Transform canvas)
    {
        var existing = canvas.Find("EndScreenUI");
        if (existing != null)
        {
            existing.gameObject.SetActive(false);
            return existing.GetComponent<EndScreenUI>();
        }

        var pause = canvas.Find("PauseMenuUI");
        var replaySource = pause.Find("ReplayButtonUI").GetComponent<Button>();
        var menuSource = pause.Find("ExitButtonUI").GetComponent<Button>();

        var rt = NewUI("EndScreenUI", canvas);
        rt.anchoredPosition = new Vector2(0f, -100f);
        rt.sizeDelta = new Vector2(620f, 640f);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = canvas.Find("SettingsMenuUI").GetComponent<Image>().sprite;
        bg.type = bg.sprite != null && bg.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;

        var stats = CreateText(rt, "Stats", "Pontuação: 000000", 34f, TextAlignmentOptions.Center, Color.white);
        stats.rectTransform.anchoredPosition = new Vector2(0f, 125f);
        stats.rectTransform.sizeDelta = new Vector2(540f, 240f);
        stats.lineSpacing = 6f;

        var record = NewUI("NewRecordGroup", rt);
        record.anchoredPosition = new Vector2(0f, -55f);
        record.sizeDelta = new Vector2(540f, 130f);
        var recordLabel = CreateText(record, "Caption", "NOVO RECORDE! Suas iniciais:", 32f, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.3f));
        recordLabel.fontStyle = FontStyles.Bold;
        recordLabel.rectTransform.anchoredPosition = new Vector2(0f, 35f);
        recordLabel.rectTransform.sizeDelta = new Vector2(540f, 50f);

        var inputGo = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources
        {
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
        });
        inputGo.name = "InitialsInput";
        SetLayerRecursive(inputGo, LayerMask.NameToLayer("UI"));
        var inputRt = (RectTransform)inputGo.transform;
        inputRt.SetParent(record, false);
        inputRt.anchoredPosition = new Vector2(0f, -25f);
        inputRt.sizeDelta = new Vector2(190f, 66f);
        var input = inputGo.GetComponent<TMP_InputField>();
        input.characterLimit = 3;
        input.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        input.textComponent.fontSize = 44f;
        input.textComponent.alignment = TextAlignmentOptions.Center;
        input.textComponent.fontStyle = FontStyles.Bold;
        input.textComponent.color = new Color(0.1f, 0.05f, 0.25f);
        if (input.placeholder is TMP_Text placeholder)
        {
            placeholder.text = "AAA";
            placeholder.fontSize = 44f;
            placeholder.alignment = TextAlignmentOptions.Center;
        }

        var replay = CreateImageButton(rt, "ReplayButtonUI", replaySource.image.sprite, new Vector2(-95f, -205f), new Vector2(110f, 110f));
        CopyButtonLook(replaySource, replay);
        var replayLabel = CreateText(replay.transform, "Caption", "Jogar de novo", 24f, TextAlignmentOptions.Center, Color.white);
        replayLabel.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        replayLabel.rectTransform.sizeDelta = new Vector2(220f, 34f);

        var menu = CreateImageButton(rt, "MenuButtonUI", menuSource.image.sprite, new Vector2(95f, -205f), new Vector2(110f, 110f));
        CopyButtonLook(menuSource, menu);
        var menuLabel = CreateText(menu.transform, "Caption", "Menu", 24f, TextAlignmentOptions.Center, Color.white);
        menuLabel.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        menuLabel.rectTransform.sizeDelta = new Vector2(220f, 34f);

        var end = rt.gameObject.AddComponent<EndScreenUI>();
        var so = new SerializedObject(end);
        so.FindProperty("statsText").objectReferenceValue = stats;
        so.FindProperty("newRecordGroup").objectReferenceValue = record.gameObject;
        so.FindProperty("initialsInput").objectReferenceValue = input;
        so.FindProperty("replayButton").objectReferenceValue = replay;
        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.FindProperty("rankingManager").objectReferenceValue = Find(scene, "RankingManagerGO").GetComponent<RankingManager>();
        so.ApplyModifiedPropertiesWithoutUndo();

        rt.gameObject.SetActive(false);
        log.Add("Tela de fim de partida criada");
        return end;
    }

    // ------------------------------------------------------------------ gerenciadores

    static void SetupManagers(Scene scene, Transform canvas, GameObject howTo, EndScreenUI endScreen)
    {
        var gmGo = Find(scene, "GameManagerGO").gameObject;
        var gm = gmGo.GetComponent<GameManager>();
        var session = GetOrAdd<GameSession>(gmGo);
        var ui = GetOrAdd<UIManager>(gmGo);

        var uiSo = new SerializedObject(ui);
        void UiRef(string field, Object value) => uiSo.FindProperty(field).objectReferenceValue = value;
        UiRef("gameTitle", canvas.Find("GameTitleUI").gameObject);
        UiRef("playButton", canvas.Find("StartButtonUI").gameObject);
        UiRef("exitButton", canvas.Find("ExitButtonUI").gameObject);
        UiRef("settingsButton", canvas.Find("SettingsButtonUI").gameObject);
        UiRef("rankingButton", canvas.Find("RankingButtonUI").gameObject);
        UiRef("howToPlayButton", canvas.Find("HowToPlayButtonUI").gameObject);
        UiRef("pauseButton", canvas.Find("PauseButtonUI").gameObject);
        UiRef("healthBar", canvas.Find("HealthBarUI").gameObject);
        UiRef("enemyCountUI", canvas.Find("EnemyCountUI").gameObject);
        UiRef("speedometerUI", canvas.Find("SpeedometerUI").gameObject);
        UiRef("timerUI", canvas.Find("TimerUI").gameObject);
        UiRef("settingsMenu", canvas.Find("SettingsMenuUI").gameObject);
        UiRef("pauseMenu", canvas.Find("PauseMenuUI").gameObject);
        UiRef("rankingMenu", canvas.Find("RankingMenuUI").gameObject);
        UiRef("howToPlayMenu", howTo);
        UiRef("endScreen", endScreen);
        UiRef("gameOverGO", Find(scene, "GameOverGO").gameObject);
        UiRef("youWinGO", Find(scene, "GameWinGO").gameObject);
        uiSo.ApplyModifiedPropertiesWithoutUndo();

        var mixer = canvas.Find("SettingsMenuUI").GetComponent<SoundSettings>().audioMixer;
        var gmSo = new SerializedObject(gm);
        gmSo.FindProperty("ui").objectReferenceValue = ui;
        gmSo.FindProperty("session").objectReferenceValue = session;
        gmSo.FindProperty("spawns").objectReferenceValue = gmGo.GetComponent<SpawnDirector>();
        gmSo.FindProperty("player").objectReferenceValue = Find(scene, "PlayerGO").GetComponent<PlayerControl>();
        gmSo.FindProperty("gameTimer").objectReferenceValue = canvas.Find("TimerUI").GetComponent<GameTimer>();
        gmSo.FindProperty("rankingManager").objectReferenceValue = Find(scene, "RankingManagerGO").GetComponent<RankingManager>();
        gmSo.FindProperty("audioMixer").objectReferenceValue = mixer;
        gmSo.ApplyModifiedPropertiesWithoutUndo();
        log.Add("GameManager, UIManager, GameSession e SpawnDirector ligados");
    }

    // ------------------------------------------------------------------ visual

    static void SetupVisuals(Scene scene, GeneratedSprites sprites)
    {
        // Câmera perspectiva com FOV pequeno: o plano z = 0 mostra exatamente a área do ortográfico original
        var camT = Find(scene, "Main Camera");
        var cam = camT.GetComponent<Camera>();
        float dist = OrthoHalfHeight / Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);
        if (cam.orthographic)
        {
            cam.orthographic = false;
            cam.fieldOfView = CameraFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            var p = camT.position;
            camT.position = new Vector3(p.x, p.y, -dist);
            log.Add($"Câmera perspectiva: FOV {CameraFov}, z = {-dist:F3}");
            PlaceBackgroundInDepth(scene, camT.position, dist);
        }
        GetOrAdd<CameraShake>(camT.gameObject);
        camT.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        // Luz global 2D fraca e azulada
        var globalLightT = Find(scene, "Global Light 2D");
        globalLightT.gameObject.SetActive(true);
        var globalLight = globalLightT.GetComponent<Light2D>();
        globalLight.intensity = 0.9f;
        globalLight.color = new Color(0.78f, 0.84f, 1f);
        // Sem isto a luz só vale para a camada "Default" e o resto da cena fica preto
        ApplyToAllSortingLayers(globalLight);

        // Pós-processamento: bloom suave, vinheta e ajuste de cor
        var profile = CreateVolumeProfile();
        var volume = GetOrAdd<Volume>(FindOrCreateRoot(scene, "GlobalVolume"));
        volume.isGlobal = true;
        volume.sharedProfile = profile;

        // Troca de paleta ao longo da partida
        var palette = GetOrAdd<AreaPalette>(FindOrCreateRoot(scene, "AreaPalette"));
        SetRef(palette, "timer", Find(scene, "Canvas").Find("TimerUI").GetComponent<GameTimer>());
        SetRef(palette, "globalLight", globalLight);
        SetRef(palette, "volume", volume);

        CreateAmbientParticles(scene, sprites, dist);
    }

    static void PlaceBackgroundInDepth(Scene scene, Vector3 camPos, float d0)
    {
        var background = Find(scene, "Background");
        Place(background.Find("layer1"), 150f, true);
        Place(background.Find("layer4"), 60f, true);
        Place(background.Find("layer2"), -1.5f, false);
        Place(background.Find("layer3"), -3f, false);

        var bodies = background.Find("CelestialBody");
        float[] depths = { 18f, 24f, 30f, 36f, 42f, 48f, 26f, 34f, 40f };
        int i = 0;
        foreach (Transform body in bodies)
        {
            float z = depths[i++ % depths.Length];
            Place(body, z, true);
            var cb = body.GetComponent<CelestialBody>();
            if (cb != null) cb.speed *= (d0 + z) / d0;
        }
        log.Add("Fundo distribuído em profundidade (z de -3 a 150)");

        void Place(Transform t, float z, bool fog)
        {
            if (t == null) return;
            float f = (d0 + z) / d0;
            var p = t.position;
            t.position = new Vector3(camPos.x + (p.x - camPos.x) * f, camPos.y + (p.y - camPos.y) * f, z);
            t.localScale = new Vector3(t.localScale.x * f, t.localScale.y * f, 1f);
            var parallax = t.GetComponent<ParallaxBackground>();
            if (parallax != null) SetFloat(parallax, "depthScale", f);
            if (fog && t.GetComponent<SpriteRenderer>() != null) GetOrAdd<AtmosphericTint>(t.gameObject);
        }
    }

    static VolumeProfile CreateVolumeProfile()
    {
        string path = "Assets/Settings/GameVolumeProfile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile != null) return profile;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.65f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.32f);
        vignette.smoothness.Override(0.45f);
        var color = profile.Add<ColorAdjustments>(true);
        color.contrast.Override(8f);
        color.saturation.Override(-6f);
        color.colorFilter.Override(Color.white);
        foreach (var c in profile.components)
        {
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
        }
        EditorUtility.SetDirty(profile);
        log.Add("Perfil de pós-processamento criado: " + path);
        return profile;
    }

    static void CreateAmbientParticles(Scene scene, GeneratedSprites sprites, float d0)
    {
        if (Find(scene, "Atmosphere", false) != null) return;
        var root = FindOrCreateRoot(scene, "Atmosphere").transform;
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        var asteroidSprite = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/AsteroidGO.prefab").GetComponent<SpriteRenderer>().sprite;

        // Poeira em três profundidades: quanto mais longe, mais lenta e mais apagada
        MakeParticles(root, "DustFar", 50f, sprites.softDot, unlit, d0, "Background", 4, new Color(0.7f, 0.8f, 1f, 0.18f), 0.02f, 0.08f, 5f);
        MakeParticles(root, "DustMid", 20f, sprites.softDot, unlit, d0, "Background", 6, new Color(0.75f, 0.85f, 1f, 0.25f), 0.03f, 0.1f, 3f);
        MakeParticles(root, "DustNear", 4f, sprites.softDot, unlit, d0, "GamePlay", -1, new Color(0.85f, 0.9f, 1f, 0.3f), 0.03f, 0.07f, 2f);

        // Detritos em silhueta no primeiro plano (sem colisão), passando rápido
        var debris = MakeParticles(root, "ForegroundDebris", -4f, asteroidSprite, unlit, d0, "Effects", 10, new Color(0.03f, 0.02f, 0.06f, 0.9f), 0.25f, 0.7f, 0.2f);
        var vel = debris.velocityOverLifetime;
        vel.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        vel.y = new ParticleSystem.MinMaxCurve(-4.5f, -2.5f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var rot = debris.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
        log.Add("Partículas de ambiente e detritos de primeiro plano criados");
    }

    static ParticleSystem MakeParticles(Transform parent, string name, float z, Sprite sprite, Material mat, float d0, string layer, int order, Color color, float minSize, float maxSize, float rate)
    {
        float f = (d0 + z) / d0;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0f, -0.2f, z);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 10f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize * f, maxSize * f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = color;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(12f * f, 7.5f * f, 0.01f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.05f * f, 0.05f * f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.35f * f, -0.12f * f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var colorLife = ps.colorOverLifetime;
        colorLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        colorLife.color = grad;

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        if (sheet.spriteCount == 0) sheet.AddSprite(sprite); else sheet.SetSprite(0, sprite);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        ps.Play();
        return ps;
    }

    // Ordenação pelo eixo Z (2D Renderer): com a câmera perspectiva, o que está mais longe desenha antes
    static void SetupRendererSorting()
    {
        var r2d = AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings/Renderer2D.asset");
        if (r2d == null) return;
        var so = new SerializedObject(r2d);
        var mode = so.FindProperty("m_TransparencySortMode");
        var axis = so.FindProperty("m_TransparencySortAxis");
        if (mode.intValue == (int)TransparencySortMode.CustomAxis && axis.vector3Value == new Vector3(0f, 0f, 1f)) return;
        mode.intValue = (int)TransparencySortMode.CustomAxis;
        axis.vector3Value = new Vector3(0f, 0f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
        log.Add("Renderer2D: Transparency Sort Mode = Custom Axis (0, 0, 1)");
    }

    static void ConfigureWebGL()
    {
        // GitHub Pages não deixa configurar Content-Encoding: o fallback descomprime no navegador
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
    }

    // ------------------------------------------------------------------ prefabs de UI

    // Menus como prefabs: cada pessoa edita um arquivo diferente e os conflitos na cena diminuem.
    static void SaveUIPrefabs(Transform canvas)
    {
        foreach (var name in new[] { "SettingsMenuUI", "PauseMenuUI", "RankingMenuUI", "HowToPlayMenuUI", "EndScreenUI" })
        {
            var t = canvas.Find(name);
            if (t == null || PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) continue;
            string path = $"{UIPrefabDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(t.gameObject, path, InteractionMode.AutomatedAction);
            log.Add("Prefab de UI: " + path);
        }
    }

    // ------------------------------------------------------------------ utilitários

    internal static Transform Find(Scene scene, string path, bool required = true)
    {
        var parts = path.Split(new[] { '/' }, 2);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != parts[0]) continue;
            var t = parts.Length > 1 ? root.transform.Find(parts[1]) : root.transform;
            if (t != null) return t;
        }
        if (required) throw new System.Exception("Objeto não encontrado na cena: " + path);
        return null;
    }

    static GameObject FindOrCreateRoot(Scene scene, string name)
    {
        var t = Find(scene, name, false);
        if (t != null) return t.gameObject;
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    internal static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    internal static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { log.Add($"AVISO: campo {field} não existe em {target.GetType().Name}"); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetArray(SerializedProperty prop, Object[] values)
    {
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    internal static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }

    internal static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    internal static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    internal static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color)
    {
        var rt = NewUI(name, parent);
        rt.sizeDelta = new Vector2(300f, 60f);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    internal static Button CreateImageButton(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        var rt = NewUI(name, parent);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }

    internal static void CopyButtonLook(Button source, Button target)
    {
        target.transition = source.transition;
        target.colors = source.colors;
        target.spriteState = source.spriteState;
    }
}
