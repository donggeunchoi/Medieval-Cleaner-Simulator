플레이어의 이동과 시점 입력을 담당한다.

[기능 목차](README.md) · [입력표](../../features/systems.md#입력표)

## 담당 범위

이동·시점 입력을 기록한다. 대상을 선택한 뒤의 사용 동작은 [상호작용](interaction.md)에 기록한다.

## 검증 방법

1. Unity 6000.4.0f1에서 Assets/_Project/Scenes/Player_Test.unity를 열고 Play를 누른다. 이 씬은 빌드에서 제외한다.
2. WASD로 전후좌우 이동하고 W+D로 대각선 속도를 확인한다. 정면 장애물과 외곽 벽을 통과하지 않아야 한다.
3. 마우스를 돌린 뒤 W를 누르면 바라보는 수평 방향으로 걷는다. 위아래로 돌려도 카메라가 뒤집히지 않는다.
4. Esc 또는 포커스 상실 시 조작이 멈춘다. Game 화면을 클릭하고 이동 키를 놓았다 다시 누르면 이동한다.

## 작업 기록

- Assets/_Project/Features/Player 아래 Scripts/FirstPersonPlayer.cs와 Prefabs/Player.prefab을 추가했다. 눈높이 1.6m, 수직 시야각 65°, 상하 ±80°, 보행 3m/s다. Inspector에서 Sensitivity를 조절한다.
- 별도 Unity 프로젝트의 기본 입력 설정으로 컴파일했다. Play 모드에서 이동과 회전 메서드에 값을 직접 넣어 접지 후 60fps에서 대각선 0.4초에 약 1.2m, 장애물 앞 Z 3.15m 정지, 좌우 90° 회전과 상하 제한을 확인했다. 에디터 SearchDatabase 예외가 별도로 기록됐다. 실제 장치 입력과 새 Input System 경로, 메뉴 연동은 미검증이다.
- [고프레임에서 이동이 끊기는 문제](../troubleshooting/player-high-fps.md)

## 점프, 달리기, 앉기

- FirstPersonPlayer.cs에서 CharacterController.Move로 수평 이동과 중력을 함께 처리한다. Inspector의 Run Speed, Jump Height, Crouch Speed, Crouch Height로 조절한다.
- Player_Test에서 WASD와 좌우 Shift 중 하나를 함께 누르면 5.5m/s로 달리고 놓으면 걷는다. Space를 누르면 서 있는 지상에서 1.2m 점프한다. 공중에서 다시 누르거나 계속 누르고 있어도 추가 점프하지 않는다.
- C를 한 번 누르면 키를 놓아도 높이 1.1m, 눈높이 0.9m로 앉는다. Shift를 함께 눌러도 1.5m/s로 이동하며 점프하지 않는다. C를 다시 누르면 머리 위 공간이 확보되는 즉시 일어난다.
- 임시 프로젝트에서 60fps Play 모드로 이동 메서드에 입력값을 전달했다. 대각선 달리기 0.5초에 약 2.74m 이동했고 공중 재입력에도 약 1.2m 상승 후 착지했다. 앉은 상태에서 점프가 차단됐고 임시 천장 아래에서 C를 놓아도 높이가 유지됐다. 천장을 제거하자 키 1.8m와 눈높이 1.6m로 복귀했다. 실제 키보드 및 새 Input System 입력은 미검증이다.

## 임시 손 모델

- Player.prefab의 Main Camera 아래 HandRoot에 CrateGrip과 BroomGrip을 두었다. 가죽 장갑과 소매는 기본 도형과 Features/Player/Materials의 재질로 만들었다. 자세별 손 모델은 각 Grip의 자식으로 교체한다. PlayerHands.cs가 자세를 전환하며 Player.prefab의 BareGrip과 양손을 Inspector에서 연결해 재사용한다.
- Player_Test에서 아래를 보고 앞쪽 쓰레기를 좌클릭하면 [왼손의 보자기](litter-bag.md)에 오른손으로 담는다. 왼쪽 상자를 E로 집거나 휠에서 빗자루를 선택하면 해당 자세가 보이고 빈 바닥을 조준해 E를 누르면 맨손 자세로 돌아온다.
- Unity 6000.4.0f1 임시 프로젝트 Play 모드에서 상호작용 메서드를 직접 호출해 손 표시 전환과 도구 부착을 확인했다. 실제 입력과 화면상 손 모양은 수동 검증 전이다. [대상 판정](interaction.md) · [쓸기 동작](tools.md)

### 상자 운반 자세 변경

PlayerHands.cs에서 CrateGrip은 양손 표시만 담당한다. 상자는 화면 중앙 조준점을 따라 월드에서 이동한다. Player_Test에서 상자를 집고 [배치 또는 취소](interaction.md)하면 운반 자세가 끝나는 것을 Play 모드에서 확인했다.

### 도구 선택 입력

FirstPersonPlayer.cs는 우클릭 중 이동과 시점 입력을 멈추고 중력은 유지한다. PlayerHands.cs가 메뉴를 닫은 후 새 입력부터 도구 사용을 받는다. 운반 중 취소와 장착 검증은 [도구](tools.md)에 기록했다.

FirstPersonPlayer.cs의 C 입력을 토글로 변경했다. Player_Test Play 모드에서 입력값을 전달해 키 해제 및 도구 교체 후 앉기 유지, 재입력으로 일어서기, 천장 아래 일어서기 보류와 복귀를 확인했다.

FirstPersonPlayer.cs와 PlayerHands.cs는 창문 확대 중 이동과 시점 회전, 도구 전환을 막고 마우스 이동을 천에 전달한다. [창문 복귀 검사](cleaning.md)에서 원래 위치, 각도, 장착 상태가 복원됐다.

## 맨손 양팔 모션

PlayerHands.cs는 카메라 아래 BareGrip을 사용하고 운반, 도구 사용, 창문 확대 중에는 숨긴다. FirstPersonPlayer.cs에서 이동 후 실제 속도와 접지 상태를 BareArms.cs에 전달한다. 정지 상태에는 작은 호흡 동작을 적용하고 이동 시 양팔을 교대로 흔든다. 달리면 보폭과 흔들림이 커지고 앉으면 손이 내려간다. 점프 시 양팔을 들고 낙하 속도에 따라 착지 반동을 준다.

Player_Test에서 빈손으로 WASD, Shift, Space, C를 사용한다. Unity 6000.4.0f1 Play 모드에서 이동 메서드에 60fps로 입력을 전달해 정지, 걷기, 달리기, 점프, 착지, 앉기를 렌더링했다. 대걸레와 시체 운반 중 맨손 숨김 및 해제 후 복귀를 확인했다. 실제 키보드 입력은 별도로 확인하지 않았다.

## 공용 Unity 프로젝트에 통합

저장소 안의 Medieval Cleaner Simulator 프로젝트에서 Assets/_Project/Core/Player/Movement에 FirstPersonPlayer.cs와 BareArms.cs를 두고 [상호작용 코드](interaction.md)는 옆의 Interaction 폴더에 두었다. 프리팹과 재질은 Features/Player 아래에 유지했다. Player.prefab에서 BareGrip과 양손 및 URP 카메라 참조를 확인한다.

Unity 6000.4.0f1에서 Player_Test를 Play하여 9개 테스트 그룹의 자동 검사 107개를 통과했다. 6개 스크립트 GUID가 이전과 동일하며 씬에 누락된 스크립트가 없었다. 테스트 중 에디터 SearchDatabase에서 인덱스 예외가 한 번 기록됐다. Lobby와 Main의 빌드 순서를 유지했다.

PR 검증 시 main 6aa2a77을 반영하고 Unity 6000.4.0f1에서 위 9개 그룹 107개 검사를 다시 통과했다. 스크립트 누락과 검색 인덱스 예외는 기록되지 않았다.
