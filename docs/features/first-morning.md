# 첫 아침

[기능 목차](README.md) · [이동](player.md) · [청소](cleaning.md) · [의뢰서](quest-letters.md)

## 플레이 순서

1. `Assets/_Project/Scenes/Lobby.unity`에서 Play 후 게임 시작을 누른다. `Main.unity` 또는 `TestScenes/Tutorial_Test.unity`에서 바로 시작할 수도 있다.
2. 침대에서 3.6초 동안 일어난 뒤 마우스로 둘러보고 WASD로 0.85m 이상 걷는다.
3. 마우스 오른쪽 버튼을 누르고 오른쪽 아래 대걸레를 선택한 뒤 놓는다. 2.5m 안에서 바닥 발자국을 조준하고 왼쪽 버튼을 약 2초 누른다. 청결도와 녹색 막대가 함께 증가한다.
4. 대걸레를 내려놓으면 현관 옆 실내 벽에 표시가 나타난다. 게시판이 화면 중앙에 오도록 2.35m 이내에서 E를 누른다. 집 밖으로 나가는 단계는 없다. Main에서는 4~6단계 대신 아래 [집에서 시작하는 작업 사이클](#집에서-시작하는-작업-사이클)을 따른다.
5. 13번 ‘범인은 발굽이 넷’을 읽고 Q로 닫으면 수락 없이 집에 남는다. 다시 열고 E로 수락하면 화면이 어두워지며 남문 마구간 입구로 이동한다.
6. 마구간에서 대걸레로 안장걸이까지 여섯 곳의 발굽 자국을 닦는다. 순서와 관계없이 남은 자국을 안내한다. 모두 닦으면 E로 마을에 복귀한다. 시장 빵집은 Main에서 방문할 수 있다.

## 구성

집의 마을 풍경은 `FirstMorning.prefab`의 `Home/MapBackground`에서 조정한다. 동·서쪽 창과 게시판이 없는 현관 옆 창에 맞춰 `HomeWindowVista`를 배치했다. [실내 창밖 배경과 확인 방법](daylight-backgrounds.md#공통-배경-프리팹)

- 두 씬에서 `Prefabs/Tutorial/FirstMorning.prefab`을 공유한다. `Features/Environment/FirstMorning.cs`가 플레이어 입력과 시점, 수락, 암전 전환을 담당한다. 테스트 씬은 빌드에서 제외한다.
- 확장한 CottageInterior 실내와 Blender로 제작한 `WallLetter.asset`을 사용한다. 현관 옆 게시판은 폭 2.4m이고 중앙에 의뢰서 한 장만 둔다. [게시판과 창문 겹침 해결](../troubleshooting/first-morning-board.md) 편지 본문과 목적지는 `Data/QuestLetters.csv`의 13번이다. 남문 마구간은 SouthStable 프리팹과 SouthStable_Test의 대걸레용 발굽 자국을 사용한다. 입장 전에는 마구간을 비활성화하고 도착 후에는 집을 비활성화한다. 이동 시 새 오브젝트를 만들지 않는다.
- 수락은 이번 플레이의 AcceptedLetter에 기록한다. 보상과 도구 조건이 다른 경제 계약 ST-01은 시작하지 않는다. 은화 지급과 영구 저장은 포함하지 않는다. 씬을 다시 열면 기상부터 시작한다.


## 5안 안내와 마을 전환

- FirstMorning.prefab의 Morning UI에 기존 5안 Tool, Tasks, ActionPrompt, ProgressFill과 아이콘을 유지한다. CanvasScaler는 1280×720 기준 Expand다. 집 안 청소와 마구간 실습에서는 청결도와 진행 막대를 표시한다.
- Main에서는 마을 복귀가 끝날 때 FirstMorning.onFinished가 Forge HUD를 활성화한다. 미니맵, 잔액, 상점이 이때부터 동작한다. 빵집 문 열기와 시점 연출 건너뛰기 안내도 유지한다. [마을 UI 검증](ui.md#main-마을-ui)
- Tutorial_Test의 실내 연습은 QuestManager의 완료 이력과 잔액을 변경하지 않는다. Main에서는 집 게시판의 13번이 [정식 의뢰와 은화 정산](work-cycle.md)이다.

## 검증 결과

- Unity 6000.4.0f1에서 FirstMorningTests 4개 통과. Main의 누락 스크립트 0개.
- 검증 복사본에서 Tutorial_Test 직접 실행과 Lobby → Main 자동 플레이를 확인했다. 집 청소, 의뢰서 닫기와 재열람, 수락, 남문 마구간 이동, 마을 복귀를 통과했다. Main에서 복귀 후 Forge HUD 활성화도 확인했다.
- 마구간 자국 한 곳은 대걸레 입력을 모의 실행하고 나머지 다섯 곳은 Clean 메서드로 완료했다. 로비 검사 중 UnityEditor.Search.SearchDatabase의 인덱싱 예외가 기록됐으나 플레이 검사는 끝까지 통과했다.

## 집에서 의뢰지로 이동

Main과 Tutorial_Test의 `Prefabs/Tutorial/FirstMorning.prefab`에서 [공용 로딩 화면](ui.md#의뢰지-로딩)을 사용한다. 수락한 의뢰의 내용과 진행률을 오른쪽 양피지에 표시한다. 마을 복귀는 기존 암전을 유지한다.

FirstMorning.cs에서 현장을 활성화하고 도착 위치를 정한 뒤 FieldAssets가 고유한 자원을 검사한다. 준비 건수를 전체 자원 수와 첫 화면 렌더 한 건의 합으로 나눠 표시한다. 플레이어 카메라 렌더까지 확인하면 100%가 된다.

다른 카메라의 렌더 완료는 무시한다. 전환이 끝나면 로딩 UI를 숨기고 조작을 복원한다. 렌더 이벤트 구독은 해당 카메라가 처음 그려지거나 컴포넌트가 비활성화되면 해제한다.

Unity 6000.4.0f1에서 FirstMorningTests와 WorkCycleTests 등 33건 통과. 로비부터 플레이하며 다섯 단계의 문구와 게이지, 첫 렌더 후 100%, 마구간 입장 후 조작 복원 확인.

`FirstMorning.cs`는 집의 진흙과 마구간 발굽 자국 6곳에 같은 청결도 계산을 사용한다. FirstMorning.prefab의 퍼센트 표시 기준은 마구간 입장 0%, 2곳 청소 후 33%, 완료 100%다. [튜토리얼 표시 폭 검증](../troubleshooting/tutorial-cleanliness-label.md) 의뢰서 열람과 마을 복귀 때는 막대를 숨긴다.

## 집에서 시작하는 작업 사이클

Main에서는 집 안 바닥 청소를 마치면 연습 마구간 대신 집 게시판의 정식 의뢰로 이어진다. FirstMorning의 `usesQuestBoard`가 켜진 씬에만 적용하며 Tutorial_Test는 기존 연습 흐름을 유지한다.

1. 바닥 청소 전에는 집 게시판이 비어 있다. 청소를 마치면 HUD가 켜지고 게시판 쪽에 표시가 나타난다.
2. 게시판에는 13번 마구간 한 장만 보인다. 수락하면 첫 아침 안내가 끝난다.
3. 의뢰를 마치면 집 게시판 앞으로 돌아온다. [공개 순서](work-cycle.md#게시판-공개-순서)에 따라 다음 의뢰서가 나타난다.
4. 집 안에서 현관문을 조준해도 이동 안내가 뜨지 않고 E를 눌러도 마을로 나가지 않는다. 의뢰를 마치고 돌아와도 같다. 왼쪽 도구 상점 간판은 E로 이용할 수 있다.

`Features/Environment/HomeEntrance.cs`가 상점 이동과 마을에서 집으로 들어오는 동작, 장소 이름, 마을 지도의 표시를 맡는다. 집 게시판은 Main의 `Home board and door` 아래에 배치하고 VillageInteractionView의 Board에 연결했다.

현관 변경 후 Unity Main의 실제 배치에서 문 앞 1.5m 조준 시 이동 대상이 없고, 문을 이동 처리에 직접 전달해도 이동이 시작되지 않음을 확인했다. 상점 간판과 상점 출구, 마을 쪽 현관은 각각 기존 안내를 반환했다. WorkCycleTests의 현관 왕복 검사는 집에 남는 검사로 변경했다. MapBoundaryTests는 기존 마을 기준점을 씬에서 찾아 경계 검사를 유지한다.

2026-12-23 WorkCycleTests의 HomeBoardRunsEachLetterAndReturnsHome에서 바닥 청소, 13·16·19·21·18·22번 수락과 완료, 집 복귀, 현관문 왕복을 확인했다. 청소와 문 이동은 메서드를 직접 호출했고 실제 마우스·키보드 입력은 검사하지 않았다.

의뢰 게시판과 서쪽 창 사이 벽에는 얻은 자격을 보여 주는 [자격증 게시판](license.md#집의-자격증-게시판)이 있다. 보기 전용이며 첫 아침 진행에는 관여하지 않는다.

## 집에서 상점으로 이동

2026-12-24 개발자 결정: 집 벽의 상점 간판을 조준하고 E를 누르면 상점 내부로 순간이동하고, 상점 문으로 나가면 집으로 돌아온다. 자세한 내용은 [마을 도구 상점](tool-shop.md#집에서-방문)에 있다.

2026-12-24 개발자 결정: 바닥 진흙을 닦기 전에는 집 게시판에 의뢰서가 없고, 닦으면 13번 마구간 한 장이 나타난다. 의뢰서를 정리하는 VillageInteractionView가 청소 뒤에 켜지므로, Main의 `Home quest papers` 아래 의뢰서 10장을 씬에서 꺼 두었다. 배치를 편집할 때는 해당 의뢰서를 잠시 켰다가 다시 끈다. WorkCycleTests의 HomeBoardRunsEachLetterAndReturnsHome에서 청소 전 0장, 청소 후 13번 한 장을 확인했다.

2026-12-24 게시판을 가리던 물통과 빗자루 2개를 현관 동쪽 구석으로 옮겼다. 한 메시로 합쳐진 `Sweeping kit`을 `Art/House/CottageInterior`의 `HomeBroomTall`, `HomeBroomShort`, `HomeBucket`, `HomeBucketWindow`로 나누고 FirstMorning.prefab의 `Home/Cleaning corner`에 따로 배치했다. Main과 Tutorial_Test에 함께 적용된다. 원래의 `Sweeping kit`은 이 프리팹에서 꺼 두었다.

Main과 Tutorial_Test가 공유하는 FirstMorning.prefab에서 Wall quilt의 로컬 Z를 1.68로 조정했다. Main에서 기상 후 침대 쪽을 돌아봤을 때 목재가 천을 가리지 않는 것을 확인했다. [침대 옆 벽걸이 겹침 해결](../troubleshooting/first-morning-quilt.md)

## 이어하기 검증

FirstMorning과 UserProgress에서 튜토리얼 완료 여부를 연동한다. Unity의 HomeBoardRunsEachLetterAndReturnsHome에서 새 게임의 기상·이동·바닥 청소·게시판 사용 통과.
