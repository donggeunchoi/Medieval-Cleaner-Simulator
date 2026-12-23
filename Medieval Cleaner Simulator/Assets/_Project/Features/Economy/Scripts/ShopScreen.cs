using System;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 도구 상점 화면. 구매 가능 여부와 거부 사유는 StoreManager가 판단하고 이 화면은 결과만 보여 준다.
// 여는 쪽은 Open을 호출하고, 플레이어 입력 차단과 커서 표시도 여는 쪽이 맡는다.
public sealed class ShopScreen : MonoBehaviour
{
    [Serializable]
    private sealed class Tab
    {
        [SerializeField] private Button button;
        [SerializeField] private Image frame;
        [SerializeField] private GameObject page;
        [SerializeField] private ShopItemCard[] cards;

        public Button Button => button;
        public Image Frame => frame;
        public GameObject Page => page;
        public ShopItemCard[] Cards => cards;
    }

    private static readonly Color InfoColor = new Color32(0xDA, 0xC9, 0xA9, 0xFF);
    private static readonly Color SuccessColor = new Color32(0xF5, 0xC6, 0x6D, 0xFF);
    private static readonly Color BlockedColor = new Color32(0xF0, 0x8A, 0x6A, 0xFF);

    [SerializeField] private GameObject content;
    [SerializeField] private Button closeButton;

    [Header("상단 정보")]
    [SerializeField] private Text goldText;
    [SerializeField] private Text silverText;
    [SerializeField] private Text reputationText;
    [SerializeField] private Text dayText;

    [Header("상품 목록")]
    [SerializeField] private Tab[] tabs;
    [SerializeField] private Sprite normalTab;
    [SerializeField] private Sprite selectedTab;

    [Header("상품 상세")]
    [SerializeField] private Image detailIcon;
    [SerializeField] private Text detailName;
    [SerializeField] private Text detailEffect;
    [SerializeField] private Text priceText;
    [SerializeField] private Text ownedText;
    [SerializeField] private Text balanceLabel;
    [SerializeField] private Text balanceText;
    [SerializeField] private Text depotText;
    [SerializeField] private Text messageText;
    [SerializeField] private Button buyButton;
    [SerializeField] private Text buyLabel;

    private readonly Subject<Unit> closed = new Subject<Unit>();
    private StoreManager store;
    private UserManager user;
    private ShopItemCard selected;

    public bool IsOpen => content.activeSelf;
    public IObservable<Unit> Closed => closed;

    private void Start()
    {
        store = StoreManager.Instance;
        user = UserManager.Instance;
        foreach (Tab tab in tabs)
        {
            tab.Button.OnClickAsObservable().Subscribe(_ => ShowTab(tab)).AddTo(this);
            foreach (ShopItemCard card in tab.Cards)
            {
                card.Clicked.Subscribe(_ => Select(card)).AddTo(this);
            }
        }
        buyButton.OnClickAsObservable().Subscribe(_ => Buy()).AddTo(this);
        closeButton.OnClickAsObservable().Subscribe(_ => Close()).AddTo(this);
        UIManager.BindReward(user, () => reputationText.text = "평판  " + user.GetReputation()).AddTo(this);
        store.Changed.Subscribe(_ => Refresh()).AddTo(this);
        ShowTab(tabs[0]);
    }

    private void Update()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void OnDestroy()
    {
        closed.Dispose();
    }

    public void Open()
    {
        content.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }
        content.SetActive(false);
        closed.OnNext(Unit.Default);
    }

    private void ShowTab(Tab _tab)
    {
        foreach (Tab tab in tabs)
        {
            tab.Page.SetActive(tab == _tab);
            tab.Frame.sprite = tab == _tab ? selectedTab : normalTab;
        }
        Select(_tab.Cards[0]);
    }

    private void Select(ShopItemCard _card)
    {
        selected = _card;
        Refresh();
    }

    private void Buy()
    {
        PurchaseResult result = store.Purchase(selected.ItemId);
        // 구매 직후에는 다음 구매의 거부 사유보다 방금 산 결과를 먼저 알린다
        if (result.Ok)
        {
            ShowMessage(EconomyCatalog.Items[selected.ItemId].Name + " 구매 완료", SuccessColor);
        }
    }

    private void Refresh()
    {
        goldText.text = "금화  " + user.Gold;
        silverText.text = "은화  " + user.Silver;
        dayText.text = "작업일  " + store.Day + "일";
        foreach (ShopItemCard card in tabs.SelectMany(_tab => _tab.Cards))
        {
            card.Refresh(store);
            card.SetSelected(card == selected);
        }
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        ItemDef item = EconomyCatalog.Items[selected.ItemId];
        PurchaseResult check = store.CheckPurchase(item.Id);
        int goldLeft = user.Gold - item.Price;
        int silverLeft = user.Silver - item.SilverPrice;
        bool affordable = goldLeft >= 0 && silverLeft >= 0;
        detailIcon.sprite = selected.Icon;
        detailName.text = item.Name;
        detailEffect.text = item.Effect;
        priceText.text = ShopItemCard.PriceLabel(item.Price, item.SilverPrice);
        ownedText.text = item.Kind == EItemKind.Consumable ? user.CountOf(item.Id) + " / " + EconomyConfig.CleanerStack : user.Has(item.Id) ? "보유" : "없음";
        balanceLabel.text = affordable ? "구매 후 잔액" : "부족한 금액";
        if (!affordable)
        {
            balanceText.text = ShopItemCard.PriceLabel(Math.Max(0, -goldLeft), Math.Max(0, -silverLeft));
        }
        else if (item.SilverPrice == 0)
        {
            balanceText.text = $"{goldLeft} 금화";
        }
        else
        {
            balanceText.text = item.Price == 0 ? $"{silverLeft} 은화" : $"{goldLeft} 금화 · {silverLeft} 은화";
        }
        depotText.text = user.DepotUsed + " / " + user.DepotCapacity + "칸";
        buyButton.interactable = check.Ok;
        buyLabel.text = check.Reason == EPurchaseFailReason.Limit ? "보유 중" : "구매";
        ShowMessage(check.Ok ? "" : check.Message, check.Reason == EPurchaseFailReason.Limit ? InfoColor : BlockedColor);
    }

    private void ShowMessage(string _message, Color _color)
    {
        messageText.text = _message;
        messageText.color = _color;
    }
}
