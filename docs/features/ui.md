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

PlayerHands.cs의 중앙 조작 안내는 화면 높이에 맞춰 확대하고 문구 길이에 맞춰 배경 폭을 조절한다. [4K 화면 재현과 검증](../troubleshooting/interaction-hint-scale.md)

PlayerHands.cs와 Player_Test.unity에서 상자를 조준하면 집기 안내, 이동 중에는 배치·회전·복귀 안내를 표시한다.

### 상호작용 강조

- Player.prefab의 PlayerHands.cs가 InteractionGlow.cs와 InteractionGlow.shader로 빈손일 때 화면 중앙 점에서 2m 이내에 처음 맞은 HandItem 하나만 파랗게 강조한다. 쓰레기는 아래의 빨간 테두리로 표시한다. 조준을 벗어나거나 커서를 해제하면 강조가 사라진다. 상자나 책상을 옮기는 동안에는 배치 가능하면 파란색, 불가능하면 빨간색으로 표시한다.
- Player_Test에서 상자, 빗자루, 가운데 쓰레기, 빈 바닥을 순서대로 조준한다. Unity 6000.4.0f1 기본 렌더링 파이프라인과 Direct3D 11의 Play 모드에서 각 대상 선택과 빈 바닥 선택 해제를 확인했다. 캡처에서 가운데 쓰레기만 빛나고 바닥 조준 시 강조가 사라졌다. [배경이 파랗게 덮이는 문제](../troubleshooting/interaction-glow-background.md)

### 치울 것 빨간 테두리

- 화면 중앙 점을 오염, 창문 얼룩, 쓰레기, 손으로 걷는 물건에 대면 그 하나에만 빨간 테두리가 나온다. 조준을 벗어나거나 다 치우면 사라진다. 오염과 창문은 2.5m, 쓰레기와 걷는 물건은 2m 안에서 표시한다.
- 쓰레기를 조준할 때 나오던 파란빛을 대신한다. 상자, 가구, 시체, 수레는 기존 파란 강조를 유지한다.
- 거미줄, 지푸라기, 창살처럼 틈이 있는 모양은 틈을 메운 뒤 가장 바깥 윤곽만 그린다. 메우는 폭은 `IMess.Gap`이 종류별로 정한다. 창문은 닦는 중에도 유리 바깥 테두리만 나온다.
- `Core/Interfaces/IMess.cs`를 DirtSurface, HandItem, PullAway가 구현하고, PlayerHands.cs의 `FindMess`가 대상을 고른다. `MessOutline.cs`와 `MessOutline.shader`가 그린다. 색과 굵기는 Player.prefab의 PlayerHands에서 조절한다.
- 검증(2026-12-24, Unity 6000.4.0f1 배치 모드): `MessOutlineTests`가 조준·거리 제한·부분 청소·완료·쓰레기·상자 제외와 거미줄 안쪽에 선이 없는 것을 검사한다. 목공소, 우물집, 작업 사이클 등 관련 검사와 함께 모두 통과했다. Player_Test, CarpentryInterior_Test, MoonWell_Test 캡처로 모양을 확인했다. 개발자가 Player_Test에서 직접 플레이해 확인했다.
- 남은 점: 목공소 창문의 창살 교차점에 작은 점이 남고, 손이 유리에 거의 닿으면 손 위에 선이 일부 겹친다.

### 도구 휠

ToolWheel.cs가 Player.prefab의 UI/Wheel0~4.png 중 선택한 방향의 그림을 원의 중심이 화면 가운데의 마우스 핀과 겹치게 표시한다. 구리색 강조 영역과 가운데 이름으로 선택을 확인한다. Play 모드에서 작은 천 추가 후 5개 구역을 확인하고 천·작은 솔·대걸레 전환을 검사했다. [도구 조작과 검증](tools.md)

창문 확대 중 PlayerHands.cs는 중앙 점 대신 WindowCleaning.cs의 하단 진행 막대를 표시한다. Play 모드에서 남은 오염량과 완료 시 자동 복귀를 확인했다.

PlayerHands.cs에서 [시체 운반](body-delivery.md) 중 조준한 빈 수레를 강조하고 좌클릭 인계 및 우클릭 내려놓기를 안내한다. 실제 마우스로 안내 문구는 확인하지 않았다.

PlayerHands.cs에서 [보자기](litter-bag.md) 수량은 화면 왼쪽 아래에, 보따리 운반과 수레 적재는 중앙에 안내한다. 수량 로직을 검사했고 실제 UI 문구는 미검증이다.

### 확정 디자인 · 05 대장간의 불씨

- [확정 화면](ux-ui/Preview/Forge.jpg) · [화면 흐름](ux-ui/Flow/05-Forge.svg) · 웹 기본값과 Unity 프로젝트에 05-Forge 적용. 01~04는 참조 검사 후 문서 비교본에 메타파일과 함께 보존했다.
- Player.prefab의 기존 Wheel0~4.png 연결과 입력 순서를 유지했다. 투명 여백을 포함한 텍스처로 1920×1080 기준 중심 (960, 702), 휠 영역 340×340을 맞췄다. 2026-12-24 중심을 화면 가운데 (960, 540)으로 옮겼다. 배경 블러 없음.
- Player_Test에서 우클릭 유지 후 위에서 시계 방향으로 빈손, 빗자루, 대걸레, 작은 솔, 작은 천 강조를 확인한다. Unity 6000.6.10f1 임시 프로젝트에서 191개 로드 확인. 6000.4.0f1 Player_Test의 4K Play 모드에서 [도구 휠 위치와 5종 강조](../troubleshooting/tool-wheel-offset.md)를 확인했다.

