
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("Shop UI")]
    [SerializeField] private GameObject shopPanel;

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

    private bool isShopOpen;

    // =====================================
    // Initialization
    // =====================================

    private void Awake()
    {
        // 상점 UI를 처음에는 숨김
        if (shopPanel != null)
            shopPanel.SetActive(false);
    }

    private void Start()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;

        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.OnEquipmentChanged += HandleEquipmentChanged;

        RebuildItemList();
        RefreshShop();

        // 상점 씬 진입 시 자동으로 상점 열기
        OpenShop();
    }

    private void OnDestroy()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;

        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.OnEquipmentChanged -= HandleEquipmentChanged;

        // 상점이 열린 상태에서 씬이 바뀌어도 시간 복구
        if (isShopOpen)
            Time.timeScale = 1f;
    }

    // =====================================
    // Open / Close Shop
    // =====================================

    public void OpenShop()
    {
        if (shopPanel == null)
        {
            Debug.LogError("[ShopManager] ShopPanel이 연결되지 않았습니다.");
            return;
        }

        shopPanel.SetActive(true);

        Time.timeScale = 0f;

        isShopOpen = true;

        Debug.Log("[ShopManager] 상점 오픈!");
    }

    public void FinishShopping()
    {
        if (!isShopOpen)
            return;

        isShopOpen = false;

        // 반드시 씬 이동 전에 시간 복구
        Time.timeScale = 1f;

        shopPanel.SetActive(false);

        if (RunManager.Instance != null)
        {
            RunManager.Instance.OnShopFinished();
        }
        else
        {
            Debug.LogError("[ShopManager] RunManager를 찾을 수 없습니다.");
        }
    }

    // =====================================
    // Event
    // =====================================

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

        if (!RunManager.Instance.TrySpendCurrency(data.Price))
        {
            SetMessage("재화가 부족합니다.");
            return;
        }

        bool success = EquipmentManager.Instance.TryEquip(data);

        if (!success)
        {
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
}
