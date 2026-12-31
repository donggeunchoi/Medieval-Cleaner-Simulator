// 상점 품목의 보관 방식. 장비는 종류당 보관 1칸, 소모품은 한 칸에 묶음, 확장은 칸 없음, 가구는 가구함.
// 소모품과 귀중품은 거점 보관함과 별개인 가방 12칸에 둔다.
public enum EItemKind
{
    Equipment,
    Consumable,
    Upgrade,
    Furniture,
    Valuable,
}
