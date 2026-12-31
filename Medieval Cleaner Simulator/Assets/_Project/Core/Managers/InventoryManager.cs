using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;

// 소모품과 귀중품을 담는 가방 12칸의 획득을 검사한다.
// 칸과 수량은 UserManager의 진행 데이터에 있고, 판매와 재화는 StoreManager가 처리한다.
public sealed class InventoryManager : MonoBehaviour
{
    internal const string FullMessage = "인벤토리 공간이 부족합니다.";

    public static InventoryManager Instance { get; private set; }

    [SerializeField] private UserManager user;
    [SerializeField] private InventoryItemData[] items;

    private readonly Subject<string> rejected = new Subject<string>();
    private InventorySlots Slots => user.Progress.Inventory;

    public int Capacity => InventorySlots.Capacity;
    public int Used => Slots.Used;
    // 획득하지 못한 이유. 화면이 안내 문구로 보여 준다
    public IObservable<string> Rejected => rejected;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        rejected.Dispose();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public InventorySlot SlotAt(int _index)
    {
        return Slots[_index];
    }

    // 가방에 담을 수 없는 물품이면 null
    public InventoryItemData DataOf(string _itemId)
    {
        InventoryItemData data = Array.Find(items, _data => _data.ItemId == _itemId);
        return data != null && data.IsStorable ? data : null;
    }

    public bool CanAdd(string _itemId, int _amount = 1)
    {
        InventoryItemData data = DataOf(_itemId);
        return data != null && Slots.CanAdd(_itemId, _amount, data.MaxStack);
    }

    // 전부 담을 수 있을 때만 담는다. 거짓이면 부른 쪽은 월드 아이템을 그대로 남겨 둔다.
    public bool Acquire(string _itemId, int _amount = 1)
    {
        if (!Add(_itemId, _amount))
        {
            rejected.OnNext(FullMessage);
            return false;
        }
        user.NotifyChanged();
        return true;
    }

    // 장부와 함께 바뀌는 구매와 정산은 StoreManager가 부르고 알림도 그쪽에서 한 번만 보낸다.
    internal bool Add(string _itemId, int _amount)
    {
        InventoryItemData data = DataOf(_itemId);
        return data != null && Slots.TryAdd(_itemId, _amount, data.MaxStack);
    }

    internal bool AddAll(IReadOnlyCollection<string> _itemIds)
    {
        return _itemIds.All(_id => DataOf(_id) != null) && Slots.TryAddAll(_itemIds.Select(_id => (_id, DataOf(_id).MaxStack)));
    }
}
