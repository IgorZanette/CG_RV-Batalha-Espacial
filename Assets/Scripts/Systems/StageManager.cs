using System.Collections.Generic;
using UnityEngine;

// Fases da campanha, carregadas de Assets/Resources/Stages/ (ordenadas pelo nome: Stage1, Stage2...).
public static class StageManager
{
    const string SelectedKey = "SelectedStage";

    static List<StageDefinition> stages;

    public static IReadOnlyList<StageDefinition> Stages
    {
        get
        {
            if (stages == null) Load();
            return stages;
        }
    }

    public static int Count => Stages.Count;

    public static int SelectedIndex { get; private set; }

    public static StageDefinition Current => Count == 0 ? null : Stages[Mathf.Clamp(SelectedIndex, 0, Count - 1)];

    public static bool HasNext => SelectedIndex + 1 < Count;

    public static void Select(int index)
    {
        SelectedIndex = Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1));
        PlayerPrefs.SetInt(SelectedKey, SelectedIndex);
    }

    public static void LoadSaved() => SelectedIndex = Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, Mathf.Max(0, Count - 1));

    static void Load()
    {
        stages = new List<StageDefinition>(Resources.LoadAll<StageDefinition>("Stages"));
        stages.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        stages = null;
        SelectedIndex = 0;
    }
}
