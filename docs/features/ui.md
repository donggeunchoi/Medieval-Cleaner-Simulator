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

PlayerHands.cs에서 [시체 운반](body-delivery.md) 중 조준한 빈 수레를 강조하고 좌클릭 인계 및 우클릭 복귀를 안내한다. 실제 마우스로 안내 문구는 확인하지 않았다.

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
