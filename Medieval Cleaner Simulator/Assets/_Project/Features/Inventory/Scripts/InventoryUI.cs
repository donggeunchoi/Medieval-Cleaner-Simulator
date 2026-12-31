using System;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 소지품 가방 화면. I 키로 열면 보기만 하고, 상점 상인과 거래하며 열면 물품을 팔 수 있다.
// I 키로 연 동안에는 이동과 청소를 멈추고 커서를 켠다. 상점에서는 상점이 이미 멈춰 두었다.
// 물품과 재화가 바뀔 때만 다시 그린다. 수량과 판매 판단은 InventoryManager와 StoreManager가 맡는다.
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
    [SerializeField] private Text goldText;
    [SerializeField] private Text silverText;
    [SerializeField] private Text capacityText;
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

    private readonly SerialDisposable noticeTimer = new SerialDisposable();
    // 화면의 각 칸이 보여 주는 가방 칸 번호. 분류를 고르면 해당 물품을 앞에서부터 채운다
    private int[] shown;
    private InventoryManager inventory;
    private StoreManager store;
    private UserManager user;
    private Category current;
    private int selected = None;
    private bool selling;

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
        closeButton.OnClickAsObservable().Subscribe(_ => Close()).AddTo(this);
        detail.SellClicked.Subscribe(_ => AskSale()).AddTo(this);
        sellPopup.Confirmed.Subscribe(_sale => Sell(_sale.Slot, _sale.ItemId)).AddTo(this);
        user.Changed.Where(_ => IsOpen).Subscribe(_ => Refresh()).AddTo(this);
        inventory.Rejected.Subscribe(ShowNotice).AddTo(this);
        shop.BagRequested.Where(_ => !IsOpen).Subscribe(_ => OpenForSale()).AddTo(this);
    }

    private void OnDestroy()
    {
        noticeTimer.Dispose();
    }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null)
        {
            return;
        }
        bool toggle = keys.iKey.wasPressedThisFrame;
        if (!IsOpen)
        {
            if (toggle && CanOpen())
            {
                Open();
            }
            return;
        }
        if (toggle)
        {
            Close();
        }
        else if (keys.escapeKey.wasPressedThisFrame)
        {
            Back();
        }
    }

    // 상점, 의뢰서, 일시정지, 이동 연출은 모두 조작을 꺼 두므로 그때는 열지 않는다
    private bool CanOpen()
    {
        return movement.enabled && hands.CanOpenScreen;
    }

    private void Open()
    {
        movement.enabled = false;
        hands.enabled = false;
        Show(false);
    }

    // 상점 화면은 뒤에 그대로 두고 Esc만 가방이 받는다
    private void OpenForSale()
    {
        shop.Covered = true;
        Show(true);
    }

    private void Show(bool _selling)
    {
        selling = _selling;
        selected = None;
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
        sellPopup.Close();
        tooltip.Hide();
        panel.SetActive(false);
        Observable.NextFrame().Subscribe(_ => ReturnControls()).AddTo(this);
    }

    private void ReturnControls()
    {
        if (selling)
        {
            shop.Covered = false;
            return;
        }
        hands.enabled = true;
        movement.enabled = true;
    }

    private void ShowCategory(Category _category)
    {
        current = _category;
        foreach (Category category in categories)
        {
            category.frame.sprite = category == _category ? selectedTab : normalTab;
        }
        if (selected != None && !Matches(selected))
        {
            selected = None;
        }
        Refresh();
    }

    private bool Matches(int _index)
    {
        InventorySlot slot = inventory.SlotAt(_index);
        return !current.filters || (!slot.IsEmpty && inventory.DataOf(slot.ItemId).ItemType == current.kind);
    }

    private void Refresh()
    {
        if (selected != None && inventory.SlotAt(selected).IsEmpty)
        {
            selected = None;
        }
        goldText.text = "금화  " + user.Gold;
        silverText.text = "은화  " + user.Silver;
        capacityText.text = $"보관 공간   {inventory.Used} / {inventory.Capacity}";
        int[] matching = Enumerable.Range(0, inventory.Capacity).Where(Matches).ToArray();
        for (int i = 0; i < slots.Length; i++)
        {
            shown[i] = i < matching.Length ? matching[i] : None;
            InventorySlot slot = shown[i] == None ? default : inventory.SlotAt(shown[i]);
            slots[i].Show(slot.IsEmpty ? null : inventory.DataOf(slot.ItemId), slot.Count, shown[i] != None && shown[i] == selected);
        }
        if (selected == None)
        {
            detail.Clear();
            return;
        }
        InventorySlot item = inventory.SlotAt(selected);
        detail.Show(inventory.DataOf(item.ItemId), item.Count, selling && store.CanSell(item.ItemId));
    }

    private void Select(InventorySlotUI _slot)
    {
        int index = shown[Array.IndexOf(slots, _slot)];
        selected = index == None || inventory.SlotAt(index).IsEmpty ? None : index;
        Refresh();
    }

    private void ShowTooltip(InventorySlotUI _slot, bool _inside)
    {
        int index = shown[Array.IndexOf(slots, _slot)];
        if (!_inside || index == None || inventory.SlotAt(index).IsEmpty)
        {
            tooltip.Hide();
            return;
        }
        tooltip.Show(inventory.DataOf(inventory.SlotAt(index).ItemId).ItemName, _slot.transform);
    }

    private void AskSale()
    {
        if (selling && selected != None && !sellPopup.IsOpen && store.CanSell(inventory.SlotAt(selected).ItemId))
        {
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
        noticeText.text = _message;
        notice.SetActive(true);
        noticeTimer.Disposable = Observable.Timer(TimeSpan.FromSeconds(noticeSeconds), Scheduler.MainThreadIgnoreTimeScale).Subscribe(_ => notice.SetActive(false));
    }
}
