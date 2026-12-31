using System;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 가방의 한 칸. 아이콘과 수량, 선택 테두리를 표시하고 마우스 동작을 화면에 알린다.
public sealed class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private Text count;
    [SerializeField] private GameObject selection;
    [SerializeField] private Color normalColor = new Color(0.8f, 0.8f, 0.8f);
    [SerializeField] private Color hoverColor = Color.white;

    private readonly Subject<InventorySlotUI> clicked = new Subject<InventorySlotUI>();
    private readonly Subject<(InventorySlotUI Slot, bool Inside)> hovered = new Subject<(InventorySlotUI, bool)>();

    public IObservable<InventorySlotUI> Clicked => clicked;
    public IObservable<(InventorySlotUI Slot, bool Inside)> Hovered => hovered;

    private void OnDisable()
    {
        background.color = normalColor;
    }

    private void OnDestroy()
    {
        clicked.Dispose();
        hovered.Dispose();
    }

    // _data가 null이면 빈 칸이다
    internal void Show(InventoryItemData _data, int _count, bool _selected)
    {
        icon.enabled = _data != null;
        icon.sprite = _data != null ? _data.Icon : null;
        count.text = _data != null && _data.MaxStack > 1 ? _count.ToString() : string.Empty;
        SetSelected(_selected);
    }

    internal void SetSelected(bool _selected)
    {
        selection.SetActive(_selected);
    }

    public void OnPointerClick(PointerEventData _event)
    {
        if (_event.button == PointerEventData.InputButton.Left)
        {
            clicked.OnNext(this);
        }
    }

    public void OnPointerEnter(PointerEventData _event)
    {
        background.color = hoverColor;
        hovered.OnNext((this, true));
    }

    public void OnPointerExit(PointerEventData _event)
    {
        background.color = normalColor;
        hovered.OnNext((this, false));
    }
}
