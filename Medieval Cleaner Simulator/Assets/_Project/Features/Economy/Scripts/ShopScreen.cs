using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 도구 상점 화면. 장비를 사고팔고, 라이선스를 비교·구매하고, 산 라이선스의 실습을 고른다.
// 구매 가능 여부와 거부 사유는 StoreManager가 판단하고 이 화면은 결과만 보여 준다.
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
        [SerializeField] private EShopPage kind;

        public Button Button => button;
        public Image Frame => frame;
        public GameObject Page => page;
        public ShopItemCard[] Cards => cards;
        public EShopPage Kind => kind;
    }

    private static readonly Color InfoColor = new Color32(0xDA, 0xC9, 0xA9, 0xFF);
    private static readonly Color SuccessColor = new Color32(0xF5, 0xC6, 0x6D, 0xFF);
    private static readonly Color BlockedColor = new Color32(0xF0, 0x8A, 0x6A, 0xFF);

    [SerializeField] private GameObject content;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button bagButton;
    [SerializeField] private CanvasGroup shopGroup;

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
    [SerializeField] private Text priceLabel;
    [SerializeField] private Text priceText;
    [SerializeField] private Text ownedLabel;
    [SerializeField] private Text ownedText;
    [SerializeField] private Text balanceLabel;
    [SerializeField] private Text balanceText;
    [SerializeField] private Text depotLabel;
    [SerializeField] private Text depotText;
    [SerializeField] private Text messageText;
    [SerializeField] private Button buyButton;
    [SerializeField] private Text buyLabel;
    [SerializeField] private Button sellButton;
    [SerializeField] private Text sellLabel;

    [Header("라이선스 구매 확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Text confirmTitle;
    [SerializeField] private Text confirmText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private readonly Subject<Unit> closed = new Subject<Unit>();
    private readonly Subject<string> trainingRequested = new Subject<string>();
    private readonly Subject<Unit> bagRequested = new Subject<Unit>();
    private StoreManager store;
    private UserManager user;
    private ShopItemCard selected;
    private Tab current;
    // 상세 화면을 열어 본 라이선스. 요구 레벨에 도달한 뒤에 본 것만 기록한다
    private readonly HashSet<string> viewed = new HashSet<string>();

    public bool IsOpen => content.activeSelf;
    public IObservable<Unit> Closed => closed;
    // 상인에게 팔 물품을 가방에서 고르겠다고 알린다
    public IObservable<Unit> BagRequested => bagRequested;
    // 가방이 열린 동안 상점 선택은 유지하고 포인터와 제출 입력을 함께 막는다.
    internal bool Covered
    {
        get => !shopGroup.interactable;
        set
        {
            shopGroup.interactable = !value;
            shopGroup.blocksRaycasts = !value;
            // 입력 차단으로 구매 가능한 상품까지 잠금 아이콘으로 바뀌지 않게 한다.
            if (value && buyButton.interactable)
            {
                buyButton.image.overrideSprite = null;
            }
        }
    }
    // 실습을 시작할 라이선스 번호. 화면을 닫은 뒤 발행한다
    public IObservable<string> TrainingRequested => trainingRequested;

    private bool CanInteract => IsOpen && !Covered && !confirmPanel.activeSelf;

    private void Start()
    {
        store = StoreManager.Instance;
        user = UserManager.Instance;
        foreach (Tab tab in tabs)
        {
            tab.Button.OnClickAsObservable().Where(_ => CanInteract).Subscribe(_ => ShowTab(tab)).AddTo(this);
            foreach (ShopItemCard card in tab.Cards)
            {
                card.Clicked.Where(_ => CanInteract && current == tab).Subscribe(_ => Select(card)).AddTo(this);
            }
        }
        buyButton.OnClickAsObservable().Where(_ => CanInteract).Subscribe(_ => Act()).AddTo(this);
        sellButton.OnClickAsObservable().Where(_ => CanInteract).Subscribe(_ => Sell()).AddTo(this);
        confirmButton.OnClickAsObservable().Where(_ => IsOpen && !Covered && confirmPanel.activeSelf).Subscribe(_ => BuyLicense()).AddTo(this);
        cancelButton.OnClickAsObservable().Subscribe(_ => confirmPanel.SetActive(false)).AddTo(this);
        closeButton.OnClickAsObservable().Where(_ => CanInteract).Subscribe(_ => Close()).AddTo(this);
        bagButton.OnClickAsObservable().Where(_ => CanInteract).Subscribe(_ => bagRequested.OnNext(Unit.Default)).AddTo(this);
        UIManager.BindReward(user, () => reputationText.text = "평판  " + user.GetReputation()).AddTo(this);
        // 구매와 정산은 물론 실습 기록까지 모두 알린다
        user.Changed.Where(_ => IsOpen).Subscribe(_ => Refresh()).AddTo(this);
        user.GameReset.Subscribe(_ => viewed.Clear()).AddTo(this);
        ShowTab(tabs[0]);
    }

    private void Update()
    {
        if (!IsOpen || Covered || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return;
        }
        if (confirmPanel.activeSelf)
        {
            confirmPanel.SetActive(false);
            return;
        }
        Close();
    }

    private void OnDestroy()
    {
        closed.Dispose();
        trainingRequested.Dispose();
        bagRequested.Dispose();
    }

    // 가방이 없는 씬에서는 단추를 숨긴다
    public void Open()
    {
        ShowContent(true);
        if (selected != null)
        {
            Refresh();
        }
    }

    private void ShowContent(bool _merchant)
    {
        content.SetActive(true);
        bagButton.gameObject.SetActive(_merchant && bagRequested.HasObservers);
    }

    // 잠긴 장비에서 바로 필요한 자격을 보여 준다. 이미 샀다면 실습을 고르는 탭을 연다.
    public void OpenLicense(string _licenseId)
    {
        ShowContent(false);
        ShowLicense(_licenseId, user.OwnsLicense(_licenseId) ? EShopPage.LicenseOffice : EShopPage.LicenseShop);
    }

    private void ShowLicense(string _licenseId, EShopPage _page)
    {
        Tab tab = tabs.First(_tab => _tab.Kind == _page);
        ShowTab(tab, tab.Cards.First(_card => _card.ItemId == _licenseId));
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }
        confirmPanel.SetActive(false);
        content.SetActive(false);
        closed.OnNext(Unit.Default);
    }

    private void ShowTab(Tab _tab, ShopItemCard _target = null)
    {
        current = _tab;
        foreach (Tab tab in tabs)
        {
            tab.Page.SetActive(tab == _tab);
            tab.Frame.sprite = tab == _tab ? selectedTab : normalTab;
        }
        Select(_target ?? _tab.Cards[0]);
    }

    private void Select(ShopItemCard _card)
    {
        selected = _card;
        Refresh();
    }

    private void Act()
    {
        switch (current.Kind)
        {
            case EShopPage.LicenseShop:
            {
                ActOnLicenseShop();
                break;
            }
            case EShopPage.LicenseOffice:
            {
                ActOnLicenseOffice();
                break;
            }
            default:
            {
                if (store.CheckPurchase(selected.ItemId).Reason == EPurchaseFailReason.License)
                {
                    string license = EconomyCatalog.Items[selected.ItemId].License;
                    ShowLicense(license, user.OwnsLicense(license) ? EShopPage.LicenseOffice : EShopPage.LicenseShop);
                    break;
                }
                Buy();
                break;
            }
        }
    }

    private void ActOnLicenseShop()
    {
        if (user.OwnsLicense(selected.ItemId))
        {
            ShowLicense(selected.ItemId, EShopPage.LicenseOffice);
            return;
        }
        LicenseDef license = EconomyCatalog.Licenses[selected.ItemId];
        confirmTitle.text = license.Name + " 라이선스";
        confirmText.text = $"보유 {user.Silver} 은화   →   구매 후 {user.Silver - license.SilverPrice} 은화\n가격 {license.SilverPrice} 은화 · 환불되지 않습니다\n실습 {license.Steps.Count}단계를 마쳐야 자격을 얻습니다";
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        confirmPanel.SetActive(true);
    }

    private void ActOnLicenseOffice()
    {
        string license = selected.ItemId;
        if (!user.OwnsLicense(license))
        {
            ShowLicense(license, EShopPage.LicenseShop);
            return;
        }
        Close();
        trainingRequested.OnNext(license);
    }

    private void BuyLicense()
    {
        confirmPanel.SetActive(false);
        string license = selected.ItemId;
        if (store.PurchaseLicense(license).Ok)
        {
            ShowLicense(license, EShopPage.LicenseOffice);
            ShowMessage("구매 완료 · 지금 실습하거나 나중에 할 수 있습니다", SuccessColor);
        }
    }

    private void Sell()
    {
        ItemDef item = EconomyCatalog.Items[selected.ItemId];
        if (item.Kind == EItemKind.Furniture)
        {
            ActionResult placement = user.ToggleFurniture(item.Id);
            if (!placement.Ok)
            {
                ShowMessage(placement.Errors[0], BlockedColor);
            }
            return;
        }
        if (store.Sell(item.Id))
        {
            (int gold, int silver) = StoreManager.SaleValue(item);
            ShowMessage($"{item.Name} 판매 · {ShopItemCard.PriceLabel(gold, silver)} 획득", SuccessColor);
        }
    }

    private void Buy()
    {
        PurchaseResult result = store.Purchase(selected.ItemId);
        // 구매 직후에는 다음 구매의 거부 사유보다 방금 산 결과를 먼저 알린다
        if (result.Ok)
        {
            ShowMessage(EconomyCatalog.Items[selected.ItemId].Name + " 구매 완료", SuccessColor);
        }
        else
        {
            ShowMessage(result.Message, BlockedColor);
        }
    }

    // 요구 레벨에 도달했지만 아직 상세 화면을 열지 않은 라이선스
    private bool IsNew(LicenseDef _license)
    {
        return _license.Ready && user.Level >= _license.Level && !user.OwnsLicense(_license.Id) && !viewed.Contains(_license.Id);
    }

    private void Refresh()
    {
        if (IsOpen && current.Kind == EShopPage.LicenseShop && IsNew(EconomyCatalog.Licenses[selected.ItemId]))
        {
            viewed.Add(selected.ItemId);
        }
        goldText.text = "금화  " + user.Gold;
        silverText.text = "은화  " + user.Silver;
        dayText.text = "작업일  " + store.Day + "일";
        foreach (ShopItemCard card in current.Cards)
        {
            RefreshCard(current.Kind, card);
            card.SetSelected(card == selected);
        }
        if (current.Kind == EShopPage.LicenseOffice || current.Kind == EShopPage.LicenseShop)
        {
            sellButton.gameObject.SetActive(false);
        }
        switch (current.Kind)
        {
            case EShopPage.LicenseShop:
            {
                ShowLicenseOffer(EconomyCatalog.Licenses[selected.ItemId]);
                break;
            }
            case EShopPage.LicenseOffice:
            {
                ShowLicenseProgress(EconomyCatalog.Licenses[selected.ItemId]);
                break;
            }
            default:
            {
                RefreshDetail();
                break;
            }
        }
    }

    private void RefreshCard(EShopPage _page, ShopItemCard _card)
    {
        if (_page == EShopPage.Items)
        {
            _card.Refresh(store);
            return;
        }
        LicenseDef license = EconomyCatalog.Licenses[_card.ItemId];
        _card.SetNew(_page == EShopPage.LicenseShop && IsNew(license));
        if (_page == EShopPage.LicenseShop && !user.OwnsLicense(license.Id))
        {
            _card.Show(license.Name, $"Lv.{license.Level} · {license.SilverPrice} 은화", store.CheckLicense(license.Id).Ok);
            return;
        }
        _card.Show(license.Name, LicenseState(license), user.OwnsLicense(license.Id));
    }

    private string LicenseState(LicenseDef _license)
    {
        if (user.HasLicense(_license.Id))
        {
            return "자격 취득";
        }
        if (user.OwnsLicense(_license.Id))
        {
            return $"실습 {user.TrainedSteps(_license.Id)} / {_license.Steps.Count}";
        }
        return _license.Ready ? "미구매" : "준비 중";
    }

    private void ShowLicenseOffer(LicenseDef _license)
    {
        PurchaseResult check = store.CheckLicense(_license.Id);
        bool owned = user.OwnsLicense(_license.Id);
        int left = user.Silver - _license.SilverPrice;
        detailIcon.sprite = selected.Icon;
        detailName.text = _license.Name + " 라이선스";
        detailEffect.text = _license.Work + "\n도구  " + _license.Tools;
        ShowRow(priceLabel, priceText, "가격", $"{_license.SilverPrice} 은화");
        ShowRow(ownedLabel, ownedText, "요구 레벨", $"{_license.Level} (현재 {user.Level})");
        ShowRow(depotLabel, depotText, "실습", $"{_license.Grade} · {_license.Steps.Count}단계 · {_license.Minutes}분");
        ShowRow(balanceLabel, balanceText, owned ? "상태" : left >= 0 ? "구매 후 잔액" : "부족한 금액", owned ? LicenseState(_license) : $"{Math.Abs(left)} 은화");
        buyButton.interactable = check.Ok || owned;
        buyLabel.text = owned ? "실습 관리" : check.Reason == EPurchaseFailReason.NotReady ? "준비 중" : "구매";
        ShowMessage(check.Ok || owned ? "" : check.Message, BlockedColor);
    }

    private void ShowLicenseProgress(LicenseDef _license)
    {
        bool owned = user.OwnsLicense(_license.Id);
        bool licensed = user.HasLicense(_license.Id);
        int next = Enumerable.Range(0, _license.Steps.Count).FirstOrDefault(_step => !user.IsStepTrained(_license.Id, _step));
        string[] gear = EconomyCatalog.ItemList.Where(_item => _item.License == _license.Id).Select(_item => _item.Name).ToArray();
        detailIcon.sprite = selected.Icon;
        detailName.text = _license.Name + " 자격";
        detailEffect.text = $"장비  {(gear.Length > 0 ? string.Join(", ", gear) : "없음")}\n의뢰  {_license.Quests} (준비 중)";
        ShowRow(priceLabel, priceText, "상태", LicenseState(_license));
        ShowRow(ownedLabel, ownedText, "마친 단계", $"{user.TrainedSteps(_license.Id)} / {_license.Steps.Count}");
        ShowRow(depotLabel, depotText, "다음 실습", licensed ? "모두 완료" : _license.Steps[next]);
        ShowRow(balanceLabel, balanceText, "예상 시간", _license.Minutes + "분");
        buyButton.interactable = true;
        buyLabel.text = !owned ? "라이선스 보기" : licensed ? "재교육" : user.TrainedSteps(_license.Id) > 0 ? "이어하기" : "실습 시작";
        ShowMessage(owned ? "" : _license.Ready ? "라이선스를 먼저 구매해야 합니다" : "실습 준비 중입니다", InfoColor);
    }

    private static void ShowRow(Text _label, Text _value, string _name, string _content)
    {
        _label.text = _name;
        _value.text = _content;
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
        ShowRow(priceLabel, priceText, "가격", ShopItemCard.PriceLabel(item.Price, item.SilverPrice));
        ownedLabel.text = "보유";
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
        bool carried = item.Kind == EItemKind.Consumable;
        InventoryManager inventory = InventoryManager.Instance;
        ShowRow(depotLabel, depotText, carried ? "가방" : "거점 보관", carried ? $"{inventory.Used} / {inventory.Capacity}칸" : user.DepotUsed + " / " + user.DepotCapacity + "칸");
        bool locked = check.Reason == EPurchaseFailReason.License;
        (int saleGold, int saleSilver) = StoreManager.SaleValue(item);
        bool furniture = user.Furniture.TryGetValue(item.Id, out int? placed);
        sellButton.gameObject.SetActive(furniture || store.CanSell(item.Id));
        if (furniture)
        {
            sellLabel.text = placed.HasValue ? "가구 회수" : "빈칸에 배치";
            ownedText.text = placed.HasValue ? $"집 {placed.Value + 1}번 칸" : "미배치";
        }
        else
        {
            sellLabel.text = "판매 " + ShopItemCard.PriceLabel(saleGold, saleSilver);
        }
        buyButton.interactable = check.Ok || locked;
        buyLabel.text = locked ? "필요 자격 보기" : check.Reason == EPurchaseFailReason.Limit ? "보유 중" : "구매";
        ShowMessage(check.Ok ? "" : check.Message, check.Reason == EPurchaseFailReason.Limit ? InfoColor : BlockedColor);
    }

    private void ShowMessage(string _message, Color _color)
    {
        messageText.text = user.SavePending ? (string.IsNullOrEmpty(_message) ? "저장 대기 · ESC 메뉴에서 재시도" : _message + " · 저장 대기") : _message;
        messageText.color = user.SavePending ? BlockedColor : _color;
    }
}
