조선소 자동 검사에서 보따리가 손에 남아 다음 쓰레기를 집지 못하던 문제를 해결했다.

## 증상과 재현 조건

SticksAndShardsGoIntoBundles에서 조준한 물건을 집지 못했다는 오류가 간헐적으로 발생했다. 재현 시 Wood offcuts 3 충돌 거리는 1.747m로 범위 2m 이내였고 손에 TrashBundle이 있었다.

## 원인과 수정

검사가 직접 LitterBag.Tick을 호출하는 동안 PlayerHands.LateUpdate도 같은 작업을 실행했다. 마지막 Tick이 게임에서 실행되면 완성된 보따리를 자동 장착한다. QuestCleanupDriver.FinishCollection에서 수동 갱신 동안만 PlayerHands를 끄고 finally에서 복구한다. 수거 검사 8곳과 공통 CollectAll에 적용했다. 게임의 보따리 자동 장착은 유지한다.

## 검증 결과

조선소 20개 수거·보따리 2개 생성 연속 2회 통과. 공통 경로의 무도회장을 포함한 다른 현장 8곳도 통과.

[오류 해결 기록 목차](README.md)
