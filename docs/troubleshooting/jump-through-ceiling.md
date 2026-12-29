집과 의뢰 현장에서 가구에 올라가 점프할 때 천장을 뚫고 맵 밖으로 나가던 증상을 해결했다.

## 증상과 재현 조건

Main의 집에서 가구를 밟고 찬장까지 올라가 점프하면 몸이 천장을 지나 벽 위로 올라갔다. 그 상태로 바깥쪽으로 뛰면 바닥이 없는 곳으로 떨어져 돌아올 수 없었다. 빵집 현장도 같았고, 생선 가판대는 1m 높이의 보이지 않는 벽을 뛰어넘을 수 있었다. 마을은 남쪽 끝에 막는 벽이 없었다.

## 원인과 수정

걷기와 점프로 닿는 자리를 집, 마을, 현장 12곳에서 모두 넓혀 가며 찾았다. 천장과 지붕 모델에 충돌체가 없었고, 벽 충돌체는 천장 높이에서 끝났다.

- `Prefabs/Art/House/`의 실내 프리팹 13개에서 천장, 지붕, 들보, 벽, 벽 장식 모델에 MeshCollider를 붙였다. 천에 해당하는 벽걸이, 매달린 등불, 나뭇잎은 그대로 지나간다. 대장간의 벽 모델은 손자국과 쇳조각을 가려 붙이지 않고, 원래 있던 벽 충돌체를 쓴다.
- 망루의 두 계단과 나무통 공방 계단은 입구 위 들보에 머리가 걸려 오를 수 없었다. 그 들보만 뺀 충돌 전용 메시(`WatchCeiling1-Collision`, `WatchCeiling2-Collision`, `CoopCeiling1-Collision`)를 쓴다.
- 생선 가판대는 부두를 넓히면서 바깥 벽이 6m로 높아졌다(PR 58). 여기에 지붕과 들보 충돌체를 더했다.
- 상점 내부(`ToolShopInterior.prefab`)의 들보에도 충돌체를 붙였다.
- Main, WorkCycle_Test, Village_Test의 Ground and east river 아래에 Village boundary를 두어 땅의 네 변을 막았다.
- 마을의 차양, 박공, 굴뚝, 우물 지붕, 기와와 빵집 외벽에도 충돌체를 붙였다.

플레이어 이동 코드는 바꾸지 않았다.

## 검증 결과

MapBoundaryTests가 두 가지를 검사한다.

- `NoPlaceLetsThePlayerJumpOutOfTheMap`: 집, 마을, 상점, 현장 12곳에서 걷기와 점프로 닿는 모든 자리에서 맵 밖으로 떨어지지 않는지 본다. 수정 전 집 프리팹으로 돌리면 실패하고, 수정 후에는 통과한다.
- `JumpingOnHomeFurniture_StaysUnderTheCeiling`: 실제 이동 코드로 집 가구 네 곳에서 열여섯 방향으로 5초씩 뛰어, 머리가 천장을 넘지 않고 바닥 아래로 떨어지지 않는지 본다.

현장별 테스트로 계단 오르내리기와 모든 오염에 손이 닿는지도 다시 확인했다. 직접 플레이는 하지 않았다.

새 현장을 Main에 연결하면 첫 번째 검사가 그 현장도 자동으로 확인한다. 천장이나 지붕 모델에는 충돌체를 붙인다.

2026-12-29에 점프를 삭제해 두 검사를 걷기와 달리기 기준인 `NoPlaceLetsThePlayerLeaveTheMap`, `RunningOffHomeFurniture_StaysInside`로 바꿨다. 붙여 둔 충돌체와 바깥 벽은 그대로 둔다.

[플레이어 이동](../features/player.md) · [현장 배치](../features/environment.md) · [오류 해결 기록 목차](README.md)
