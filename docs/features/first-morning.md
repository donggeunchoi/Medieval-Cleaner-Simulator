첫 아침은 주인공이 침대에서 일어나 이동과 물걸레질을 익힌 뒤 마을 게시판에서 의뢰서를 확인하는 튜토리얼이다.

[기능 목차](README.md) · [이동](player.md) · [청소](cleaning.md) · [의뢰서](quest-letters.md)

## Unity에서 바로 실행하기

- 전체 흐름은 `Assets/_Project/Scenes/Main.unity`에서 Play를 누르거나 Lobby의 게임 시작 버튼으로 확인한다.
- 짧게 반복하려면 `Assets/_Project/Scenes/TestScenes/Tutorial_Test.unity`에서 Play를 누른다. 집과 게시판 주변만 남긴 씬으로, 빵집은 Main에서 확인한다. 테스트 씬은 빌드에서 제외한다.
- 두 씬 모두 같은 FirstMorning 프리팹을 사용한다. 도구 선택, 거리, 조준에 따라 안내가 달라진다. 안내판 아래 금색 막대는 FloorDirt.Progress를 사용한다. 조준 판정은 ToolWheel.TryGetFloorTarget으로 실제 청소와 공유한다.
- 문과 게시판을 등지거나 화면 밖으로 돌리고 E를 눌러 진행되지 않는지 확인한다. 다시 대상을 보며 2.35m 이내에서 E를 누른다. [시야 판정](../troubleshooting/first-morning-visibility.md)

## 진행 방법

1. Lobby.unity를 Play하고 게임 시작을 누른다. Main에서 3.6초 동안 베개에서 몸을 일으키고 침대 옆에 선다.
2. 마우스로 둘러보고 WASD로 시작점에서 0.85m 이상 이동한다.
3. 금색 마름모를 따라 현관 쪽 발자국으로 간다. 우클릭을 유지한 채 오른쪽 아래 대걸레를 선택하고 놓는다. 2.5m 안에서 발자국을 조준하고 좌클릭을 약 2초 유지한다. 중간에 놓으면 기존 청소 진척이 유지된다.
4. 청소가 끝나면 현관문 앞으로 가서 E를 누른다. 화면이 어두워졌다가 집 밖에서 게시판을 향해 밝아진다.
5. 집 밖 게시판 중앙에 의뢰서가 한 장만 보이는지 확인한다. 게시판 앞으로 이동해 E로 13번 ‘범인은 발굽이 넷’을 읽는다. E로 닫으면 자유 이동으로 돌아간다. 의뢰 수락 및 정산은 포함하지 않는다.

## 구성

- Main과 Tutorial_Test의 Guild square에는 종이를 따로 두지 않는다. FirstMorning 프리팹의 Guild board trim에 중앙 의뢰서와 핀, 글씨, 봉인을 한 세트만 둔다.

- Assets/_Project/Scenes/Main.unity에서 기존 플레이어를 재사용하고 Prefabs/Tutorial/FirstMorning.prefab에 플레이어, 카메라, 도구 휠과 대걸레 참조를 연결했다. Features/Environment/FirstMorning.cs가 진행 상태를 관리한다. 기존 빵집 입장 기능은 시장에 유지한다.
- CottageInterior-Refined.zip과 동일한 CottageInterior 프리팹을 중첩하고 벽과 천장을 가로 1.45배, 깊이 1.5배로 넓혔다. 약 8.7×6.75m다. 침대, 장식장과 식탁은 크기를 유지하고 재배치했다. [마루의 고정 그림자](../troubleshooting/first-morning-floor.md)
- 실내는 Main 안에서 마을과 분리한 공간이다. 현관에서 화면 전환으로 이동하고 실내는 비활성화한다. 재입장과 튜토리얼 완료 저장은 포함하지 않는다. 매번 Main 진입 시 시작한다. 반복 생성되는 오브젝트는 없다.
- 기존 PlayerHands와 ToolWheel의 선택 및 청소, FloorDirt의 완료 시 비활성화, QuestLetters.csv의 본문과 보상을 사용한다. [의뢰서 본문 표시](../troubleshooting/first-morning-letter.md)

## 확인 결과

Unity 6000.4.0f1 검증 복사본에서 Tutorial_Test 직접 실행과 Lobby 버튼을 통한 Main 진입을 각각 확인했다. 이동과 시점, 도구 입력 및 진행 메서드를 자동으로 실행했다. 2.34m에서 발자국을 조준해 대걸레로 닦고 현관과 게시판을 거쳐 13번 의뢰서를 열고 닫은 뒤 이동이 복구됐다. Main의 누락 스크립트는 0개였다. FirstMorningTests의 씬 연결과 빌드 목록 검사 3개를 통과했다. 로비 진입 자동 검사 중 에디터 SearchDatabase 인덱스 예외가 기록됐으나 진행 검사는 통과했다. 물리 키보드와 마우스를 이용한 수동 플레이는 확인하지 않았다.

## 5안 안내와 의뢰서

- FirstMorning.prefab의 Morning UI에 5안 Tool, Tasks, ActionPrompt, ProgressFill과 집·게시판·상점 아이콘을 배치했다. 기존 한글 폰트와 메시 참조를 사용한다. CanvasScaler는 1280×720 기준 Expand로 설정했다.
- FirstMorning.cs는 진흙을 닦는 단계에만 막대와 정수 퍼센트를 표시한다. BakeryEntrance.cs에서 같은 플레이어에게 보낸 문 열기·건너뛰기 안내는 튜토리얼 종료 후에도 표시한다. Tutorial_Test.unity는 #27 원본을 유지한다.
- FirstMorningTests.cs에서 두 씬의 UI 메시와 폰트 연결을 검사한다. Unity 6000.4.0f1에서 마을 전환 반영 후 EditMode 검사 51건 통과. Main 플레이 중 테스트 코드로 위치·청소량·상호작용을 지정해 이동, 56% 청소, 현관, 게시판, 13번 의뢰서, 완료, 빵집 안내를 캡처했다. 빵집 진입 조건은 true였으며 포커스가 없는 상태에서 안내 및 연출 메서드를 직접 호출했다. 실제 키 입력 검증은 별도다.

## Main 마을 전환

Main.unity의 FirstMorning.onFinished에 Forge HUD.SetActive(true)를 연결했다. 13번 의뢰서를 닫고 완료 안내가 3초 뒤 사라지면 기존 플레이어의 미니맵·잔액·진행률과 게시판·상점이 활성화된다. 의뢰서 열람과 게시판 의뢰 수락은 별개다. [마을 UI 검증](ui.md#main-마을-ui)

완료 후 게시판에서 13번을 수락하면 [작업 사이클](work-cycle.md)로 이어진다. 완료 안내 문구도 게시판에서 의뢰를 맡도록 바꿨다.