### 도구 상점

ShopScreen.prefab이 상품 16종의 목록, 상세, 구매 결과를 표시한다. Shop_Test에서 확인한다. [화면 구성과 검증](store.md#2026-12-22--도구-상점-화면)

### UX-01 · P1-B 화면 흐름과 상태

- [시안 5종 비교](ux-ui/Overview.png) · [오프라인 클릭 시안](ux-ui/index.html) · [Unity 적용과 검증 범위](ux-ui/README.md)
- [화면 제작 규격](../../features/graphics.md#p1--화면-제작-규격)과 [시제품 장부](../../features/systems.md#demo-data) 기준. 공통 화면 배치를 유지하고 문장, 장식, 색상과 상세 분기를 구분했다.
- Chrome에서 다섯 시안의 마구간 수거와 목공방 정산, 장비 구매와 절약 경로 확인. 가정집 선택 보상과 이동·저장 실패 재시도 별도 확인. Unity 6000.4.0f1 임포트 미검증.
- [3D 배경 적용 예시](ux-ui/Gallery.html) · 로비와 거점, 1인칭 HUD, 정산 전후를 투명 SVG와 참고 배경으로 분리했다. 현장 행동 버튼을 제거하고 조준 대상과 운반 상태에 맞춰 키 안내를 표시한다. Chrome에서 마구간 수거 우선·쓸기 우선 경로를 확인했다.
- [NPC 상호작용 시안](ux-ui/Preview/NPC.png) · [캐릭터 명세](../../features/graphics/characters.md)의 의뢰인 3명과 완료 답신 적용. 요청에 따라 현장 대화 추가. Chrome 5종에서 조준, E 대화, 요령 확인, Esc 복귀, 기존 정산 경로 확인.
- [도구 휠과 장식 테두리](ux-ui/Preview/Gear.png) · 우클릭 유지 후 방향 선택, 해제 시 장착. 5종 공통 가로 50%, 세로 약 60%, 340×340 기준. 중앙·Esc 취소, 미휴대·운반·대화 중 차단.
- [전문 작업과 창문 닦기](ux-ui/Preview/Special.png) · [전문 흐름도](ux-ui/Flow/Special-01-Guild.svg) · HR·YD·GD·PB·LS 2종과 마차 장비 교환을 별도 시안으로 구성했다. 가정집 창문은 별도 선택 목표로 추가했다. Chrome에서 오도구 차단, 창틀 독립 판정, 마차 맞교환, 잔디 2회 절단, 배치 거절과 수형 선택 확인.
- [양피지 의뢰서](ux-ui/Letters.html) · 원장 11건을 게임용 한국어 서한으로 각색했다. Chrome에서 전체 원본 로딩, 기본·전문 상세 연결, Esc 복귀와 선택 유지 확인.
- [게시판과 미션 HUD](ux-ui/Preview/Missions.png) · 양피지 원본 4열 2행, 조준·조건 확인·승인 이동, 좌측 미니맵·잔액·작업별 비율과 상단 필수 평균 게이지 적용. Chrome에서 5종 게시판 선택 및 수거 전후 표식, 마구간 0→50→100%, 평판 잠금과 이동 실패 재시도 확인.
- [거점 게시판 시점](ux-ui/Preview/Noticeboard.jpg) · 웹 시안 전용 CSS 3D 연출. 다섯 시안에서 8장 각각의 마우스 조준, 키보드 선택과 승인 이동 확인.
- [통합 상점](ux-ui/Preview/Shop.png) · [흐름도](ux-ui/Flow/Shop-01-Guild.svg) · 5종에서 상인과 진열대 접근, 60금화 구매·장착, 취소·잔액 부족·보유 차단 및 게시판 복귀 검증. 웹 시안 전용.
- [Unity UI 에셋](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Features/UI/MedievalUI) · 화면과 부품 5종, 의뢰서 포함 SVG 852개, 글꼴 3개와 각 라이선스. 웹 시안용 원본과 파일 일치, SVG XML 및 신규 메타 879개의 GUID 중복 없음 확인. Unity 6000.4.0f1 미설치로 에디터 임포트 미검증. 씬과 프리팹 변경 없음.

### Lobby 시작 메뉴와 크레딧

- Lobby.unity의 Lobby UI는 05-Forge의 lobby.svg, Corner.svg, Dialog.svg, CrestTrim.svg를 ForgeLayerImporter.cs와 ForgeVector.cs로 분리한 벡터 레이어를 사용한다. 1920×1080 기준 CanvasScaler Expand, 메뉴 버튼 480×76, 중심 간격 93. 화면 중앙에 프로젝트명을 고정한다.
- Core/Managers/LobbyUIManagers.cs가 이어하기와 새로하기(Main), 설정, 게임 종료(에디터에서는 Play 종료)를 처리한다. 설정 닫기 또는 Esc로 복귀한다. [SoundManager](sound.md)가 전체 음량을 AudioListener에 적용하고 로비와 각 의뢰 현장에서 음악 설정을 공유한다. 로비 버튼은 효과음 설정을 따른다. 로비 문구는 한국어·영어·중국어 간체·일본어·태국어를 지원한다. 설정을 닫을 때 PlayerPrefs에 음량과 언어를 저장한다.
- 설정 → 크레딧 → 좌우 버튼으로 출처와 라이선스를 전환하고 휠이나 스크롤바로 원문을 읽는다. 뒤로 또는 Esc로 설정에 복귀한다. 추가 고지문은 TextAsset으로 가져와 Inspector의 Credits 배열에 이름과 함께 지정한다. 5안 SVG에는 별도 라이선스가 동봉되지 않았다.
- ForgePreview에 로비 에셋 출처, UniRx 및 Unity UI·Input System 고지문을 포함한다. 기존 3종과 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc), [JP](https://github.com/google/fonts/tree/main/ofl/notosansjp), [Thai](https://github.com/google/fonts/tree/main/ofl/notosansthai)의 로비 전용 글자 부분집합 및 OFL 원문을 사용한다. 번역 문구를 늘릴 때 해당 폰트의 글자 포함 여부를 확인한다.
- Unity 6000.4.0f1 Play 검증 결과(3840×2160) — 메뉴·설정·크레딧 캡처, 배경 입력 차단, 고지문 10개 순환과 스크롤 끝, 음량 43/29/66%, 5개 언어 전환, 다시 Play 후 설정 복원, Main 전환과 종료 버튼의 Play 중지 확인. 독립 실행 빌드 종료는 미검증.
- LobbyUI.prefab의 첫 번째 자식 Stable background에 승인된 마구간 청소 시안 2안 원본(Features/UI/Lobby/StableCleaning.png, 1672×941)을 연결했다. RawImage는 클릭을 받지 않고 RGB 0.75로 표시한다. AspectRatioFitter의 Envelope Parent가 비율을 유지하며 화면을 채운다. 화면비에 따라 양옆 또는 위아래가 잘릴 수 있다. 기존 제목·메뉴·설정·크레딧 배치와 카메라는 유지했다.
- LobbyIntegrationTests.cs는 프리팹의 PNG 의존성, 배경 순서, 클릭 차단 여부, 종횡비, 화면 전체 표시와 렌더링을 검사한다. Lobby에서 Play한 뒤 메뉴와 설정·크레딧을 열어 글자와 버튼을 확인한다. PR 검증 시 기존 Library와 로컬 미추적 파일 없이 PNG와 .meta를 포함한 프로젝트를 별도로 임포트한다.
- Unity 6000.4.0f1 검증 결과. 3840×2160 로비·설정·크레딧 캡처에서 배경과 메뉴 표시 확인. main 7a96b26의 추적 파일과 변경된 PNG·메타·프리팹·테스트만 별도 폴더에 복사해 최초 임포트 후 LobbyIntegrationTests 3건 통과. ShaderGraph GUID 오류는 [기존 기록](../troubleshooting/lobby-economy-ui-merge.md)과 같이 Unity 자동 변환 후 컴파일 완료.

### 2026-12-22 · Lobby 경제 매니저와 메뉴 통합

- PR #18의 EconomyManagers와 PR #19의 로비 UI를 Lobby.unity에 함께 유지하고 씬 루트 참조를 합쳤다.
- `LobbyIntegrationTests.cs`로 Inspector 참조, 설정·크레딧과 게임 시작 후 경제 상태 유지를 확인한다. Unity 6000.4.0f1 배치 EditMode에서 기존 경제·상점 24건과 신규 통합 2건, 총 26건이 통과했다(실패·건너뜀 0). 게임 시작 버튼으로 Main에 이동한 뒤 같은 매니저, 100금화·1작업일 유지도 확인했다. 실제 장치 입력과 독립 실행 빌드 종료는 이번 검사에 포함하지 않았다.
- [병합 충돌 해결 기록](../troubleshooting/lobby-economy-ui-merge.md)

### 로비 UI 일괄 제공

- 프로젝트 폴더를 Unity 6000.4.0f1로 열고 `Assets/_Project/Scenes/Lobby.unity`에서 Play한다. 별도 글꼴 설치나 아카이브 해제 절차는 없다.
- `Prefabs/UI/Lobby/LobbyUI.prefab`은 메뉴·설정·크레딧과 LobbyUIManagers를 함께 보관한다. 씬에는 이 프리팹 인스턴스와 기존 입력·카메라·경제 매니저가 있다. 프리팹에서 직접 편집할 수 있다.
- 벡터 32개는 `Lobby/Meshes`의 메시 9종을 공유한다. 05-Forge SVG 4개와 레이어 파일은 원본 검사용으로 유지한다. 런타임 글꼴 5개, 로비 음원 2개, 출처·라이선스 10개도 저장소에 포함한다. 나눔손글씨 펜은 기존 의뢰서용으로 유지한다.
- [로비 UI 누락 보고와 검증](../troubleshooting/lobby-ui-assets.md) · [기존 병합 충돌](../troubleshooting/lobby-economy-ui-merge.md)
- Unity 6000.4.0f1 검사 결과 — 기존 임포트 환경과 Library 없는 Git 파일 사본에서 LobbyIntegrationTests·EconomyManagersTests·ShopScreenTests 각 27건 통과(실패·건너뜀 0). 3840×2160 Play 화면에서 제목과 세 버튼 표시 확인.

### 05-Forge 테스트 씬

- Scenes/TestScenes 아래 13개 씬에 배치했다. 1920×1080 기준 CanvasScaler Expand, SVG 레이어와 Unity 메시를 Features/UI/ForgeTests에 함께 둔다. Game 뷰에서 실행 전 배치를 편집할 수 있다. 빌드에는 Lobby·Main만 유지한다.
- 일반 11개 씬은 Location.prefab의 장소·구분·아이콘을 씬별로 지정한다. 좌측 상단에 5안 Map-ST.svg의 지도 테두리·격자·방향 표시, field1-4-0.svg의 지갑과 작업 패널을 개별 ForgeVector로 배치한다. 지도 내부는 편집 시 씬 BoxCollider의 XZ 범위를 투영한 약도다. 플레이어가 있는 4개 씬에서 이동·회전을 반영하며 수레·쓰레기는 해당 대상이 있을 때 표시한다. 수거한 쓰레기는 표식이 사라진다.
- Features/UI/ForgeTests/FieldHudView.cs는 EconomyManagers 프리팹의 UserManager.Changed를 구독해 금화·은화 잔액을 갱신한다. 고정 시안 금액을 사용하지 않는다. 청소 대상이 있는 씬에서는 FloorDirt.RequiredTool별 진행률과 창문 진행률을 구분한다. Player_Test에서 이동·회전 → 지도 화살표 갱신, 쓰레기 수거 → 해당 표식 제거, 빗자루로 재 쓸기 → 빗자루 항목 및 전체 게이지 변화 확인.
- BakeryInterior, BellTowerInterior, Player, SouthStable, Village는 우클릭 도구 선택 안내를 우측 상단에 배치한다. Cleaning_Test는 청소 대상이 없어 의뢰 대기 상태로 시작한다.
- BakeryInterior, Player, SouthStable의 SurfaceProgressView는 Inspector에 연결된 오염 대상 18·61·6개의 잔여 비율과 남은 수를 표시한다. 상단 오염 숫자는 100에서 대상별 평균 제거율의 정수 퍼센트를 뺀 값이다. 미완료 대상이 있으면 최소 1%, 전부 제거하면 0%다. 초록 막대는 100에서 이 숫자를 뺀 제거율만큼 채워진다. 의뢰가 없을 때의 현장 수치이며 의뢰 정산과 독립적이다. [PR #23](https://github.com/donggeunchoi/Medieval-Cleaner-Simulator/pull/23) 통합 후 Player_Test의 바닥 60곳과 창문 1곳을 Inspector에 연결했다.
- Economy_Test는 EconomyLedgerView에서 실제 작업일·잔액·평판·미납액을 표시한다. Shop_Test는 기존 상점에 은화 잔액과 가격 표시를 연결하고 하단 테스트 버튼을 5안 프레임으로 배치했다. [상점 데이터와 검증](store.md)
- PR #23 및 미니맵·잔액 통합 후 Unity 6000.4.0f1 EditMode 및 Play 전환 검사 44건 통과(실패·건너뜀 0). 통합 전 13개 씬 3840×2160 캡처에서 화면 배치 확인. 남문 마구간 부분 제거 8%, 한 묶음 제거 16%, 전체 제거 100%를 확인했다. 최초 셰이더 컴파일 중 청록색으로 보인 배경은 컴파일 완료 후 다시 촬영해 확인했다.

### #24 이후 현장 게이지와 마을 상호작용

- 11개 현장 씬에 상단 게이지와 잔여 수를 배치했다. SurfaceProgressView는 진행 중인 계약이 있으면 StoreManager.Changed를 받아 필수 목표별 평균 완료율과 미완료 목표 수를 표시한다. 마을·게시판·상점에서는 청결도 막대와 잔여 수를 숨긴다.
- Village_Test의 길드 광장 게시판 앞에서 시작한다. (아래 게시판 조작은 [작업 사이클](work-cycle.md) 이후 은화 의뢰서로 바뀌었다.) Game 창 클릭 후 종이를 조준하고 E나 좌클릭으로 열람한다. VillageInteractionView의 접근 범위는 3m이며 시선이 벗어나거나 멀어지면 창이 닫힌다.
- 도구 상점 내부 세 벽에 상품 16개를 배치했다. 시선 방향의 상품 이름·효과·가격·구매 조건을 보여 준다. E로 StoreManager.Purchase를 호출한다. 상품별 표시는 ShopScreen의 아이콘과 상점 카탈로그를 사용한다.
- Unity 플레이 검사에서 ST-01 수락 후 ReportProgress로 흙 10, 짚 1을 순서대로 전달해 50%, 100%를 확인했다. 검사 코드로 정산 후 상품 앞에 이동해 넓은 빗자루 구매 시 100→40금화와 보유 상태를 확인했다. 현장 이동과 목표 보고·정산은 자동화된 플레이 기능에 포함되지 않는다.
- #24 경로 반영 후 Unity 6000.4.0f1 회귀 검사 45건 통과, 실패·건너뜀 0건. 로비·메인·13개 테스트 씬의 누적 실행 시간 각각 15초 이상, 3840×2160 캡처 39장 확인. Main에는 플레이어가 없고 마을 검사는 Village_Test를 별도로 열어 진행했다.

### PR #25·#26 통합

Player_Test의 HUD·경제 매니저와 새 의뢰 오염·거미줄·벽 관통 방지 기능을 함께 유지했다. 현장 진행률과 도구별 진행률의 Inspector 참조를 기존 61개에서 72개로 확장했다. 오염 69개와 창문 3개를 전부 청소하면 현장 게이지가 100%가 된다. 청소와 의뢰 정산의 자동 연결 범위는 바꾸지 않았다.

`ForgeSceneTests.cs`의 기존 씬 검사와 새 통합 회귀 검사로 참조 누락·기능 소실을 확인한다. 실제 검사 결과와 재발 확인 방법은 [씬 병합 해결 기록](../troubleshooting/lobby-economy-ui-merge.md#player_test에서-같은-원인-재발--pr-25와-26)을 참고한다.

## Main 마을 UI

Main.unity에 Village_Test의 HUD, 게시판 상호작용, 상품 16종을 배치했다. FirstMorningTests.cs에서 초기 숨김, 완료 이벤트, 플레이어와 상품 연결, 진열 범위를 검사한다.

Play에서 첫 아침 완료 후 게시판을 조준하면 의뢰 정보, 도구 상점에서 상품을 조준하면 가격과 보유량이 표시된다. Unity 6000.4.0f1 자동 플레이에서 테스트 코드로 의뢰 진행량을 지정해 0→50→100%를 확인했다. 정산 뒤 넓은 빗자루 구매로 금화 100→40, 보유량 0→1을 확인했다. 빵집 내부에서도 HUD와 둘러보기 안내가 함께 표시됐다. 실제 키 입력과 청소부터 정산까지의 전 과정은 미검증이다.

[상품 좌표 이탈 해결 기록](../troubleshooting/main-shop-display-offset.md)

## PR #28 통합 검증

a685e88의 Player_Test.unity와 ForgeSceneTests.cs를 유지했다. 현장 집계는 바닥·벽 오염 75개와 창문 3개다. 시작점 왼쪽 뒤 방패에서 작은 솔로 칠 조각 2개, 작은 천으로 녹물과 황동 때 각 2개를 제거한다. 자동 플레이에서 해당 도구로 Clean을 호출해 잔여 수 78→76→74→72와 진행률 0→2→5→7%를 확인했다. Main의 첫 아침, 게시판, 구매와 빵집 안내도 재확인했다. Unity 6000.4.0f1 전체 EditMode 52건 통과. 실제 마우스 입력은 검증 범위에서 제외했다.

## 게시판과 현장 게이지 · 작업 사이클

Main, WorkCycle_Test, Village_Test의 QuestPapers.prefab에 종이를 한 장에 12장씩 2행 6열로 배치했다. R은 다음 장, Shift+R은 이전 장으로 이동한다. VillageInteractionView.cs가 3m 안에서 시선과 종이의 교점을 검사한다. 빈 공간과 좌우키로는 선택되지 않는다. E나 좌클릭으로 QuestDetails.prefab을 열면 QuestDetails.cs가 CSV 원문, 목표·도구, 보상과 수락 조건을 표시한다. 거절 또는 Esc는 의뢰 상태를 바꾸지 않는다.

QuestManager.cs는 [수락 가능 목록](work-cycle.md#게시판-공개-순서)을 검사한다. Village_Test에는 현장이 없어 모두 열람 전용이다. Main의 첫 아침에서는 집 안 게시판에 13번 한 장만 표시한다. 마구간 연습을 마치고 마을에 복귀하면 야외 게시판의 개별 종이를 선택한다.

Unity 6000.4.0f1 Main 자동 플레이에서 10종 열람, 거절, 잠금 및 해금, 현장별 지도, 보상과 복귀를 확인했다. 위치와 진행량을 테스트 코드로 제어하고 Unity 버튼에 클릭 이벤트를 전달했다. 실제 마우스·키보드 입력은 별도 확인 대상이다. [지도 복구 기록](../troubleshooting/quest-field-map.md)

## 현장 지도의 오염과 쓰레기

의뢰 현장에 들어가면 왼쪽 위 지도에 아직 치우지 않은 대상을 실제 위치에 표시한다. 오염은 번진 모양 그대로 짙은 청회색 얼룩으로, 주울 쓰레기는 다른 씬의 쓰레기 핀과 같은 붉은 조각으로 그린다. 창문과 벽의 오염은 벽을 따라 놓인 띠로 보인다. 바닥 오염은 닦을수록 옅어지고 다 닦으면 사라진다. 쓰레기는 보자기에 담기면 사라진다. 마을 지도에는 표시하지 않는다.

- `Features/UI/MapDebrisView.cs`가 표식 전체를 메시 하나로 그린다. Main과 WorkCycle_Test의 MapFrame 아래 Debris에 배치했고, 색과 최소 크기는 Inspector에서 조절한다.
- 대상 목록은 `QuestField`에 연결된 오염과 쓰레기를 그대로 쓴다. 새 현장은 FieldHudView의 Plans에 도면을 추가하면 함께 표시된다. `QuestField.ProgressChanged`가 올 때만 다시 그린다.
- 오염 모양은 `DirtSurface.DirtyShare`가 8×8칸으로 나눠 알려 준다. 도면 배율이 1m에 6px보다 작은 넓은 현장은 오염 한 곳을 한 칸으로 그린다. [기사 훈련장](knight-training-yard.md)이 여기에 해당한다.
- 층이 있는 현장은 FieldHudView의 Plans 항목에서 Floors에 층별 도면과 바닥 높이를 아래층부터 넣는다. 플레이어가 있는 층의 도면과 오염만 보이고, 다음 층 바닥까지 1m가 남으면 도면이 바뀐다. [성벽 망루](wall-watchtower.md)가 이 방식을 쓴다. 현장 하나만 여는 테스트 씬은 Preview Floors에 같은 값을 넣는다.
- Floors를 비워 둔 종탑은 높이를 구분하지 않고 한 도면에 겹쳐 보인다.
- 이 기능은 QuestField를 쓰는 현장에 적용된다. 단독 테스트 씬(Player_Test, SouthStable_Test, BakeryInterior_Test 등)의 지도는 기존 표시를 유지한다.

확인 절차: WorkCycle_Test에서 Play → 13번 수락 → 지도에 발굽 자국 표시 → 대걸레로 닦으면 해당 자국이 옅어지다 사라짐. 66번에서는 나무 조각을 주울 때마다 붉은 조각이 하나씩 사라진다.

검증: 2026-12-23, Unity 6000.4.0f1 배치 모드. WorkCycleTests가 세 현장에서 표식이 도면 안에 그려지고 청소와 수거 뒤 사라지는지 검사한다. 전체 EditMode 121건 통과, 실패·건너뜀 0건. Main과 WorkCycle_Test의 세 현장 지도를 캡처해 위치와 색을 확인했다. 개발자가 WorkCycle_Test의 빵집 현장을 직접 플레이해 지도 표시를 확인했다.


## 보상 수령 HUD

표시 문구는 `UIManager.RewardLabel`로 통일했다. `VillageInteractionView`, `QuestDetails`, `WorkCycle`에서 같은 의뢰의 은화와 XP를 표시한다.

`Main`, `Village_Test`, `WorkCycle_Test`의 Forge HUD 아래에 평판과 경험치 텍스트를 배치했다. `Core/Managers/UIManager.cs`가 최초 표시 후 `UserManager.RewardCompleted`의 true 알림 또는 별도 `GameReset` 알림을 UniRx 메인 스레드에서 받아 두 값을 다시 읽는다. 새 게임 초기화는 수령 횟수에 포함하지 않는다. `ShopScreen.cs`와 `EconomyLedgerView.cs`의 평판도 같은 구독 방식을 쓴다. 잔액과 구매 정보는 기존 변경 알림을 유지한다.

`QuestManager`가 진행 단계를 관리한다. UI는 의뢰 수락, 청소 진행, 구매, 실패한 정산에서 평판과 경험치를 새로 읽지 않는다. 확인 절차는 `Tests/Editor/WorkCycleTests.cs`의 실제 수령 전후 경험치와 100 XP 도달 시 평판 비교와 `EconomyManagersTests.cs`의 중복 수령 알림 횟수 검사다.

Unity 6000.4.0f1에서 관련 테스트 60건 통과. WorkCycleTests 8건, EconomyManagersTests 25건, ForgeSceneTests 18건, FirstMorningTests 4건, LobbyIntegrationTests 3건, ShopScreenTests 2건.

- 플레이 자동 검증 · 로비 → 첫 아침 → 마구간·종탑·빵집 7회 정산 · 중복 입력 14회 중 알림 7회
- 누적 은화 163 · 90 XP → 100 XP → 평판 1 · 잔여 0 XP

검증 사본에서 Unity를 시작할 때 발생한 [검색 인덱스 예외와 복구 절차](../troubleshooting/editor-search-index.md).

## 의뢰지 로딩

2안 적용. `Prefabs/UI/QuestLoading.prefab`과 `Features/UI/QuestLoading/QuestLoadingView.cs`를 첫 아침과 정식 의뢰에서 공유한다. 수락한 의뢰 번호·장소·본문 첫 문단·의뢰인과 [준비 단계별 진행률](first-morning.md#집에서-의뢰지로-이동)을 표시한다.

배경은 RawImage에 할당한 정적 Texture2D다. 남문 마구간(13)은 StableCleaning.png와 StableB.jpg, 수도원 종탑(03)은 TowerA/B.jpg, 시장 빵집(66)은 BakeryA/B.jpg, 성문 필경소(16)는 ScriptoriumA/B.jpg, 물레방앗간(19)은 WaterMillA/B.jpg, 마을 목공소(21)는 CarpentryA/B.jpg, 항구 생선 가판대(18)는 FishQuayA/B.jpg, 성벽 망루(22)는 WatchtowerA/B.jpg, 나루터 뱃사공 오두막(32)은 FerrymanA/B.jpg, 기사 훈련장(07)은 KnightYardA/B.jpg, 수도원 양봉장(40)은 MonasteryApiaryA/B.jpg, 항구 여관(09)은 HarborInnA/B.jpg, 왕궁 대광장(12)은 RoyalPlazaA/B.jpg, 국경 요새(59)는 BorderFortA/B.jpg, 왕궁 동쪽 성루(53)는 EastRampartA/B.jpg를 세션 내 현장별로 교대한다. 배경 전용 3D 씬이나 카메라는 없다.

Unity 플레이에서 세 현장을 각각 두 번 방문해 배경 6종과 의뢰서 내용 확인. 실제 플레이어 카메라의 첫 렌더 완료 후 100% 확인.

## 미션 상단 청결도

`Features/UI/ForgeTests/SurfaceProgressView.cs`에서 현장·필수 목표·배치 오염의 완료율을 청결도로 표시한다. 미완료 대상이 있으면 최대 99%, 모두 완료하면 100%다. 녹색 막대는 표시값과 같은 비율로 채운다. 남은 오염 개수는 계속 줄어든다. 청소 판정과 보상 계산은 그대로 유지한다.

Main과 단독 테스트 씬, RemainingHud.prefab의 Category를 청결도로 변경했다. FieldHudView.cs의 도구별 수치도 완료율을 표시한다. Unity 6000.4.0f1 WaterMillInterior_Test에서 11개 대상을 순서대로 청소하며 12단계를 확인했다. 11·6·0개 남았을 때 청결도 0·45·100%, 녹색 막대 너비 0·0.45·1이었다. ForgeSceneTests의 4성 현장 15건과 마구간·플레이어·마을 진행 검사 3건이 통과했다. Main의 전체 의뢰 순환 검사는 이번에 실행하지 않았다.

## 4성 단독 현장 HUD

[4성 의뢰 15건](four-star-quest-props.md)의 테스트 씬에 `Prefabs/UI/RemainingHud.prefab`과 기존 EconomyManagers를 배치했다. 지도·잔액·장소·평판·경험치·도구별 완료율·도구 안내를 기존 5안 구성으로 표시한다. 플레이어와 모든 청소 대상을 Inspector에서 직접 연결한다.

- `FieldHudView.cs`와 `MapDebrisView.cs`는 현장별 평면도 위에 플레이어 방향과 남은 대상을 표시한다. 평면도는 씬의 충돌체를 기준으로 에디터에서 만든 정적 이미지다. 지형이나 대상 배치 변경 시 기준점·축척·평면도를 함께 확인한다.
- `FieldPreview.cs`는 별도 4성 CSV에서 씬의 번호와 일치하는 장소·의뢰인·본문 첫 문단을 읽는다. `QuestLoadingView.cs`가 2안 양피지와 `QuestLoading/StarFour`의 현장별 정적 JPG 두 장을 같은 에디터 세션에서 교대로 표시한다. 로딩 배경용 카메라는 없다.
- 단독 씬 Play 진입 시 에디터 준비 표시가 먼저 나타나고 Awake에서 2안 로딩 화면으로 전환한다. 에디터에서는 셰이더 컴파일과 플레이어 카메라 렌더 신호를 기다린다. Play를 누르기 전의 에셋 임포트는 포함하지 않는다. 단독 씬 진입으로 정식 의뢰를 수락하거나 보상을 지급하지 않는다.
- `VillageInteractionView.cs`는 Main·WorkCycle_Test·Village_Test의 청결도 막대와 잔여 수를 작업 중이거나 정산 직전인 경우에만 표시한다. 튜토리얼은 [첫 아침](first-morning.md) 전용 안내를 사용한다.

검증은 `ForgeSceneTests.cs`의 15개 씬 참조 검사와 `WorkCycleTests.cs`의 마을·작업·정산 전환 검사로 재현한다. 각 현장의 Play에서 의뢰서, 지도, 잔액, 청소 완료 후 핀 제거와 청결도 100%를 확인한다.

청결도 전환 전 기록. Unity 6000.4.0f1에서 관련 테스트 61건 통과. 양피지 표시 비율 조정 후 씬 참조 검사 16건 재통과. 별도 플레이에서 15개 현장의 212개 대상을 청소 메서드로 처리해 각 단계의 잔량과 막대 폭, 완료 시 0%를 확인했다. 씬별 로딩 화면을 두 번 호출해 정적 배경 30장의 교대를 확인했다. Main의 게시판·상품·상인 화면에서 오염 막대와 잔량이 모두 숨겨지고 마구간 진입 시 다시 나타나는지 캡처로 확인했다.

### 로딩 중 예외 처리

- `Editor/FieldPreviewLoading.cs`는 4성 테스트 씬의 Play 전환 중에만 에디터 진행 창을 사용한다. `Core/Managers/LobbyUIManagers.cs`는 게임 시작 직후 버튼에 현재 언어로 로딩 문구를 표시하고 다음 프레임에 Main 로드를 시작한다. 버튼의 수치는 비동기 로드 진행률이며 현장 렌더 단계와 별개다.
- `FieldPreview.cs`는 4성 CSV가 없거나 의뢰 행을 읽을 수 없을 때 번호를 유지하고 정보 누락 안내를 표시한다. 정식 의뢰나 보상 데이터는 변경하지 않는다. [로딩 도중 종료 처리](../troubleshooting/field-preview-exit.md)
- QuestLoadingView.cs와 FieldAssets.cs는 현장을 활성화한 뒤 준비가 끝난 고유 리소스 수를 전체 수와 첫 카메라 렌더 한 건의 합으로 나눈다. 텍스처, 머티리얼, 메시, 오디오를 확인한다. 준비 전에는 0%, 대상 카메라 렌더 완료 시 100%다. 제한 시간으로 건너뛰지 않는다. [로딩 검증](../troubleshooting/field-loading-readiness.md)

청결도 전환 전 기록. 4성 15개 현장의 212개 대상을 순서대로 제거하면서 잔량 숫자와 초록 막대 폭의 합이 100%인지 확인했다. 4성 씬별 조작 검사 65건 중 초기 종료 오류 2건을 수정한 후 재검사했다. 로비·의뢰·HUD·CSV 검사까지 합쳐 중복 제외 120건 통과.

### PR #45·#46 통합

필경소 16번의 지도·현장·보상을 유지하며 4성 HUD·상인 대화를 통합했다. 기존 도구 상점 씬도 [HUD 참조를 연결](../troubleshooting/tool-shop-hud-references.md)했다.

검증: Unity 6000.4.0f1에서 배치 164건과 창 모드 3건, 총 167건 통과. 로비→튜토리얼→Main 상인·상품 조준→필경소의 실제 카메라 로딩, 100→90→0% 오염 표시와 은화 18·경험치 10 지급을 자동 검사했다. E키 입력은 가상 입력으로 검사했으며 사람이 직접 플레이한 확인은 아니다.

### 필경소·방앗간·목공소 단독 현장

GateScriptorium(16), WaterMill(19), Carpentry(21)의 외관·실내 테스트 씬은 FieldPreview.cs에서 같은 의뢰 번호로 CSV와 2안 로딩 배경을 선택한다. 평판·경험치는 기존 UIManager가 표시한다. 실내만 청결도와 지도 오염 표식을 표시한다. ToolShop_Test 외관에서도 오염과 잔량을 숨겼다. Main과 의뢰 보상 데이터는 유지했다.

Unity 창 모드 8씬에서 외관·상점 표시와 실내 29개 대상 청소 전후 확인. [수정 파일 역할과 ForgeSceneTests.cs 재검사 절차](../troubleshooting/field-preview-visibility.md)

### 실내 도구 상점 1안

[상품 배치와 검사](tool-shop.md) · VillageInteractionView.cs에서 판매 상품은 가격·효과·구매 안내를, 기본 지급 대걸레는 용도와 선택 방법을 표시한다. [입장 시 상품 안내가 진열대를 가리는 문제](../troubleshooting/shop-entry-focus.md)를 수정했다.

### 정식 의뢰 현장 지도

- `Main.unity`와 `WorkCycle_Test.unity`에서 `WorkCycle`이 마을 위치 카드와 지도 위의 현장명 표시를 전환한다. 복귀 시 마을 카드를 복원한다. 지도 아래에는 화폐와 평판·경험치를 모았다.
- `FieldMapFrame.asset`은 기존 MapFrame의 겹친 바탕을 안쪽에서 걷어 내고 반투명 바탕 한 겹과 격자를 남겼다. 테두리와 핀은 불투명하게 유지하고 도면 알파는 0.68로 설정했다.
- `MapDebrisView.cs`에서 지도 좌상단 방향의 빛을 각 표식에 적용한다. 오염 하나의 모든 칸에 같은 방향의 명암을 연속으로 보간한다. 기존 메시 정점 수와 진행도별 투명도, 층 전환 및 제거 조건은 유지한다.
- 32번 수락 후 지도의 현장명, 배경 비침, 잔여 오염과 쓰레기 명암을 확인한다. [의뢰서 및 완료 UI](work-cycle.md)
- Unity 6000.4.0f1의 WorkCycle_Test에서 32번 지도와 표식, 현장명 및 포기창의 표시를 확인했다. 기사 훈련장 WideFieldStaysLight의 지도 생성 측정값은 0.40ms였으며 기존 정점 수 검사를 통과했다.

### HUD 투명도

- RemainingHud.prefab 및 동일 HUD가 있는 38개 씬의 청결도 패널, 게이지, 재화, 평판·경험치, 남은 오염, 도구 선택 바탕 알파는 202/255다. Purse.asset, ReputationFrame.asset, ProgressFrame.asset은 안쪽에서 여러 배경이 겹치지 않도록 테두리를 분리한다. 텍스트는 기존 색상을 유지한다. 남은 오염 39곳과 도구 선택 23곳은 평판 패널과 같은 배경 메시를 공유한다. 공용 프리팹을 포함한 수치다.
- WorkCycle_Test의 남문 마구간에서 카메라를 움직여 기둥과 벽이 배경을 통해 보이는지 확인한다.

Unity 6000.4.0f1에서 HUD, 로딩, 첫 아침, 로비, 저장 및 의뢰 포기 검사 82건 중 최초 78건 통과. [테스트 경로 보정](../troubleshooting/user-progress-test-lock.md) 후 Game 뷰에서 실패 4건을 포함한 8건을 재실행해 모두 통과했다.

최종 변경 후 Unity 6000.4.0f1에서 로비·저장·로딩·첫 아침·청결도·의뢰 포기 19건 재검사 통과. WorkCycle_Test의 남문 마구간에서 남은 오염, 도구 선택, 평판, 재화 패널의 실제 CanvasRenderer 메시에서 알파 202를 확인하고 Game 화면을 캡처했다.

## 로비 번역 표시

LobbyUIManagers의 설정 항목은 로비 언어임을 표시한다. 각 언어에서 설정 제목과 로비 메뉴의 번역 범위를 확인한다.

## 안정성 개선 검증 기준

진열대와 상세 정보에서 동일한 보유 상태를 표시한다. 감도는 다시 실행해도 유지한다. 저장 대기 시 재시도를 제공한다.

VillageInteractionView·FirstPersonPlayer·GamePauseMenu·ShopScreen 변경. [4K 상점 검사](../troubleshooting/shop-layout-click.md) 통과. 감도 재실행과 키보드 전 구간은 직접 확인 필요.

WorkCycle.prefab의 제목 4곳은 기존 글자 크기 이내에서 긴 제목을 자동 축소한다. 최신 게시판 프리팹 연결과 메인씬 순회 검사 통과.

VillageInteractionView는 의뢰가 갱신되면 장별 공개 상태를 저장한다. 플레이 중에는 현재 장의 종이 최대 12개만 조준 검사하며 편집 모드에서는 활성 종이로 판정한다. FieldHudView는 상태가 다른 도면과 위치가 달라진 지도 핀만 갱신한다. Main·WorkCycle_Test·Village_Test의 49장 조준 검사 통과. [게시판 초기화 오류](../troubleshooting/board-index-before-start.md)

로비 ESC 입력은 가장 위에 있는 패널 하나만 닫아야 한다. 저장 확인을 취소한 뒤 설정과 크레딧을 두 번 열고 단계별로 닫아도 로비가 입력을 받는지 확인한다.

LobbyIntegrationTests.EscapeClosesOnlyTheTopLobbyPanel에서 임시 저장소와 가상 키보드를 사용했다. 저장 확인 취소, 설정과 크레딧의 두 차례 열기·닫기, 로비 입력 복원 통과. Windows 첫 실행 파일의 1280×720 로비에서 설정 열기, 닫기 버튼, 종료 동작을 확인했다. 실제 창 ESC는 첫 시도에 설정이 유지돼 가상 입력 결과와 구분한다.

Windows x64 최종 빌드 1280×720에서 설정, 크레딧, 뒤로, 닫기, 게임 종료 버튼 동작 확인. 자동화 키 입력으로 보낸 ESC는 설정과 크레딧 모두 닫히지 않았다. Unity 가상 키보드 검사는 재실행도 통과했다. 실물 키보드 검증은 남아 있다. 기존 저장과 백업의 실행 전후 해시 일치.

5fa55c9e 기반 Windows 빌드에서 개발자가 실물 키보드 ESC로 크레딧 → 설정 → 로비 순차 복귀를 확인했다.
