using UnityEngine;

// 가방에 담는 물품의 표시와 분류 자료. 이름, 설명, 가격은 상품 카탈로그가 원본이라 여기에 다시 적지 않는다.
[CreateAssetMenu(menuName = "Medieval Cleaner/Inventory Item")]
public sealed class InventoryItemData : ScriptableObject
{
    [SerializeField] private string itemId;
    [SerializeField] private Sprite icon;
    [SerializeField, Range(1, InventorySlots.StackLimit)] private int maxStack = 1;
    [SerializeField] private bool canSell = true;
    // 귀중품의 희귀도 이름과 글자 색. 표시에만 쓰고 비워 두면 종류만 보여 준다
    [SerializeField] private string grade;
    [SerializeField] private Color gradeColor = Color.black;

    private ItemDef Item => EconomyCatalog.Items[itemId];

    public string ItemId => itemId;
    public string ItemName => Item.Name;
    public EItemKind ItemType => Item.Kind;
    public string Description => Item.Effect;
    public Sprite Icon => icon;
    // 귀중품은 종류와 관계없이 한 칸에 하나만 둔다
    public int MaxStack => ItemType == EItemKind.Valuable ? 1 : maxStack;
    public bool CanSell => canSell;
    public string Grade => grade;
    public Color GradeColor => gradeColor;
    internal bool IsStorable => EconomyCatalog.Items.TryGetValue(itemId, out ItemDef item) && (item.Kind == EItemKind.Consumable || item.Kind == EItemKind.Valuable);
}
