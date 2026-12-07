using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Loja de melhorias permanentes e naves. Tudo é salvo pelo ProgressManager.
public class ShopUI : MonoBehaviour
{
    [System.Serializable]
    public class UpgradeRow
    {
        public UpgradeType type;
        public TMP_Text label;
        public Button buyButton;
        public TMP_Text buyLabel;
    }

    [System.Serializable]
    public class ShipSlot
    {
        public Image image;
        public TMP_Text label;
        public Button button;
        public TMP_Text buttonLabel;
    }

    [SerializeField] TMP_Text coinsText;
    [SerializeField] UpgradeRow[] upgrades;
    [SerializeField] ShipSlot[] ships;
    [SerializeField] Sprite[] shipSprites;
    [SerializeField] Button backButton;
    [SerializeField] AudioSource buySound;

    void Awake()
    {
        foreach (var row in upgrades)
        {
            var type = row.type;
            if (row.buyButton != null) row.buyButton.onClick.AddListener(() => BuyUpgrade(type));
        }
        for (int i = 0; i < ships.Length; i++)
        {
            int index = i;
            if (ships[i].button != null) ships[i].button.onClick.AddListener(() => ShipClicked(index));
        }
        if (backButton != null) backButton.onClick.AddListener(() => GameManager.Instance.CloseShop());
    }

    void OnEnable()
    {
        ProgressManager.OnChanged += Refresh;
        Refresh();
        if (backButton != null) backButton.Select();
    }

    void OnDisable() => ProgressManager.OnChanged -= Refresh;

    void BuyUpgrade(UpgradeType type)
    {
        if (!ProgressionRules.TryBuyUpgrade(ProgressManager.Data, type)) return;
        PlayBuySound();
        ProgressManager.Save();
    }

    void ShipClicked(int index)
    {
        var data = ProgressManager.Data;
        if (data.OwnsShip(index))
        {
            if (ProgressionRules.SelectShip(data, index)) ProgressManager.Save();
        }
        else if (ProgressionRules.TryBuyShip(data, index))
        {
            PlayBuySound();
            ProgressManager.Save();
        }
    }

    void PlayBuySound()
    {
        if (buySound != null && buySound.clip != null) buySound.PlayOneShot(buySound.clip);
    }

    public void Refresh()
    {
        var data = ProgressManager.Data;
        if (coinsText != null) coinsText.text = $"Moedas: {data.coins}";

        foreach (var row in upgrades)
        {
            int level = data.GetLevel(row.type);
            int max = ProgressionRules.MaxLevel(row.type);
            int cost = ProgressionRules.UpgradeCost(row.type, level);
            string pips = new string('■', level) + new string('□', max - level);
            string detail = cost < 0 ? Describe(row.type, level) : "Próximo: " + Describe(row.type, level + 1);
            if (row.label != null) row.label.text = $"{ProgressionRules.DisplayName(row.type)}  {pips}\n<size=75%>{detail}</size>";
            if (row.buyButton != null) row.buyButton.interactable = cost >= 0 && data.coins >= cost;
            if (row.buyLabel != null) row.buyLabel.text = cost < 0 ? "Máx." : $"{cost}";
        }

        for (int i = 0; i < ships.Length; i++)
        {
            var slot = ships[i];
            bool exists = i < ProgressionRules.Ships.Length;
            if (slot.button != null) slot.button.gameObject.SetActive(exists);
            if (slot.image != null) slot.image.gameObject.SetActive(exists);
            if (slot.label != null) slot.label.gameObject.SetActive(exists);
            if (!exists) continue;

            var info = ProgressionRules.Ships[i];
            bool owned = data.OwnsShip(i);
            bool selected = owned && data.selectedShip == i;
            if (slot.image != null)
            {
                if (i < shipSprites.Length) slot.image.sprite = shipSprites[i];
                slot.image.color = owned ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
            if (slot.label != null) slot.label.text = $"{info.name}\n<size=75%>{info.perk}</size>";
            if (slot.buttonLabel != null) slot.buttonLabel.text = selected ? "Em uso" : owned ? "Usar" : $"{info.cost}";
            if (slot.button != null) slot.button.interactable = !selected && (owned || data.coins >= info.cost);
        }
    }

    static string Describe(UpgradeType type, int level)
    {
        switch (type)
        {
            case UpgradeType.MaxLives: return $"{ProgressionRules.MaxLives(level)} vidas por partida";
            case UpgradeType.FireRate: return $"-{level * 10}% de tempo entre tiros";
            default: return $"+{level * 8}% de velocidade";
        }
    }
}
