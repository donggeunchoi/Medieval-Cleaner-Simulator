// 구매 거부 사유. 검사 순서는 장소 → 소유 한도 → 자격 → 보관 여유 → 금화 → 은화다.
public enum EPurchaseFailReason
{
    None,
    Place,
    Limit,
    Storage,
    Gold,
    Silver,
    // 라이선스가 있어야 살 수 있는 장비
    License,
    Level,
    // 실습이 아직 없는 라이선스
    NotReady,
}
