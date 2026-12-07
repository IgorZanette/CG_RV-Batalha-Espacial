using TMPro;
using UnityEngine;

// Contador de abates "3/5". Ao atingir a meta, além da cor, mostra um "OK"
// (cor sozinha não serve para daltônicos).
public class KillCounterUI : MonoBehaviour
{
    [SerializeField] TMP_Text countText;
    [SerializeField] TMP_Text requiredText;
    [SerializeField] Color pendingColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] Color doneColor = new Color(0.35f, 1f, 0.45f);

    void OnEnable() => GameEvents.OnKillsChanged += Refresh;
    void OnDisable() => GameEvents.OnKillsChanged -= Refresh;

    void Start()
    {
        var session = GameSession.Instance;
        if (session != null) Refresh(session.Kills, session.KillsRequired);
    }

    void Refresh(int kills, int required)
    {
        bool done = kills >= required;
        if (countText != null)
        {
            countText.text = kills.ToString();
            countText.color = done ? doneColor : pendingColor;
        }
        if (requiredText != null)
        {
            requiredText.text = done ? $"/ {required} OK" : $"/ {required}";
            requiredText.color = done ? doneColor : Color.white;
        }
    }
}
