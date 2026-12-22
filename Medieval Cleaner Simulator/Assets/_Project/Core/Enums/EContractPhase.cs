// 의뢰 진행 단계. 구매와 수락은 Base에서만, 작업 진척은 Field에서만 받는다.
public enum EContractPhase
{
    Base,
    Field,
    Result,
}
