using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Troca a paleta ao longo da partida (azul-acinzentado -> âmbar -> vermelho perto do fim),
// reforçando o timer sem precisar de texto: cor da névoa, luz global e filtro de cor.
public class AreaPalette : MonoBehaviour
{
    [System.Serializable]
    public struct Area
    {
        public Color fog;
        public Color light;
        public Color colorFilter;
    }

    [SerializeField] GameTimer timer;
    [SerializeField] Light2D globalLight;
    [SerializeField] Volume volume;
    [SerializeField] float transitionSpeed = 0.5f;
    [SerializeField] Area[] areas =
    {
        new Area { fog = new Color(0.45f, 0.52f, 0.70f), light = new Color(0.78f, 0.84f, 1.00f), colorFilter = new Color(0.92f, 0.95f, 1.00f) },
        new Area { fog = new Color(0.70f, 0.55f, 0.40f), light = new Color(1.00f, 0.88f, 0.70f), colorFilter = new Color(1.00f, 0.95f, 0.86f) },
        new Area { fog = new Color(0.65f, 0.30f, 0.30f), light = new Color(1.00f, 0.70f, 0.65f), colorFilter = new Color(1.00f, 0.86f, 0.84f) },
    };

    // Filtro da fase atual (StageVisuals), multiplicado pela paleta da área.
    public static Color StageFilter = Color.white;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => StageFilter = Color.white;

    ColorAdjustments colorAdjustments;
    float shownProgress;

    void Start()
    {
        if (volume != null && volume.profile != null) volume.profile.TryGet(out colorAdjustments);
        Apply(0f);
    }

    void Update()
    {
        float target = timer != null && timer.IsRunning ? timer.Progress : (timer != null && timer.Elapsed > 0f ? shownProgress : 0f);
        shownProgress = Mathf.MoveTowards(shownProgress, target, transitionSpeed * Time.unscaledDeltaTime);
        Apply(shownProgress);
    }

    void Apply(float progress)
    {
        if (areas == null || areas.Length == 0) return;
        float scaled = progress * (areas.Length - 1);
        int i = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, areas.Length - 1);
        int j = Mathf.Min(i + 1, areas.Length - 1);
        float t = scaled - i;

        AtmosphericTint.FogColor = Color.Lerp(areas[i].fog, areas[j].fog, t);
        if (globalLight != null) globalLight.color = Color.Lerp(areas[i].light, areas[j].light, t);
        if (colorAdjustments != null) colorAdjustments.colorFilter.value = Color.Lerp(areas[i].colorFilter, areas[j].colorFilter, t) * StageFilter;
    }
}
