의뢰 현장에서 옮기던 물건을 든 채 떠날 때 그 물건이 현장과 함께 치워지지 않던 문제를 해결했다.

## 증상과 재현 조건

08번 접시나 35번 편지통처럼 들어 옮기는 물건(`HandItem`의 Crate, Furniture)을 든 채 의뢰를 마치면, 집에 돌아온 뒤에도 손에 물건이 남는다. 의뢰 여섯 곳을 연결하며 코드를 읽다가 찾았고, 플레이 중 제보된 증상은 아니다.

## 원인과 수정

`HandItem.Hold`는 옮기는 물건을 현장 밖(부모 없음)으로 꺼낸다. `PlayerHands.EmptyHands`는 보따리, 시신, 빗자루만 정리하고 옮기는 물건은 그대로 두었다. 그래서 `QuestField.Discard`가 현장을 지워도 물건은 남았다.

`PlayerHands.EmptyHands`에서 옮기는 물건을 먼저 제자리로 돌려놓고 손을 비운다. 그 뒤 현장과 함께 지워진다.

## 검증 결과

WorkCycleTests의 `CarriedCrateStaysInTheField`가 08번과 35번에서 물건을 든 채 일을 마치고, 돌아온 뒤 물건이 지워지고 맨손인지 확인한다. 통과했다.

관련 기능: [작업 사이클](../features/work-cycle.md) · [상호작용](../features/interaction.md)

[오류 해결 기록 목차](README.md)
