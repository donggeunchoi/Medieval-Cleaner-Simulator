using System;
using System.Collections.Generic;
using System.Linq;

// 가방 한 칸. 빈 칸은 ItemId가 null이고 Count가 0이다.
public readonly struct InventorySlot
{
    public string ItemId { get; }
    public int Count { get; }
    public bool IsEmpty => ItemId == null;

    internal InventorySlot(string _itemId, int _count)
    {
        ItemId = _itemId;
        Count = _count;
    }
}

// 소모품과 귀중품이 함께 쓰는 12칸. UserProgress가 갖고 있으며 이 수량이 유일한 원본이다.
// 모든 추가는 전부 들어갈 때만 반영한다.
internal sealed class InventorySlots
{
    internal const int Capacity = 12;
    // 아이템 자료에서 정할 수 있는 최대 중첩 수량. 저장 파일도 이 범위로 검사한다.
    internal const int StackLimit = 99;

    private readonly InventorySlot[] slots = new InventorySlot[Capacity];

    internal int Used => slots.Count(_slot => !_slot.IsEmpty);
    internal InventorySlot this[int _index] => slots[_index];

    internal int CountOf(string _itemId)
    {
        return slots.Where(_slot => !_slot.IsEmpty && _slot.ItemId == _itemId).Sum(_slot => _slot.Count);
    }

    internal bool CanAdd(string _itemId, int _amount, int _maxStack)
    {
        long room = 0;
        foreach (InventorySlot slot in slots)
        {
            room += slot.IsEmpty ? _maxStack : slot.ItemId == _itemId ? Math.Max(0, _maxStack - slot.Count) : 0;
        }
        return _amount > 0 && room >= _amount;
    }

    // 같은 아이템 칸을 먼저 채우고 남은 수량을 앞쪽 빈칸에 넣는다.
    internal bool TryAdd(string _itemId, int _amount, int _maxStack)
    {
        if (!CanAdd(_itemId, _amount, _maxStack))
        {
            return false;
        }
        int left = Fill(_itemId, _amount, _maxStack, false);
        Fill(_itemId, left, _maxStack, true);
        return true;
    }

    // 서로 다른 아이템을 한 번에 넣는다. 하나라도 넣을 수 없으면 처음 상태로 되돌린다.
    internal bool TryAddAll(IEnumerable<(string ItemId, int MaxStack)> _items)
    {
        InventorySlot[] before = (InventorySlot[])slots.Clone();
        foreach ((string itemId, int maxStack) in _items)
        {
            if (!TryAdd(itemId, 1, maxStack))
            {
                before.CopyTo(slots, 0);
                return false;
            }
        }
        return true;
    }

    internal bool RemoveAt(int _index, int _amount)
    {
        InventorySlot slot = slots[_index];
        if (slot.IsEmpty || _amount <= 0 || slot.Count < _amount)
        {
            return false;
        }
        slots[_index] = slot.Count == _amount ? default : new InventorySlot(slot.ItemId, slot.Count - _amount);
        return true;
    }

    // 칸을 고르지 않는 사용과 판매는 뒤쪽 칸부터 줄인다.
    internal bool Remove(string _itemId, int _amount)
    {
        if (_amount <= 0 || CountOf(_itemId) < _amount)
        {
            return false;
        }
        for (int i = Capacity - 1; i >= 0 && _amount > 0; i--)
        {
            if (slots[i].ItemId == _itemId)
            {
                int taken = Math.Min(_amount, slots[i].Count);
                RemoveAt(i, taken);
                _amount -= taken;
            }
        }
        return true;
    }

    // 저장된 칸 번호를 그대로 되살린다.
    internal bool Restore(int _index, string _itemId, int _count)
    {
        if (_index < 0 || _index >= Capacity || !slots[_index].IsEmpty || _count < 1 || _count > StackLimit)
        {
            return false;
        }
        slots[_index] = new InventorySlot(_itemId, _count);
        return true;
    }

    private int Fill(string _itemId, int _amount, int _maxStack, bool _empty)
    {
        for (int i = 0; i < Capacity && _amount > 0; i++)
        {
            InventorySlot slot = slots[i];
            if (slot.IsEmpty != _empty || (!_empty && slot.ItemId != _itemId))
            {
                continue;
            }
            int added = Math.Min(_amount, _maxStack - slot.Count);
            if (added > 0)
            {
                slots[i] = new InventorySlot(_itemId, slot.Count + added);
                _amount -= added;
            }
        }
        return _amount;
    }
}
