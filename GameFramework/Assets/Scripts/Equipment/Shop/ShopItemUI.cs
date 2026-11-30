using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button purchaseButton;
    [SerializeField] private TMP_Text buttonText;

    private EquipmentData equipmentData;
    private ShopManager shopManager;

    public void Bind(EquipmentData data, ShopManager manager)
    {
        equipmentData = data;
        shopManager = manager;

        nameText.text = data.EquipmentName;
        descriptionText.text = data.Description;
        priceText.text = $"{data.Price} 재화";

        if (iconImage != null)
        {
            iconImage.sprite = data.Icon;
            iconImage.enabled = data.Icon != null;
            iconImage.preserveAspect = true;
        }

        purchaseButton.onClick.RemoveAllListeners();
        purchaseButton.onClick.AddListener(OnPurchaseClicked);

        Refresh();
    }

    private void OnPurchaseClicked()
    {
        if (shopManager != null && equipmentData != null)
            shopManager.TryPurchase(equipmentData);
    }

    public void Refresh()
    {
        if (equipmentData == null || purchaseButton == null)
            return;

        bool isEquipped =
            EquipmentManager.Instance != null &&
            EquipmentManager.Instance.GetEquipped(equipmentData.Slot)
            == equipmentData;

        bool canAfford =
            RunManager.Instance != null &&
            RunManager.Instance.RunCurrency >= equipmentData.Price;

        purchaseButton.interactable = !isEquipped && canAfford;

        if (buttonText != null)
        {
            buttonText.text = isEquipped
                ? "장착 중"
                : canAfford ? "구매" : "재화 부족";
        }
    }
}