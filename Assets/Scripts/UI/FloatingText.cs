using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Texto flutuante no mundo ("+50", "Escudo"): sobe e some. Mantém um pool próprio.
public class FloatingText : MonoBehaviour
{
    public static readonly Color ScoreColor = new Color(1f, 0.92f, 0.4f);
    public static readonly Color InfoColor = new Color(0.55f, 0.9f, 1f);
    public static readonly Color DangerColor = new Color(1f, 0.35f, 0.3f);

    static readonly List<FloatingText> pool = new List<FloatingText>();
    static Transform root;

    TextMeshPro tmp;
    float duration;
    float age;
    float rise;
    Color color;

    public static void Show(string text, Vector3 position, Color color, float duration = 0.8f, float size = 1f)
    {
        var ft = Get();
        ft.transform.position = new Vector3(position.x, position.y, -0.5f);
        ft.tmp.text = text;
        ft.tmp.fontSize = 4f * size;
        ft.color = color;
        ft.tmp.color = color;
        ft.duration = duration;
        ft.rise = 0.9f;
        ft.age = 0f;
        ft.gameObject.SetActive(true);
    }

    public static void ClearAll()
    {
        foreach (var ft in pool)
            if (ft != null) ft.gameObject.SetActive(false);
    }

    static FloatingText Get()
    {
        if (root == null)
        {
            pool.Clear();
            root = new GameObject("[FloatingText]").transform;
        }
        foreach (var ft in pool)
            if (ft != null && !ft.gameObject.activeSelf) return ft;

        var go = new GameObject("FloatingText");
        go.transform.SetParent(root, false);
        var t = go.AddComponent<TextMeshPro>();
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(10, 5, 25, 255);
        t.sortingLayerID = SortingLayer.NameToID("Effects");
        t.sortingOrder = 100;
        var created = go.AddComponent<FloatingText>();
        created.tmp = t;
        pool.Add(created);
        return created;
    }

    void Update()
    {
        // tempo real: o texto continua subindo durante o hit-stop
        if (TimeScaleController.IsPaused) return; // congela junto com o menu de pausa
        age += Time.unscaledDeltaTime;
        float t = age / duration;
        transform.position += Vector3.up * (rise * Time.unscaledDeltaTime / duration);
        var c = color;
        c.a = 1f - Mathf.Clamp01((t - 0.5f) * 2f);
        tmp.color = c;
        if (t >= 1f) gameObject.SetActive(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pool.Clear();
        root = null;
    }
}
