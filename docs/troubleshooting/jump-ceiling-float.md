플레이어가 낮은 천장 밑에서 점프하며 이동하면 공중에 뜬 채로 움직이던 문제를 해결했다.

## 증상과 재현 조건

22번 성벽 망루의 계단에서 방향키를 누른 채 점프하면, 머리가 위층 바닥 밑에 닿은 뒤 떨어지지 않고 약 2m 높이에서 떠다녔다. 방향키를 놓으면 떨어졌다. WatchtowerInterior_Test의 계단 21곳에서 여덟 방향으로 점프시켜 초당 60프레임과 200프레임에서 재현했다.

## 원인과 수정

CharacterController는 옆으로 움직일 때 단을 넘으려고 몸을 Step Offset(0.3m)만큼 들어 올려 본다. 천장이 그보다 가까우면 떨어지는 중에도 CollisionFlags.Above가 나온다. `FirstPersonPlayer.Move`는 이 값이 나올 때마다 낙하 속도를 0으로 지워서, 방향키를 누르는 동안 낙하 속도가 쌓이지 않았다.

`Core/Player/Movement/FirstPersonPlayer.cs`에서 천장에 닿았을 때는 솟아오르는 중에만 속도를 지운다. 망루의 충돌체는 그대로 두었다.

## 검증 결과

2026-12-24 망루 천장에 충돌체를 붙인 뒤 낙하가 조금 느려져, 테스트가 착지 시각 대신 공중에 0.2초 이상 멈추는지를 보도록 바꿨다. 수정 전 이동 코드로 돌리면 두 경우 모두 실패한다.

같은 자리와 방향에서 다시 점프시켜 공중에 머무는 경우가 없음을 확인했다. `WatchtowerTests.JumpUnderTheUpperFloor_Falls`가 계단 두 곳, 초당 60·200프레임에서 같은 동작을 검사한다. 실제 키보드 입력은 검사하지 않았다.

재검사할 때는 WatchtowerInterior_Test에서 1층 계단의 여섯째 단에 올라 아래쪽으로 W를 누른 채 점프한다. 머리가 닿은 뒤 바로 떨어져야 한다.

[오류 해결 기록 목차](README.md) · [플레이어](../features/player.md) · [성벽 망루](../features/wall-watchtower.md)
