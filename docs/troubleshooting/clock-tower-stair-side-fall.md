56번 시계탑의 계단 옆에서 플레이어가 맵 밖으로 떨어지던 문제를 해결했다.

## 증상과 재현 조건

시계실에서 전망대로 오르는 돌계단의 왼쪽이나 오른쪽 끝으로 걸어가면 바닥이 없는 곳으로 떨어진다. MapBoundaryTests의 `NoPlaceLetsThePlayerLeaveTheMap`이 56번 계단 옆 지점을 알렸다.

## 원인과 수정

시계실 남쪽 벽(z -5.74)과 전망대 난간(z -7.44) 사이에서 계단 양옆을 막는 충돌체가 없었다.

`Prefabs/Quest/ClockGalleryField.prefab`의 계단 양옆에 난간과 같은 방식의 보이지 않는 충돌체 `Stair side` 두 개를 놓았다. 계단의 폭은 그대로다.

`ClockGallery_Test`는 바꾸지 않아 단독 테스트 씬에는 같은 틈이 남아 있다. 이 씬으로 현장 프리팹을 다시 만들면 충돌체를 함께 옮긴다.

## 검증 결과

Unity 6000.4.0f1에서 MapBoundaryTests와 FieldMixTests를 다시 실행해 59건이 모두 통과했다. 계단이나 난간이 있는 현장을 추가할 때 MapBoundaryTests를 실행한다.

관련 기능: [시계탑](../features/clock-tower.md) · [작업 사이클](../features/work-cycle.md)

[오류 해결 기록 목차](README.md)
