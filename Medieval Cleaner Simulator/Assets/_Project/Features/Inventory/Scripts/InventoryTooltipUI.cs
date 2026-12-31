using UnityEngine;
using UnityEngine.UI;

// 마우스를 올린 칸의 아래쪽 안내 영역에 물품 이름을 띄운다.
public sealed class InventoryTooltipUI : MonoBehaviour
{
    [SerializeField] private Text label;

    internal void Show(string _name)
    {
        label.text = _name;
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        gameObject.SetActive(false);
    }
}
