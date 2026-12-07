using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[Serializable]
public class RankingEntry
{
    public string initials = "---";
    public int score;
    public float time;       // duração da partida em segundos
    public string difficulty;
    public bool victory;
}

// Ranking de uma dificuldade: lista ordenada por pontuação (empate: menor tempo primeiro).
[Serializable]
public class RankingTable
{
    public const int MaxEntries = 4;
    public List<RankingEntry> entries = new List<RankingEntry>();

    public bool Qualifies(int score)
    {
        if (score <= 0) return false;
        if (entries.Count < MaxEntries) return true;
        return score > entries[entries.Count - 1].score;
    }

    // Insere e devolve a posição (0 = primeiro), ou -1 se não entrou no ranking.
    public int Insert(RankingEntry entry)
    {
        if (entry == null || !Qualifies(entry.score)) return -1;
        entry.initials = SanitizeInitials(entry.initials);

        int index = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (entry.score > e.score || (entry.score == e.score && entry.time < e.time))
            {
                index = i;
                break;
            }
        }
        entries.Insert(index, entry);
        while (entries.Count > MaxEntries) entries.RemoveAt(entries.Count - 1);
        return index < MaxEntries ? index : -1;
    }

    public string ToJson() => JsonUtility.ToJson(this);

    public static RankingTable FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new RankingTable();
        try
        {
            var table = JsonUtility.FromJson<RankingTable>(json) ?? new RankingTable();
            table.entries ??= new List<RankingEntry>();
            table.entries.RemoveAll(e => e == null);
            table.entries.Sort((a, b) => a.score != b.score ? b.score.CompareTo(a.score) : a.time.CompareTo(b.time));
            if (table.entries.Count > MaxEntries) table.entries.RemoveRange(MaxEntries, table.entries.Count - MaxEntries);
            return table;
        }
        catch (ArgumentException)
        {
            return new RankingTable(); // JSON corrompido: começa vazio em vez de quebrar o menu
        }
    }

    // Migra o formato antigo ("1800,1325,1200") para a tabela nova.
    public static RankingTable FromLegacyCsv(string csv, string difficulty)
    {
        var table = new RankingTable();
        if (string.IsNullOrWhiteSpace(csv)) return table;
        foreach (var part in csv.Split(','))
        {
            if (int.TryParse(part.Trim(), out int score))
                table.Insert(new RankingEntry { initials = "---", score = score, difficulty = difficulty });
        }
        return table;
    }

    // Iniciais estilo arcade: 3 caracteres A-Z ou 0-9, completando com '-'.
    public static string SanitizeInitials(string raw)
    {
        var sb = new StringBuilder(3);
        if (!string.IsNullOrEmpty(raw))
        {
            foreach (char c in raw.ToUpperInvariant())
            {
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) sb.Append(c);
                if (sb.Length == 3) break;
            }
        }
        while (sb.Length < 3) sb.Append('-');
        return sb.ToString();
    }
}
