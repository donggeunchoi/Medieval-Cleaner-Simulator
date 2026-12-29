일시 정지 메뉴는 Main에서 이동과 작업을 멈추고 계속하기, 의뢰 포기, 설정, 게임 종료를 제공한다.

[기능 목차](README.md) · [작업 사이클](work-cycle.md) · [저장](user-progress.md)

- Game 창에서 ESC로 열고 닫는다. 창문 닦기나 정산 화면은 해당 동작을 먼저 닫는다. 설정은 전체 음량과 현재 플레이의 마우스 감도를 조절한다.
- 청소 중과 정산 전에만 포기를 선택할 수 있다. 의뢰가 없으면 버튼 배경·테두리·글자를 회색으로 표시하고 클릭을 막는다. 의뢰를 시작하면 원래 색상으로 복원한다. 취소와 ESC는 메뉴로 돌아간다. 확인 버튼이나 E로 포기하면 보상 없이 거점에 복귀하며 같은 의뢰를 처음부터 다시 맡을 수 있다.
- 게임 종료 확인은 에디터에서는 Play 종료, 빌드에서는 앱 종료다. 포기 동작을 호출하지 않는다.
- FirstPersonPlayer.cs가 ESC를 전달하고 WorkCycle.cs가 조작을 잠근다. WorkCycle.prefab에 연결한 GamePauseMenu.prefab과 GamePauseMenu.cs가 화면 전환과 시간 복구를 담당한다.
- WorkCycle_Test에서 13번 수락 후 Q 무반응, ESC에서 시간 정지, 포기 확인 중 ESC 취소, 계속하기, 다시 열고 포기, 거점에서 종료 확인 순으로 검증했다. 포커스 없는 창에는 키 입력을 전달하지 않는다.

WorkCycleTests.AbandonKeepsLetterAndRestartsFieldWithoutRewards에서 미수락 시 배경·테두리·글자의 RGB 일치, 클릭 차단, 수락 후 색상 복귀와 포기 확인을 검사했다. Unity 6000.4.0f1에서 통과했다.
