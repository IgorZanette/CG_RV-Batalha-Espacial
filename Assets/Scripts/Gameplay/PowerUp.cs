using TMPro;
using UnityEngine;

// Item que cai devagar e é coletado ao tocar na nave.
public class PowerUp : MonoBehaviour, IPoolable
{
    [SerializeField] float fallSpeed = 1.3f;
    [SerializeField] SpriteRenderer body;
    [SerializeField] TMP_Text label;
    [Tooltip("Ícones por tipo (Escudo, Tiro triplo, Vida extra). Sem ícone, usa a esfera colorida com letra.")]
    [SerializeField] Sprite[] icons;

    PowerUpType type;
    bool collected;
    float age;

    public PowerUpType Type => type;

    public void Setup(PowerUpType t)
    {
        type = t;
        Color color;
        string letter;
        switch (t)
        {
            case PowerUpType.Shield: color = new Color(0.35f, 0.75f, 1f); letter = "E"; break;
            case PowerUpType.TripleShot: color = new Color(1f, 0.75f, 0.25f); letter = "3"; break;
            default: color = new Color(0.4f, 1f, 0.5f); letter = "+"; break;
        }
        var icon = icons != null && (int)t < icons.Length ? icons[(int)t] : null;
        if (body != null)
        {
            if (icon != null) body.sprite = icon;
            body.color = icon != null ? Color.white : color;
        }
        if (label != null) label.text = icon != null ? "" : letter;
    }

    public void OnSpawned()
    {
        collected = false;
        age = 0f;
    }

    public void OnDespawned() { }

    void Update()
    {
        age += Time.deltaTime;
        var p = transform.position;
        p.y -= fallSpeed * Time.deltaTime;
        transform.position = p;
        float pulse = 1f + Mathf.Sin(age * 6f) * 0.08f;
        if (body != null) body.transform.localScale = Vector3.one * pulse;
        if (ScreenBounds.IsBelow(p, 0.5f)) Pools.Despawn(gameObject);
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (collected || !col.CompareTag("PlayerShipTag")) return;
        var player = col.GetComponent<PlayerControl>();
        if (player == null) return;
        collected = true;
        player.ApplyPowerUp(type);
        Pools.Despawn(gameObject);
    }
}
