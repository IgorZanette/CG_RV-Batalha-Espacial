using UnityEngine;

// Aplica o visual da fase: fundo, tom do fundo e filtro de cor (via AreaPalette).
// Os sprites de inimigos e do chefe são lidos direto da fase por EnemyControl e BossControl.
public class StageVisuals : MonoBehaviour
{
    [SerializeField] SpriteRenderer background;
    [Tooltip("Ícone do contador de abates; mostra a nave inimiga da fase")]
    [SerializeField] UnityEngine.UI.Image killCounterIcon;

    public static StageDefinition Current { get; private set; }

    public void Apply(StageDefinition stage)
    {
        Current = stage;
        if (stage == null) return;
        if (background != null)
        {
            if (stage.background != null) background.sprite = stage.background;
            if (background.TryGetComponent(out AtmosphericTint tint)) tint.BaseColor = stage.backgroundTint;
            else background.color = stage.backgroundTint;
        }
        AreaPalette.StageFilter = stage.colorFilter;
        if (killCounterIcon != null && stage.enemySprites != null && stage.enemySprites.Length > 0)
        {
            killCounterIcon.sprite = stage.enemySprites[0];
            killCounterIcon.preserveAspect = true;
        }
    }

    public static Sprite RandomEnemySprite()
    {
        var s = Current;
        if (s == null || s.enemySprites == null || s.enemySprites.Length == 0) return null;
        return s.enemySprites[Random.Range(0, s.enemySprites.Length)];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Current = null;
}
