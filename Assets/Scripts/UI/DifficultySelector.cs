using UnityEngine;
using UnityEngine.UI;

// Botões de dificuldade no painel de configurações. Usa o DifficultyManager
// como única fonte da dificuldade atual (antes havia dois enums).
public class DifficultySelector : MonoBehaviour
{
    public Button normalButton;
    public Button hardButton;

    public Color selectedColor = Color.yellow;
    public Color unselectedColor = Color.white;

    void OnEnable() => UpdateButtonColors();

    public void SelectNormal()
    {
        DifficultyManager.Select(DifficultyManager.Difficulty.Normal);
        UpdateButtonColors();
    }

    public void SelectHard()
    {
        DifficultyManager.Select(DifficultyManager.Difficulty.Hard);
        UpdateButtonColors();
    }

    void UpdateButtonColors()
    {
        bool hard = DifficultyManager.CurrentDifficulty == DifficultyManager.Difficulty.Hard;
        if (normalButton != null) normalButton.image.color = hard ? unselectedColor : selectedColor;
        if (hardButton != null) hardButton.image.color = hard ? selectedColor : unselectedColor;
    }
}
