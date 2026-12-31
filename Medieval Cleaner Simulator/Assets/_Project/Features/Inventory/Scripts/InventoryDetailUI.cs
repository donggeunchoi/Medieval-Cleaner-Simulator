using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 선택한 물품의 설명과 수량, 가격을 보여 준다. 판매 단추는 상점 상인과 거래할 때만 켠다.
public sealed class InventoryDetailUI : MonoBehaviour
{
    // 물품을 고르기 전에는 숨긴다
    [SerializeField] private GameObject[] content;
    [SerializeField] private Text emptyHint;
    [SerializeField] private Image icon;
    [SerializeField] private Text itemName;
    [SerializeField] private Text itemType;
    [SerializeField] private Text description;
    [SerializeField] private Text quantity;
    [SerializeField] private Text sellPrice;
    // 상점에서 살 수 있는 소모품만 구매가를 함께 적는다
    [SerializeField] private GameObject buyRow;
    [SerializeField] private Text buyPrice;
    [SerializeField] private Color typeColor = Color.black;
    [SerializeField] private Button sellButton;
    [SerializeField] private GameObject sellHint;

    public IObservable<Unit> SellClicked => sellButton.OnClickAsObservable();

    internal static string TypeLabel(EItemKind _kind)
    {
        return _kind == EItemKind.Valuable ? "귀중품" : "소모품";
    }

    internal void SetSelling(bool _selling)
    {
        sellButton.gameObject.SetActive(_selling);
        sellHint.SetActive(!_selling);
    }

    internal void Clear(string _hint)
    {
        emptyHint.text = _hint;
        SetContent(false);
        buyRow.SetActive(false);
        sellButton.interactable = false;
    }

    internal void Show(InventoryItemData _data, int _count, bool _canSell)
    {
        SetContent(true);
        icon.sprite = _data.Icon;
        itemName.text = _data.ItemName;
        bool graded = !string.IsNullOrEmpty(_data.Grade);
        itemType.text = TypeLabel(_data.ItemType) + (graded ? " · " + _data.Grade : string.Empty);
        itemType.color = graded ? Color.Lerp(_data.GradeColor, Color.black, 0.12f) : typeColor;
        description.text = _data.Description;
        quantity.text = _count + "개";
        ItemDef item = EconomyCatalog.Items[_data.ItemId];
        (int gold, int silver) = StoreManager.SaleValue(item);
        sellPrice.text = _data.CanSell ? ShopItemCard.PriceLabel(gold, silver) : "판매 불가";
        buyRow.SetActive(item.Kind == EItemKind.Consumable);
        buyPrice.text = ShopItemCard.PriceLabel(item.Price, item.SilverPrice);
        sellButton.interactable = _canSell;
    }

    private void SetContent(bool _visible)
    {
        foreach (GameObject part in content)
        {
            part.SetActive(_visible);
        }
        emptyHint.gameObject.SetActive(!_visible);
    }
}
