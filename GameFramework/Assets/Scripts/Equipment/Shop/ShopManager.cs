using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("Shop Inventory")]
    [SerializeField] private EquipmentData[] shopItems;

    [Header("Item List")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private ShopItemUI itemPrefab;

    [Header("Shop Information")]
    [SerializeField] private TMP_Text currencyText;
    [SerializeField] private TMP_Text selectedSlotText;
    [SerializeField] private TMP_Text messageText;

    [Header("Initial Selection")]
    [SerializeField]
    private EquipmentSlot selectedSlot =
        EquipmentSlot.RightArm;

    private readonly List<ShopItemUI> spawnedItems = new();

    private void Start()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;

        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.OnEquipmentChanged += HandleEquipmentChanged;

        RebuildItemList();
        RefreshShop();
    }

    private void OnDestroy()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;

        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.OnEquipmentChanged -= HandleEquipmentChanged;
    }

    private void HandleCurrencyChanged(int amount)
    {
        RefreshShop();
    }

    private void HandleEquipmentChanged()
    {
        RefreshShop();
    }

    // =====================================
    // Slot Selection
    // =====================================

    public void SelectSlot(EquipmentSlot slot)
    {
        selectedSlot = slot;

        RebuildItemList();
        RefreshShop();

        SetMessage($"{GetSlotName(slot)} 장비 목록");
    }

    private string GetSlotName(EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.Head: return "머리";
            case EquipmentSlot.Body: return "몸통";
            case EquipmentSlot.LeftArm: return "왼팔";
            case EquipmentSlot.RightArm: return "오른팔";
            case EquipmentSlot.LeftLeg: return "왼다리";
            case EquipmentSlot.RightLeg: return "오른다리";
            default: return "장비";
        }
    }

    // =====================================
    // Create Item List
    // =====================================

    private void RebuildItemList()
    {
        if (contentRoot == null || itemPrefab == null)
        {
            Debug.LogError("[ShopManager] Content 또는 ItemPrefab이 없습니다.");
            return;
        }

        foreach (Transform child in contentRoot)
            Destroy(child.gameObject);

        spawnedItems.Clear();

        foreach (EquipmentData data in shopItems)
        {
            if (data == null)
                continue;

            // 선택한 부위의 장비만 표시
            if (data.Slot != selectedSlot)
                continue;

            ShopItemUI item = Instantiate(itemPrefab, contentRoot);

            item.Bind(data, this);

            spawnedItems.Add(item);
        }

        if (spawnedItems.Count == 0)
            SetMessage("판매 중인 장비가 없습니다.");
    }

    // =====================================
    // Purchase
    // =====================================

    public void TryPurchase(EquipmentData data)
    {
        if (data == null)
            return;

        if (RunManager.Instance == null ||
            EquipmentManager.Instance == null)
        {
            SetMessage("게임 매니저를 찾을 수 없습니다.");
            return;
        }

        EquipmentData current =
            EquipmentManager.Instance.GetEquipped(data.Slot);

        if (current == data)
        {
            SetMessage("이미 장착 중인 장비입니다.");
            return;
        }

        // 재화 소비
        if (!RunManager.Instance.TrySpendCurrency(data.Price))
        {
            SetMessage("재화가 부족합니다.");
            return;
        }

        // 구매한 장비 즉시 장착
        bool success = EquipmentManager.Instance.TryEquip(data);

        if (!success)
        {
            // 장착 실패 시 재화 반환
            RunManager.Instance.AddCurrency(data.Price);

            SetMessage("장비 장착에 실패했습니다.");
            return;
        }

        SetMessage($"{data.EquipmentName} 구매 및 장착 완료!");

        Debug.Log($"[상점] 구매 완료: {data.EquipmentName}");

        RefreshShop();
    }

    // =====================================
    // UI Refresh
    // =====================================

    private void RefreshShop(int unused = 0)
    {
        if (currencyText != null && RunManager.Instance != null)
        {
            currencyText.text =
                $"보유 재화: {RunManager.Instance.RunCurrency}";
        }

        if (selectedSlotText != null)
        {
            selectedSlotText.text = GetSlotName(selectedSlot);
        }

        foreach (ShopItemUI item in spawnedItems)
        {
            if (item != null)
                item.Refresh();
        }
    }

    private void SetMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;

        Debug.Log($"[Shop] {message}");
    }

    // =====================================
    // Finish Shopping
    // =====================================

    public void FinishShopping()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnShopFinished();
    }
}