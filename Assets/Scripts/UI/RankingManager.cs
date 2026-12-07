using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ranking separado por dificuldade, com iniciais estilo arcade e tempo da partida.
public class RankingManager : MonoBehaviour
{
    [Header("Linhas do ranking")]
    [SerializeField] TMP_Text[] positionTexts; // "1º  ABC"
    [SerializeField] TMP_Text[] scoreTexts;    // "001800  02:15"

    [Header("Abas")]
    [SerializeField] Button normalTab;
    [SerializeField] Button hardTab;
    [SerializeField] Color selectedTab = new Color(1f, 0.85f, 0.3f);
    [SerializeField] Color unselectedTab = Color.white;

    const string KeyPrefix = "Ranking_v2_";
    const string LegacyKey = "GameRanking";

    string shownKey = "Normal";

    void Awake()
    {
        MigrateLegacy();
        if (normalTab != null) normalTab.onClick.AddListener(() => Show("Normal"));
        if (hardTab != null) hardTab.onClick.AddListener(() => Show("Hard"));
    }

    void OnEnable()
    {
        var current = DifficultyManager.Current;
        Show(current != null ? current.rankingKey : "Normal");
    }

    public RankingTable Load(string key) => RankingTable.FromJson(PlayerPrefs.GetString(KeyPrefix + key, ""));

    void Save(string key, RankingTable table)
    {
        PlayerPrefs.SetString(KeyPrefix + key, table.ToJson());
        PlayerPrefs.Save();
    }

    public bool Qualifies(string key, int score) => Load(key).Qualifies(score);

    // Devolve a posição no ranking (0 = primeiro) ou -1.
    public int AddEntry(string key, RankingEntry entry)
    {
        var table = Load(key);
        int index = table.Insert(entry);
        if (index >= 0) Save(key, table);
        if (shownKey == key) Show(key);
        return index;
    }

    public void Show(string key)
    {
        shownKey = key;
        var table = Load(key);
        int rows = Mathf.Min(positionTexts != null ? positionTexts.Length : 0, scoreTexts != null ? scoreTexts.Length : 0);
        for (int i = 0; i < rows; i++)
        {
            string ordinal = (i + 1) + "º";
            if (i < table.entries.Count)
            {
                var e = table.entries[i];
                positionTexts[i].text = $"{ordinal}  {e.initials}";
                scoreTexts[i].text = $"{ScoreRules.Format(e.score)}  {TimerFormat.Elapsed(e.time)}";
            }
            else
            {
                positionTexts[i].text = ordinal;
                scoreTexts[i].text = "Sem dados";
            }
        }
        if (normalTab != null) normalTab.image.color = key == "Normal" ? selectedTab : unselectedTab;
        if (hardTab != null) hardTab.image.color = key == "Hard" ? selectedTab : unselectedTab;
    }

    // Converte o ranking antigo ("1800,1325,...") para o Normal, uma única vez.
    void MigrateLegacy()
    {
        if (!PlayerPrefs.HasKey(LegacyKey)) return;
        var legacy = RankingTable.FromLegacyCsv(PlayerPrefs.GetString(LegacyKey), "Normal");
        var table = Load("Normal");
        foreach (var e in legacy.entries) table.Insert(e);
        Save("Normal", table);
        PlayerPrefs.DeleteKey(LegacyKey);
    }

    public void ResetRanking()
    {
        PlayerPrefs.DeleteKey(KeyPrefix + "Normal");
        PlayerPrefs.DeleteKey(KeyPrefix + "Hard");
        Show(shownKey);
    }
}
