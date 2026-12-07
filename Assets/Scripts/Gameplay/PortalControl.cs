using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// O portal nasce trancado (cinza, com "3/5") e só ativa ao atingir os abates exigidos.
// Tocar nele trancado não faz nada além de mostrar quantos abates faltam (G3 do plano).
public class PortalControl : MonoBehaviour, IPoolable
{
    [SerializeField] TMP_Text label;
    [SerializeField] Light2D glow;
    [SerializeField] Color lockedColor = new Color(0.45f, 0.45f, 0.55f, 0.85f);
    [SerializeField] Color lockedLabelColor = new Color(1f, 0.55f, 0.55f);
    [SerializeField] Color unlockedLabelColor = new Color(0.55f, 1f, 0.65f);

    SpriteRenderer sr;
    Animator anim;
    bool unlocked;
    bool entered;
    float hintCooldown;

    public bool Unlocked => unlocked;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        if (label != null)
        {
            // contorno aplicado em runtime (no Editor isso criaria uma cópia do material no prefab)
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(10, 5, 25, 255);
        }
    }

    void OnEnable() => GameEvents.OnKillsChanged += Refresh;
    void OnDisable() => GameEvents.OnKillsChanged -= Refresh;

    public void OnSpawned()
    {
        entered = false;
        hintCooldown = 0f;
        var session = GameSession.Instance;
        Refresh(session != null ? session.Kills : 0, session != null ? session.KillsRequired : 5);
    }

    public void OnDespawned() { }

    void Refresh(int kills, int required)
    {
        bool wasUnlocked = unlocked;
        unlocked = kills >= required;
        if (sr != null) sr.color = unlocked ? Color.white : lockedColor;
        if (anim != null) anim.speed = unlocked ? 1f : 0.25f;
        if (glow != null) glow.intensity = unlocked ? 1.6f : 0.3f;
        if (label != null)
        {
            label.text = unlocked ? "ENTRE!" : $"{Mathf.Min(kills, required)}/{required}";
            label.color = unlocked ? unlockedLabelColor : lockedLabelColor;
        }
        if (unlocked && !wasUnlocked && isActiveAndEnabled)
            FloatingText.Show("Portal liberado!", transform.position + Vector3.up * 0.8f, unlockedLabelColor, 1.2f);
    }

    void Update()
    {
        if (hintCooldown > 0f) hintCooldown -= Time.deltaTime;
    }

    // Stay (e não Enter): se o 5º abate acontecer com a nave já dentro do portal, ela entra.
    void OnTriggerStay2D(Collider2D col)
    {
        if (entered || !col.CompareTag("PlayerShipTag")) return;

        if (!unlocked)
        {
            if (hintCooldown <= 0f)
            {
                hintCooldown = 2f;
                var session = GameSession.Instance;
                int missing = session != null ? session.KillsRequired - session.Kills : 0;
                FloatingText.Show(missing == 1 ? "Falta 1 abate" : $"Faltam {missing} abates", transform.position + Vector3.up * 0.8f, lockedLabelColor);
            }
            return;
        }

        entered = true;
        GameEvents.PortalEntered();
    }
}
