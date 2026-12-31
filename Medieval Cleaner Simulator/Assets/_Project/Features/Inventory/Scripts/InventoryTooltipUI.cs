using UnityEngine;
using UnityEngine.UI;

// 마우스를 올린 칸 위에 물품 이름을 띄운다.
public sealed class InventoryTooltipUI : MonoBehaviour
{
    [SerializeField] private RectTransform body;
    [SerializeField] private Text label;
    [SerializeField] private Vector2 offset = new Vector2(0f, 78f);

    internal void Show(string _name, Transform _slot)
    {
        label.text = _name;
        body.position = _slot.position;
        body.anchoredPosition += offset;
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        gameObject.SetActive(false);
    }
}
