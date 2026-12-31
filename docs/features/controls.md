# 조작키 설정

로비와 일시정지 설정에서 플레이어가 키보드와 마우스 조작을 변경하고 기기에 저장한다.

[기능 목차](README.md)

## 동작과 저장

- 설정 → 조작키 설정에서 동작을 누르고 키 또는 마우스 버튼 하나를 입력한다. 좌우 Shift, Ctrl, Alt는 각각 같은 키로 본다. Esc는 취소 및 일시정지 전용이다.
- 중복 시 교환을 확인한다. 취소하면 기존 값이 유지된다. 기본값 복원도 적용 및 저장 전까지 임시 변경이다.
- Core/Player/Movement/GameControls.cs에서 15개 동작과 표시 이름을 관리한다. PlayerPrefs의 Player.Controls.v1에는 GameAction 순서로 정수 목록을 저장한다. 항목 수나 값이 잘못되거나 중복이면 기본값을 사용한다. 순서를 변경할 때는 저장 버전도 갱신한다.
- Features/UI/KeyBindingMenu.cs와 Prefabs/UI/KeyBindingMenu.prefab을 LobbyUI와 GamePauseMenu에서 공유한다. LobbyUIManagers와 GamePauseMenu가 메뉴 전환을 처리한다.
- FirstPersonPlayer, PlayerHands, InventoryUI, 도구 실습, NPC 대화, 의뢰 및 환경 상호작용은 같은 설정을 읽는다. FieldHudView는 변경 이벤트로 안내를 갱신한다. UI 기본 클릭과 확인 입력은 팝업에서 우선한다. Space의 기본 동작은 연출 건너뛰기다.

## 검증

Tests/Editor/ControlBindingTests.cs로 기본값과 저장 데이터 처리를 검사한다. Unity에서 다음 순서로 확인한다.

1. 로비에서 E를 다른 빈 키로 변경하고 저장한다. 집과 현장에서 새 키로 상호작용하고 안내가 새 값인지 확인한다.
2. 일시정지 설정에서 W에 S를 입력한다. 취소 시 그대로이고 교환 후 저장하면 전진과 후진이 바뀐다.
3. 도구 휠을 다른 마우스 버튼에 지정하고 저장한다. 현장에서 새 버튼을 누르고 떼어 휠을 조작한다.
4. 게임을 종료하고 다시 실행해 위 설정이 유지되는지 확인한다. 기본값 복원 후 취소하면 그대로이고 다시 복원 후 저장하면 기본 조작으로 돌아온다.
