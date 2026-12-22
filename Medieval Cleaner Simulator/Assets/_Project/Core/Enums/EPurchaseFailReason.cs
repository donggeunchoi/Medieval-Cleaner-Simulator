// 구매 거부 사유. 검사 순서는 장소 → 소유 한도 → 보관 여유 → 금화 → 은화다.
public enum EPurchaseFailReason
{
    None,
    Place,
    Limit,
    Storage,
    Gold,
    Silver,
}
