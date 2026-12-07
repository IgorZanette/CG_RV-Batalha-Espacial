using UnityEngine;
using UnityEngine.UI;

// Liga os toggles do painel de configurações às preferências de acessibilidade.
public class AccessibilityToggles : MonoBehaviour
{
    [SerializeField] Toggle screenShakeToggle;
    [SerializeField] Toggle reduceFlashingToggle;

    void Awake()
    {
        if (screenShakeToggle != null) screenShakeToggle.onValueChanged.AddListener(v => AccessibilitySettings.ScreenShake = v);
        if (reduceFlashingToggle != null) reduceFlashingToggle.onValueChanged.AddListener(v => AccessibilitySettings.ReduceFlashing = v);
    }

    void OnEnable()
    {
        if (screenShakeToggle != null) screenShakeToggle.SetIsOnWithoutNotify(AccessibilitySettings.ScreenShake);
        if (reduceFlashingToggle != null) reduceFlashingToggle.SetIsOnWithoutNotify(AccessibilitySettings.ReduceFlashing);
    }
}
