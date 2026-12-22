UIManager가 담당하는 화면 상태와 화면 간 전환을 기록한다.

[기능 목차](README.md) · [화면 설계](../../features/systems.md#화면-설계-제안)

## 담당 범위

화면별 진입·종료 조건과 표시 항목을 기록한다. 사용자 정보의 변경 기준은 [사용자 정보](user.md)에서 참조한다.

## 검증 방법

Play 전에 Canvas 또는 UI 프리팹을 열어 패널·버튼의 위치와 앵커를 확인하고, UIManager의 Inspector 참조가 해당 컴포넌트를 가리키는지 확인한다. Game 뷰에서 대상 해상도로 바꿔 플레이어가 볼 배치도 확인한다. [오브젝트와 UI 배치 규칙](../../AGENTS.md#오브젝트와-ui-배치)

로비에서 게임을 시작해 메인씬으로 이동할 때 열려 있는 화면과 입력을 받는 화면이 기대와 일치하는지 확인한다.

## 작업 기록

<!-- 작업할 때 관련 파일, 결정 사항, 실제 검증 결과와 해결 기록 링크를 여기에 추가한다. -->

### 물건 배치 안내

PlayerHands.cs와 Player_Test.unity에서 상자를 조준하면 집기 안내, 이동 중에는 배치·회전·복귀 안내를 표시한다.

### 상호작용 강조

- Player.prefab의 PlayerHands.cs가 InteractionGlow.cs와 InteractionGlow.shader로 빈손일 때 화면 중앙 점에서 2m 이내에 처음 맞은 HandItem 하나만 파랗게 강조한다. 조준을 벗어나거나 커서를 해제하면 강조가 사라진다. 상자나 책상을 옮기는 동안에는 배치 가능하면 파란색, 불가능하면 빨간색으로 표시한다.
- Player_Test에서 상자, 빗자루, 가운데 쓰레기, 빈 바닥을 순서대로 조준한다. Unity 6000.4.0f1 기본 렌더링 파이프라인과 Direct3D 11의 Play 모드에서 각 대상 선택과 빈 바닥 선택 해제를 확인했다. 캡처에서 가운데 쓰레기만 빛나고 바닥 조준 시 강조가 사라졌다. [배경이 파랗게 덮이는 문제](../troubleshooting/interaction-glow-background.md)

### 도구 휠

ToolWheel.cs가 Player.prefab의 UI/Wheel0~4.png 중 선택한 방향의 그림을 화면 하단 중앙에 표시한다. 구리색 강조 영역과 가운데 이름으로 선택을 확인한다. Play 모드에서 작은 천 추가 후 5개 구역을 확인하고 천·작은 솔·대걸레 전환을 검사했다. [도구 조작과 검증](tools.md)

창문 확대 중 PlayerHands.cs는 중앙 점 대신 WindowCleaning.cs의 하단 진행 막대를 표시한다. Play 모드에서 남은 오염량과 완료 시 자동 복귀를 확인했다.

PlayerHands.cs에서 [시체 운반](body-delivery.md) 중 조준한 빈 수레를 강조하고 좌클릭 인계 및 우클릭 내려놓기를 안내한다. 실제 마우스로 안내 문구는 확인하지 않았다.

PlayerHands.cs에서 [보자기](litter-bag.md) 수량은 화면 왼쪽 아래에, 보따리 운반과 수레 적재는 중앙에 안내한다. 수량 로직을 검사했고 실제 UI 문구는 미검증이다.

### 확정 디자인 · 05 대장간의 불씨

- [확정 화면](ux-ui/Preview/Forge.jpg) · [화면 흐름](ux-ui/Flow/05-Forge.svg) · 웹 기본값과 Unity 프로젝트에 05-Forge 적용. 01~04는 참조 검사 후 문서 비교본에 메타파일과 함께 보존했다.
- Player.prefab의 기존 Wheel0~4.png 연결과 입력 순서를 유지했다. 투명 여백을 포함한 텍스처로 1920×1080 기준 중심 (960, 702), 휠 영역 340×340을 맞췄다. 배경 블러 없음.
- Player_Test에서 우클릭 유지 후 위에서 시계 방향으로 빈손, 빗자루, 대걸레, 작은 솔, 작은 천 강조를 확인한다. Unity 6000.6.10f1 임시 프로젝트에서 191개 로드 확인. 6000.4.0f1 Play 모드는 미확인이다.

### 도구 상점

ShopScreen.prefab이 상품 16종의 목록, 상세, 구매 결과를 표시한다. Shop_Test에서 확인한다. [화면 구성과 검증](store.md#2026-12-22--도구-상점-화면)

### UX-01 · P1-B 화면 흐름과 상태

- [시안 5종 비교](ux-ui/Overview.png) · [오프라인 클릭 시안](ux-ui/index.html) · [Unity 적용과 검증 범위](ux-ui/README.md)
- [화면 제작 규격](../../features/graphics.md#p1--화면-제작-규격)과 [시제품 장부](../../features/systems.md#demo-data) 기준. 공통 화면 배치를 유지하고 문장, 장식, 색상과 상세 분기를 구분했다.
- Chrome에서 다섯 시안의 마구간 수거와 목공방 정산, 장비 구매와 절약 경로 확인. 가정집 선택 보상과 이동·저장 실패 재시도 별도 확인. Unity 6000.4.0f1 임포트 미검증.
- [3D 배경 적용 예시](ux-ui/Gallery.html) · 로비와 거점, 1인칭 HUD, 정산 전후를 투명 SVG와 참고 배경으로 분리했다. 현장 행동 버튼을 제거하고 조준 대상과 운반 상태에 맞춰 키 안내를 표시한다. Chrome에서 마구간 수거 우선·쓸기 우선 경로를 확인했다.
- [NPC 상호작용 시안](ux-ui/Preview/NPC.png) · [캐릭터 명세](../../features/graphics/characters.md)의 의뢰인 3명과 완료 답신 적용. 요청에 따라 현장 대화 추가. Chrome 5종에서 조준, E 대화, 요령 확인, Esc 복귀, 기존 정산 경로 확인.
- [도구 휠과 장식 테두리](ux-ui/Preview/Gear.png) · 우클릭 유지 후 방향 선택, 해제 시 장착. 5종 공통 가로 50%, 세로 65%, 340×340 기준. 중앙·Esc 취소, 미휴대·운반·대화 중 차단.
- [전문 작업과 창문 닦기](ux-ui/Preview/Special.png) · [전문 흐름도](ux-ui/Flow/Special-01-Guild.svg) · HR·YD·GD·PB·LS 2종과 마차 장비 교환을 별도 시안으로 구성했다. 가정집 창문은 별도 선택 목표로 추가했다. Chrome에서 오도구 차단, 창틀 독립 판정, 마차 맞교환, 잔디 2회 절단, 배치 거절과 수형 선택 확인.
- [양피지 의뢰서](ux-ui/Letters.html) · 원장 11건을 게임용 한국어 서한으로 각색했다. Chrome에서 전체 원본 로딩, 기본·전문 상세 연결, Esc 복귀와 선택 유지 확인.
- [게시판과 미션 HUD](ux-ui/Preview/Missions.png) · 양피지 원본 4열 2행, 조준·조건 확인·승인 이동, 좌측 미니맵·잔액·작업별 비율과 상단 필수 평균 게이지 적용. Chrome에서 5종 게시판 선택 및 수거 전후 표식, 마구간 0→50→100%, 평판 잠금과 이동 실패 재시도 확인.
- [거점 게시판 시점](ux-ui/Preview/Noticeboard.jpg) · 웹 시안 전용 CSS 3D 연출. 다섯 시안에서 8장 각각의 마우스 조준, 키보드 선택과 승인 이동 확인.
- [통합 상점](ux-ui/Preview/Shop.png) · [흐름도](ux-ui/Flow/Shop-01-Guild.svg) · 5종에서 상인과 진열대 접근, 60금화 구매·장착, 취소·잔액 부족·보유 차단 및 게시판 복귀 검증. 웹 시안 전용.
- [Unity UI 에셋](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Features/UI/MedievalUI) · 화면과 부품 5종, 의뢰서 포함 SVG 852개, 글꼴 3개와 각 라이선스. 웹 시안용 원본과 파일 일치, SVG XML 및 신규 메타 879개의 GUID 중복 없음 확인. Unity 6000.4.0f1 미설치로 에디터 임포트 미검증. 씬과 프리팹 변경 없음.

### Lobby 시작 메뉴와 크레딧

- Lobby.unity의 Lobby UI는 05-Forge의 lobby.svg, Corner.svg, Dialog.svg, CrestTrim.svg를 ForgeLayerImporter.cs와 ForgeVector.cs로 분리한 벡터 레이어를 사용한다. 1920×1080 기준 CanvasScaler Expand, 메뉴 버튼 480×76, 중심 간격 93. 화면 중앙에 프로젝트명을 고정한다.
- Core/Managers/LobbyUIManagers.cs가 게임 시작(Main), 설정, 게임 종료(에디터에서는 Play 종료)를 처리한다. 설정 닫기 또는 Esc로 복귀한다. 전체 음량은 AudioListener에, 음악과 효과음은 로비의 LobbyLute와 LobbyTap에 각각 적용한다. 로비 문구는 한국어·영어·중국어 간체·일본어·태국어를 지원한다. 설정을 닫을 때 PlayerPrefs에 음량과 언어를 저장한다.
- 설정 → 크레딧 → 좌우 버튼으로 출처와 라이선스를 전환하고 휠이나 스크롤바로 원문을 읽는다. 뒤로 또는 Esc로 설정에 복귀한다. 추가 고지문은 TextAsset으로 가져와 Inspector의 Credits 배열에 이름과 함께 지정한다. 5안 SVG에는 별도 라이선스가 동봉되지 않았다.
- ForgePreview에 로비 에셋 출처, UniRx 및 Unity UI·Input System 고지문을 포함한다. 기존 3종과 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc), [JP](https://github.com/google/fonts/tree/main/ofl/notosansjp), [Thai](https://github.com/google/fonts/tree/main/ofl/notosansthai)의 로비 전용 글자 부분집합 및 OFL 원문을 사용한다. 번역 문구를 늘릴 때 해당 폰트의 글자 포함 여부를 확인한다.
- Unity 6000.4.0f1 Play 검증 결과(3840×2160) — 메뉴·설정·크레딧 캡처, 배경 입력 차단, 고지문 10개 순환과 스크롤 끝, 음량 43/29/66%, 5개 언어 전환, 다시 Play 후 설정 복원, Main 전환과 종료 버튼의 Play 중지 확인. 독립 실행 빌드 종료는 미검증.
- 로비 배경은 Main Camera의 Skybox를 그대로 표시한다. 불투명한 전체 화면 배경 없이 Screen Space Overlay 메뉴만 배치하고, 설정·크레딧을 열 때만 반투명 막을 표시한다. 4K 캡처에서 지평선과 제목 외곽선, 두 팝업을 확인했다.

### 2026-12-22 · Lobby 경제 매니저와 메뉴 통합

- PR #18의 EconomyManagers와 PR #19의 로비 UI를 Lobby.unity에 함께 유지하고 씬 루트 참조를 합쳤다.
- `LobbyIntegrationTests.cs`로 Inspector 참조, 설정·크레딧과 게임 시작 후 경제 상태 유지를 확인한다. Unity 6000.4.0f1 배치 EditMode에서 기존 경제·상점 24건과 신규 통합 2건, 총 26건이 통과했다(실패·건너뜀 0). 게임 시작 버튼으로 Main에 이동한 뒤 같은 매니저, 100금화·1작업일 유지도 확인했다. 실제 장치 입력과 독립 실행 빌드 종료는 이번 검사에 포함하지 않았다.
- [병합 충돌 해결 기록](../troubleshooting/lobby-economy-ui-merge.md)

### 로비 UI 일괄 제공

- 프로젝트 폴더를 Unity 6000.4.0f1로 열고 `Assets/_Project/Scenes/Lobby.unity`에서 Play한다. 별도 글꼴 설치나 아카이브 해제 절차는 없다.
- `Features/UI/Lobby/LobbyUI.prefab`은 메뉴·설정·크레딧과 LobbyUIManagers를 함께 보관한다. 씬에는 이 프리팹 인스턴스와 기존 입력·카메라·경제 매니저가 있다. 프리팹에서 직접 편집할 수 있다.
- 벡터 32개는 `Lobby/Meshes`의 메시 9종을 공유한다. 05-Forge SVG 4개와 레이어 파일은 원본 검사용으로 유지한다. 런타임 글꼴 5개, 로비 음원 2개, 출처·라이선스 10개도 저장소에 포함한다. 나눔손글씨 펜은 기존 의뢰서용으로 유지한다.
- [로비 UI 누락 보고와 검증](../troubleshooting/lobby-ui-assets.md) · [기존 병합 충돌](../troubleshooting/lobby-economy-ui-merge.md)
- Unity 6000.4.0f1 검사 결과 — 기존 임포트 환경과 Library 없는 Git 파일 사본에서 LobbyIntegrationTests·EconomyManagersTests·ShopScreenTests 각 27건 통과(실패·건너뜀 0). 3840×2160 Play 화면에서 제목과 세 버튼 표시 확인.
