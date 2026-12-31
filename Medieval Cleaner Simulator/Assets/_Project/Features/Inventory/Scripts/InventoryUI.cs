using System;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 소지품 가방 화면. I 키로 열면 보기만 하고, 상점 상인과 거래하며 열면 물품을 팔 수 있다.
// I 키로 연 동안에는 이동과 청소를 멈추고 커서를 켠다. 상점에서는 상점이 이미 멈춰 두었다.
// 물품과 재화가 바뀔 때만 다시 그린다. 수량과 판매 판단은 InventoryManager와 StoreManager가 맡는다.
// 같은 프레임의 이동·도구 휠 입력보다 가방 키를 먼저 처리한다.
[DefaultExecutionOrder(-50)]
public sealed class InventoryUI : MonoBehaviour
{
    [Serializable]
    private sealed class Category
    {
        [SerializeField] internal Button button;
        [SerializeField] internal Image frame;
        // 전체 단추는 꺼 둔다
        [SerializeField] internal bool filters;
        [SerializeField] internal EItemKind kind;
    }

    private const int None = -1;

    [Header("플레이어")]
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private ShopScreen shop;

    [Header("화면")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Text titleText;
    [SerializeField] private Text goldText;
    [SerializeField] private Text silverText;
    [SerializeField] private Text capacityText;
    [SerializeField] private RectTransform capacityFill;
    [SerializeField] private Category[] categories;
    [SerializeField] private Sprite normalTab;
    [SerializeField] private Sprite selectedTab;
    [SerializeField] private InventorySlotUI[] slots;
    [SerializeField] private InventoryDetailUI detail;
    [SerializeField] private InventoryTooltipUI tooltip;
    [SerializeField] private InventorySellPopup sellPopup;

    [Header("안내 문구")]
    [SerializeField] private GameObject notice;
    [SerializeField] private Text noticeText;
    [SerializeField, Min(0.5f)] private float noticeSeconds = 2.5f;

    private readonly SerialDisposable controlReturn = new SerialDisposable();
    private readonly SerialDisposable noticeTimer = new SerialDisposable();
    // 화면의 각 칸이 보여 주는 가방 칸 번호. 분류를 고르면 해당 물품을 앞에서부터 채운다
    private int[] shown;
    private InventoryManager inventory;
    private StoreManager store;
    private UserManager user;
    private Category current;
    private int selected = None;
    private bool selling;
    private bool ownsInput;
    private int visibleCount;
    private InventorySlotUI selectedView;
    private InventorySlotUI hoveredView;

    public bool IsOpen => panel.activeSelf;

    private void Start()
    {
        inventory = InventoryManager.Instance;
        store = StoreManager.Instance;
        user = UserManager.Instance;
        shown = new int[slots.Length];
        current = categories[0];
        foreach (Category category in categories)
        {
            category.button.OnClickAsObservable().Subscribe(_ => ShowCategory(category)).AddTo(this);
        }
        foreach (InventorySlotUI slot in slots)
        {
            slot.Clicked.Subscribe(Select).AddTo(this);
            slot.Hovered.Subscribe(_hover => ShowTooltip(_hover.Slot, _hover.Inside)).AddTo(this);
        }
        closeButton.OnClickAsObservable().Subscribe(_ => Back()).AddTo(this);
        detail.SellClicked.Subscribe(_ => AskSale()).AddTo(this);
        sellPopup.Confirmed.Subscribe(_sale => Sell(_sale.Slot, _sale.ItemId)).AddTo(this);
        user.Changed.Where(_ => IsOpen).Subscribe(_ => Refresh()).AddTo(this);
        inventory.Rejected.Subscribe(ShowNotice).AddTo(this);
        shop.BagRequested.Where(_ => isActiveAndEnabled && !IsOpen && !ownsInput).Subscribe(_ => OpenForSale()).AddTo(this);
    }

    private void OnDisable()
    {
        controlReturn.Disposable = null;
        if (!ownsInput)
        {
            return;
        }
        HidePanel();
        ReturnControls();
    }

    private void OnDestroy()
    {
        controlReturn.Dispose();
        noticeTimer.Dispose();
    }

    private void Update()
    {
        // 다른 화면의 지연된 조작 복귀가 겹쳐도 팝업 아래에서 움직이거나 휠을 열 수 없다.
        if (IsOpen && selling && !shop.IsOpen)
        {
            Close();
            return;
        }
        if (IsOpen || shop.IsOpen)
        {
            BlockPlayerInput();
        }
        Keyboard keys = Keyboard.current;
        if (keys == null)
        {
            return;
        }
        bool toggle = GameControls.Down(GameAction.Inventory);
        if (!IsOpen)
        {
            if (toggle && CanOpen())
            {
                Open();
            }
            return;
        }
        if ((toggle && GameControls.AllowsMenuShortcut(GameAction.Inventory)) || keys.escapeKey.wasPressedThisFrame)
        {
            Back();
        }
    }

    // 상점, 의뢰서, 일시정지, 이동 연출은 모두 조작을 꺼 두므로 그때는 열지 않는다
    private bool CanOpen()
    {
        return !ownsInput && !shop.IsOpen && movement.enabled && hands.CanOpenScreen;
    }

    private void BlockPlayerInput()
    {
        if (movement.enabled)
        {
            movement.enabled = false;
        }
        if (hands.enabled)
        {
            hands.enabled = false;
        }
    }

    private void Open()
    {
        BlockPlayerInput();
        Show(false);
    }

    // 상점 화면은 뒤에 그대로 두고 가방만 입력을 받는다
    private void OpenForSale()
    {
        BlockPlayerInput();
        shop.Covered = true;
        Show(true);
    }

    private void Show(bool _selling)
    {
        ownsInput = true;
        selling = _selling;
        titleText.text = selling ? "소지품 가방 · 판매" : "소지품 가방";
        selected = None;
        selectedView = null;
        detail.SetSelling(selling);
        sellPopup.Close();
        tooltip.Hide();
        panel.SetActive(true);
        ShowCategory(categories[0]);
    }

    private void Back()
    {
        if (sellPopup.IsOpen)
        {
            sellPopup.Close();
            return;
        }
        Close();
    }

    // 화면을 닫은 Esc가 일시정지 메뉴를 열거나 상점까지 닫지 않도록 다음 프레임에 되돌린다
    private void Close()
    {
        if (!IsOpen)
        {
            return;
        }
        HidePanel();
        controlReturn.Disposable = Observable.NextFrame().Subscribe(_ => ReturnControls());
    }

    private void HidePanel()
    {
        sellPopup.Close();
        noticeTimer.Disposable = null;
        notice.SetActive(false);
        hoveredView = null;
        tooltip.Hide();
        panel.SetActive(false);
    }

    private void ReturnControls()
    {
        if (!ownsInput)
        {
            return;
        }
        ownsInput = false;
        if (selling)
        {
            if (shop != null)
            {
                shop.Covered = false;
            }
            return;
        }
        if (shop != null && !shop.IsOpen && hands != null && movement != null && gameObject.scene.isLoaded)
        {
            hands.enabled = true;
            movement.enabled = true;
        }
    }

    private void ShowCategory(Category _category)
    {
        if (sellPopup.IsOpen)
        {
            return;
        }
        current = _category;
        foreach (Category category in categories)
        {
            category.frame.sprite = category == _category ? selectedTab : normalTab;
        }
        Refresh();
    }

    private void Refresh()
    {
        goldText.text = "금화  " + user.Gold;
        silverText.text = "은화  " + user.Silver;
        int used = inventory.Used;
        capacityText.text = $"보관 공간   {used} / {inventory.Capacity}";
        capacityFill.anchorMax = new Vector2((float)used / inventory.Capacity, 1f);

        // 전체 탭은 빈칸을 보존하고, 분류 탭에서만 일치하는 항목을 앞으로 모은다.
        int next = 0;
        visibleCount = 0;
        selectedView = null;
        for (int index = 0; index < inventory.Capacity; index++)
        {
            InventorySlot slot = inventory.SlotAt(index);
            InventoryItemData data = slot.IsEmpty ? null : inventory.DataOf(slot.ItemId);
            if (current.filters && (data == null || data.ItemType != current.kind))
            {
                continue;
            }
            if (data != null)
            {
                visibleCount++;
            }
            bool chosen = data != null && selected == index;
            if (chosen)
            {
                selectedView = slots[next];
            }
            shown[next] = data == null ? None : index;
            slots[next].Show(data, slot.Count, chosen);
            next++;
        }
        for (; next < slots.Length; next++)
        {
            shown[next] = None;
            slots[next].Show(null, 0, false);
        }
        if (selectedView == null)
        {
            selected = None;
        }
        if (sellPopup.IsOpen && (selected == None || !sellPopup.Matches(selected, inventory.SlotAt(selected).ItemId)))
        {
            sellPopup.Close();
        }
        RefreshDetail();
        if (hoveredView != null)
        {
            ShowTooltip(hoveredView, true);
        }
    }

    private void RefreshDetail()
    {
        if (selected == None)
        {
            string hint = selling ? "판매할 물품을 선택하세요" : "물품을 선택하면\n자세한 내용이 표시됩니다";
            if (visibleCount == 0)
            {
                hint = current.filters ? "이 분류에 물품이 없습니다" : "가방이 비어 있습니다";
            }
            detail.Clear(hint);
            return;
        }
        InventorySlot item = inventory.SlotAt(selected);
        detail.Show(inventory.DataOf(item.ItemId), item.Count, selling && store.CanSell(item.ItemId));
    }

    private void Select(InventorySlotUI _slot)
    {
        int index = shown[Array.IndexOf(slots, _slot)];
        if (!IsOpen || index == None || index == selected || sellPopup.IsOpen)
        {
            return;
        }
        selectedView?.SetSelected(false);
        selected = index;
        selectedView = _slot;
        selectedView.SetSelected(true);
        RefreshDetail();
    }

    private void ShowTooltip(InventorySlotUI _slot, bool _inside)
    {
        hoveredView = _inside ? _slot : null;
        int index = shown[Array.IndexOf(slots, _slot)];
        if (!_inside || index == None || sellPopup.IsOpen)
        {
            tooltip.Hide();
            return;
        }
        tooltip.Show(inventory.DataOf(inventory.SlotAt(index).ItemId).ItemName);
    }

    private void AskSale()
    {
        if (IsOpen && selling && shop.IsOpen && shop.Covered && selected != None && !sellPopup.IsOpen && store.CanSell(inventory.SlotAt(selected).ItemId))
        {
            tooltip.Hide();
            sellPopup.Open(selected, inventory.DataOf(inventory.SlotAt(selected).ItemId));
        }
    }

    private void Sell(int _slot, string _itemId)
    {
        ItemDef item = EconomyCatalog.Items[_itemId];
        (int gold, int silver) = StoreManager.SaleValue(item);
        bool sold = store.SellSlot(_slot, _itemId);
        ShowNotice(sold ? $"{item.Name} 판매 · {ShopItemCard.PriceLabel(gold, silver)} 획득" : "판매하지 못했습니다.");
    }

    private void ShowNotice(string _message)
    {
        noticeText.text = user.SavePending ? _message + " · 저장 대기" : _message;
        notice.SetActive(true);
        noticeTimer.Disposable = Observable.Timer(TimeSpan.FromSeconds(noticeSeconds), Scheduler.MainThreadIgnoreTimeScale).Subscribe(_ => notice.SetActive(false));
    }
}
