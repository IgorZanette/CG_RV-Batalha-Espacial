using UnityEngine;

// Perspectiva atmosférica: mistura a cor do sprite com a névoa conforme a distância (Z).
// FogColor muda ao longo da partida (AreaPalette).
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class AtmosphericTint : MonoBehaviour
{
    public static Color FogColor = new Color(0.55f, 0.62f, 0.75f);

    [SerializeField] Color baseColor = Color.white;
    [Tooltip("A partir desta distância (Z), 100% névoa")]
    [SerializeField] float maxFogDistance = 200f;
    [Tooltip("Quanto da névoa aplicar no máximo (0..1)")]
    [Range(0f, 1f)] [SerializeField] float maxFogAmount = 0.75f;

    SpriteRenderer sr;

    // Cor base antes da névoa (StageVisuals muda o tom do fundo por fase).
    public Color BaseColor { get => baseColor; set => baseColor = value; }

    void OnEnable() => sr = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        if (sr == null) return;
        // Só o que está atrás do plano de jogo (z > 0) recebe névoa
        float t = Mathf.Clamp01(transform.position.z / maxFogDistance) * maxFogAmount;
        var c = Color.Lerp(baseColor, FogColor, t);
        c.a = baseColor.a;
        sr.color = c;
    }
}
