플레이어 조작이 돌아올 때 남은 카메라 수평 오프셋 때문에 시점이 몸 주위를 크게 도는 현상을 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1의 Main, EastRampart_Test, BorderFort_Test에서 조작 가능 상태까지 기다린다. 이동키를 누르지 않고 마우스 가로 입력으로 90° 회전한다. 기본 배치에서는 세 씬 모두 시점 수평 이동이 없었다.

Play 중 FirstPersonPlayer를 잠시 끄고 Main Camera의 로컬 위치에 X 1m, Z 2m를 더해 임시 시점 이동을 모사한다. 컴포넌트를 다시 켜고 같은 각도로 돌리면 수정 전 세 씬 모두 시점이 수평으로 3.162m 이동했다. 원래 신고에서 카메라를 이동시킨 실제 플레이 순서는 확인되지 않았다.

## 원인과 수정

몸을 회전시키는 동안 자식 카메라에 수평 오프셋이 남으면 카메라가 원호를 따라간다. Assets/_Project/Core/Player/Movement/FirstPersonPlayer.cs의 SetCursorLocked에서 조작 복귀 시 초기 로컬 X·Z만 복원한다. Y는 현재 눈높이를 유지한다. ApplyLook은 입력이 없을 때 회전을 덮어쓰지 않는다.

## 검증 결과

세 씬의 Play 모드에서 Input System에 X축 90픽셀 이동을 10회 전달했다. 기본 자세, 위 오프셋을 준 뒤 조작 복귀, 앉기 각각 90° 회전 시 수평 이동 0m였다. 눈높이는 서서 1.6m, 앉아서 0.9m였다. 임시 검증 코드는 제거했다.

[오류 해결 기록 목차](README.md)

2026-12-28 이 수정 뒤 BoardSheetTests의 PressR_TurnsTheSheetOnTheHomeBoard(당시 이름 PressR_TurnsTheSheetOnBothBoards)가 “마지막 장 다음은 첫 장이다”에서 실패했다. 상세보기를 닫을 때 카메라가 몸 위치로 돌아가 게시판에서 멀어졌기 때문이다. 게임 동작은 정상이라 검사에서 카메라를 게시판 앞에 다시 세우도록 고쳤고, 창 모드에서 통과했다.
