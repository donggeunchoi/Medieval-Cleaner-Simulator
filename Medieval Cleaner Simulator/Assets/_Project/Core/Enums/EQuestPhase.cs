// 의뢰서 한 장의 진행 단계. 수락은 Board에서만, 보상은 Ready에서 한 번만 가능하다.
public enum EQuestPhase
{
    Board,
    Traveling,
    Working,
    Ready,
    Result,
}
