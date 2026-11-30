using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ShopSlotButton : MonoBehaviour
{
    [SerializeField] private ShopManager shopManager;

    [SerializeField] private EquipmentSlot slot;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        button.onClick.AddListener(OnClicked);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(OnClicked);
    }

    private void OnClicked()
    {
        if (shopManager != null)
            shopManager.SelectSlot(slot);
    }
}