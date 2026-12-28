using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 상점 목록의 상품 한 칸. 그림은 프리팹에서 지정하고 이름, 가격, 보유 상태는 매니저 값으로 채운다.
public sealed class ShopItemCard : MonoBehaviour
{
    private static readonly Color AffordableColor = new Color32(0xF5, 0xC6, 0x6D, 0xFF);
    private static readonly Color BlockedColor = new Color32(0xA8, 0x9A, 0x86, 0xFF);

    [SerializeField] private string itemId;
    [SerializeField] private Button button;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private Text nameText;
    [SerializeField] private Text stateText;
    [SerializeField] private GameObject newBadge;
    [SerializeField] private Sprite normalFrame;
    [SerializeField] private Sprite selectedFrame;

    public string ItemId => itemId;
    public Sprite Icon => icon.sprite;
    public IObservable<Unit> Clicked => button.OnClickAsObservable();

    public void SetSelected(bool _selected)
    {
        frame.sprite = _selected ? selectedFrame : normalFrame;
    }

    internal void SetNew(bool _new)
    {
        newBadge.SetActive(_new);
    }

    internal static string PriceLabel(int _gold, int _silver)
    {
        if (_silver == 0)
        {
            return $"{_gold} 금화";
        }
        return _gold == 0 ? $"{_silver} 은화" : $"{_gold} 금화 · {_silver} 은화";
    }

    // 라이선스처럼 상품 목록에 없는 칸은 화면이 글자를 정한다
    internal void Show(string _name, string _state, bool _highlighted)
    {
        nameText.text = _name;
        stateText.text = _state;
        stateText.color = _highlighted ? AffordableColor : BlockedColor;
    }

    public void Refresh(StoreManager _store)
    {
        ItemDef item = EconomyCatalog.Items[itemId];
        PurchaseResult check = _store.CheckPurchase(itemId);
        string state = PriceLabel(item.Price, item.SilverPrice);
        if (check.Reason == EPurchaseFailReason.Limit)
        {
            state = "보유 중";
        }
        else if (check.Reason == EPurchaseFailReason.License)
        {
            state = "자격 필요";
        }
        Show(item.Name, state, check.Ok);
    }
}
