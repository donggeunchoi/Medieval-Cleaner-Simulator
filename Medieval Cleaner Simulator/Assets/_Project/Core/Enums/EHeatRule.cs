// 실습 작업과 쇠 온도의 관계
public enum EHeatRule
{
    None,
    // 누르는 동안 온도를 올리고, 적정 온도에서 손을 떼면 마친다
    Raise,
    // 적정 온도일 때만 할 수 있다
    Need,
}
