using UnityEngine;

// Dificuldade selecionada. Os valores vêm dos assets em Assets/Resources/Difficulty/.
public static class DifficultyManager
{
    public enum Difficulty { Normal, Hard }

    public static Difficulty CurrentDifficulty { get; private set; } = Difficulty.Normal;

    // Usado só no Editor/development build (ex.: Debug.asset com 1 abate exigido).
    public static DifficultySettings Override { get; set; }

    // Dificuldade com os modificadores da fase atual, montada no início de cada partida.
    public static DifficultySettings Composed { get; private set; }

    static DifficultySettings normal, hard;

    public static DifficultySettings Current
    {
        get
        {
            if (Override != null) return Override;
            if (Composed != null) return Composed;
            return Get(CurrentDifficulty);
        }
    }

    // Monta a dificuldade da partida: base escolhida + fase. Com Override (debug), usa o Override puro.
    public static DifficultySettings ComposeForStage(StageDefinition stage)
    {
        if (Composed != null) Object.Destroy(Composed);
        Composed = Override != null ? null : StageRules.Compose(Get(CurrentDifficulty), stage);
        return Current;
    }

    public static DifficultySettings Get(Difficulty difficulty)
    {
        if (difficulty == Difficulty.Hard)
        {
            if (hard == null) hard = Load("Hard");
            return hard;
        }
        if (normal == null) normal = Load("Normal");
        return normal;
    }

    public static void Select(Difficulty difficulty)
    {
        CurrentDifficulty = difficulty;
        Composed = null;
        PlayerPrefs.SetInt("Difficulty", (int)difficulty);
    }

    public static void LoadSaved()
    {
        CurrentDifficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("Difficulty", 0), 0, 1);
    }

    static DifficultySettings Load(string name)
    {
        var asset = Resources.Load<DifficultySettings>("Difficulty/" + name);
        if (asset == null)
        {
            Debug.LogWarning($"DifficultySettings 'Resources/Difficulty/{name}' não encontrado; usando valores padrão.");
            asset = ScriptableObject.CreateInstance<DifficultySettings>();
            asset.displayName = name;
            asset.rankingKey = name;
        }
        return asset;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Override = null;
        Composed = null;
        normal = null;
        hard = null;
        CurrentDifficulty = Difficulty.Normal;
    }
}
