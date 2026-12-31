using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 판매 전에 물품과 금액을 확인한다. 한 번 열면 판매는 한 번만 알린다.
public sealed class InventorySellPopup : MonoBehaviour
{
    [SerializeField] private Image itemIcon;
    [SerializeField] private Text itemName;
    [SerializeField] private Text price;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button sellButton;

    private readonly Subject<(int Slot, string ItemId)> confirmed = new Subject<(int, string)>();
    private int slot;
    private string itemId;

    public bool IsOpen => gameObject.activeSelf;
    public IObservable<(int Slot, string ItemId)> Confirmed => confirmed;

    private void Awake()
    {
        cancelButton.OnClickAsObservable().Subscribe(_ => Close()).AddTo(this);
        sellButton.OnClickAsObservable().Subscribe(_ => Confirm()).AddTo(this);
    }

    private void OnDestroy()
    {
        confirmed.Dispose();
    }

    internal void Open(int _slot, InventoryItemData _data)
    {
        slot = _slot;
        itemId = _data.ItemId;
        itemIcon.sprite = _data.Icon;
        itemName.text = _data.ItemName;
        (int gold, int silver) = StoreManager.SaleValue(EconomyCatalog.Items[itemId]);
        price.text = ShopItemCard.PriceLabel(gold, silver);
        gameObject.SetActive(true);
    }

    internal bool Matches(int _slot, string _itemId)
    {
        return slot == _slot && itemId == _itemId;
    }

    internal void Close()
    {
        gameObject.SetActive(false);
    }

    // 먼저 닫아서 연달아 누른 두 번째 클릭은 무시한다
    private void Confirm()
    {
        if (!IsOpen)
        {
            return;
        }
        Close();
        confirmed.OnNext((slot, itemId));
    }
}
