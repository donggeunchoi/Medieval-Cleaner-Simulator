using UnityEngine;
using UnityEngine.UI;

// 상점 진열대의 이름·가격 간판. 가격이 바뀌어도 어긋나지 않게 상품 목록에서 읽는다.
public sealed class ShopPriceSign : MonoBehaviour
{
    [SerializeField] private string itemId;
    [SerializeField] private Text nameText;
    [SerializeField] private Text priceText;

    private void Start()
    {
        // 경제 매니저가 없는 씬에서는 프리팹에 적어 둔 글자를 그대로 보여 준다
        if (!EconomyCatalog.Items.TryGetValue(itemId, out ItemDef item))
        {
            return;
        }
        nameText.text = item.Name;
        priceText.text = ShopItemCard.PriceLabel(item.Price, item.SilverPrice);
    }
}
