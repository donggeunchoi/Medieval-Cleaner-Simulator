플레이어가 현장의 대상을 선택하고 집거나 내려놓는 상호작용을 담당한다.

[기능 목차](README.md) · [접촉과 운반](../../features/systems.md#접촉과-운반)

## 담당 범위

대상 선택 조건과 운반 상태 전환을 기록한다. 도구 접촉 이후의 제거량은 [청소](cleaning.md)에서 다룬다.

PlayerHands.cs는 스크립트 재로드 후 손 자세와 창문 청소 상태 객체를 첫 사용 시 다시 만들고, 비활성화 시 렌더링 구독부터 해제한다. [재로드 및 종료 검증](../troubleshooting/player-hands-reload.md)

보따리 운반, 수레 적재, 물건 배치와 진행률은 PlayerHands.DrawHint에서 같은 크기 기준을 사용한다. [중앙 안내 크기와 검증](../troubleshooting/interaction-hint-scale.md)

## 검증 방법

폐기물을 집어 지정 구역 밖에 내려놓은 경우와 수거 구역에 인계한 경우의 처리 상태를 비교한다.

## 작업 기록

### 임시 손 상호작용

- Core/Player/Interaction/HandItem.cs, Core/Player/Interaction/PlayerHands.cs와 Scenes/TestScenes/Player_Test.unity를 사용한다. 중앙 점으로 2m 이내 첫 충돌체를 조준한다. Scraps는 좌클릭으로 [쓰레기 보자기](litter-bag.md)에 담는다.
- 한 번에 하나만 집는다. 빗자루는 도구 휠로만 바꾸거나 넣으며, 든 상태에서 E를 눌러도 내려놓지 않는다. 시제품은 중심 피벗과 단위 스케일의 BoxCollider를 사용한다.
- 임시 프로젝트 Play 모드에서 조준 방향과 입력값을 지정해 쓰레기 제거, 두 물건 집기, 남은 쓰레기와 겹칠 때 배치 거부, 빈 바닥에서 배치와 충돌체 복구를 확인했다. 수거 구역 인계는 이번 검증에서 제외했다.

### 상자 위치 미리보기

- PlayerHands.cs가 조준과 입력을 읽고 HandItem.cs가 원래 위치와 회전, 미리보기와 배치 가능 여부를 관리한다. 같은 상자를 이동하며 복제하지 않는다.
- Player_Test에서 왼쪽 상자를 보고 좌클릭을 0.35초 유지하거나 E를 누른다. 양손이 나타나고 상자가 조준점을 따라간다. 왼쪽 앞의 Worktable로 한 걸음 다가가 상판을 조준한다.
- 휠은 15°, Shift와 휠은 1°씩 회전한다. 빈 수평면을 향해 좌클릭 또는 E로 확정한다. 우클릭은 이동 전 위치와 회전을 복구한다. 벽, 배치 시 조준 거리 4m 초과, 다른 충돌체와 겹친 자리는 확정할 수 없다.
- 임시 Unity 6000.4.0f1 Play 모드 60fps에서 입력값을 메서드에 전달했다. 짧은 클릭 무시, 길게 집기, 범위 밖과 겹침 차단, 원위치 복귀, 탁자 위 16° 회전 배치와 각도 복원, 쓰레기 제거와 빗자루 집기·놓기를 확인했다. 실제 마우스 조작과 화면 표시는 미검증이다.

HandItem.cs는 자식 렌더러를 캐시한다. PlayerHands.cs가 중앙 조준 판정과 운반 상태를 [강조 효과](ui.md)에 전달한다. Player_Test 렌더링에서 빈손과 상자 이동 중의 표시를 확인했다.

### 가구 운반

- HandItem.cs의 Furniture 유형과 PlayerHands.cs의 공통 배치 처리를 Player_Test의 Worktable에 적용했다. 상판과 네 다리의 BoxCollider를 함께 끄고 복구하며 전체 크기로 겹침을 검사한다. 같은 구조의 가구는 단위 스케일 루트에 BoxCollider와 HandItem을 두고 Furniture로 설정한다.
- 책상에 가까이 가서 빈 상판이나 다리를 조준한다. E 또는 좌클릭 길게로 집고 휠로 회전한다. 빈 바닥에 좌클릭 또는 E로 놓고 우클릭으로 취소한다. 상자와 빗자루는 받침면 안에 완전히 들어갈 때 놓을 수 있다. 상판에 놓은 물건은 가구와 함께 이동하며 따로 집을 수도 있다.
- Unity 6000.4.0f1 Play 모드 입력값 검사에서 상자를 올린 책상 이동과 30° 회전, 취소, 겹침 거부, 충돌체 5개 복구, 상자 별도 집기와 복귀를 확인했다. 상판 끝에 걸친 빗자루는 배치가 거부됐고 안쪽에 놓은 뒤 상자와 함께 회전 이동했다. 기존 쓰레기 제거와 빗자루 집기 및 놓기도 통과했다.

### 배치 거리

PlayerHands.cs의 Aim은 빈손으로 집을 때 2m, 책상·상자·빗자루를 놓을 때 4m의 조준 거리를 사용한다. 눈높이 1.6m에서 평지 기준 수평 약 3.67m까지 놓을 수 있다. [평지 배치 재현과 검증](../troubleshooting/furniture-flat-floor.md)

PlayerHands.cs에서 운반 중에는 도구 휠을 열지 않는다. 옮기던 물건을 든 채 의뢰를 마치면 물건은 제자리로 돌아가 현장과 함께 치워진다. [해결 기록](../troubleshooting/carried-item-after-quest.md) Player_Test에서 상자 운반 중 우클릭으로 원위치 복귀를 확인했다. [도구 선택](tools.md)

HandItem.cs와 PlayerHands.cs에서 [시체 운반과 수레 인계](body-delivery.md)를 처리한다.

Core/Player/Interaction에서 PlayerHands.cs, HandItem.cs, LitterBag.cs, InteractionGlow.cs를 관리한다. Player_Test에서 가구 배치와 회전, 시체 및 보따리 인계, 조준 대상 강조를 검사했다. [통합 결과](player.md)

### 2026-12-21 · 현장 집기·수레 처리 (Unity)

- 화면 중앙 레이캐스트로 대상(`WasteView`)·수레(`CartMarker`)·바닥을 구분해 `FieldSession.Pick/Deposit/Drop`에 넘긴다. 들고 있는 물건은 카메라 앞에 붙이고 충돌을 끈다. 현장을 떠나면 숨긴다.
- 검증: PlayMode에서 짚 집기 → 수레에 넣기 → 1/1, 정산 100금화.

### 2026-12-21 · 폐기물 집기·수레 처리 시안 (웹)

- 웹 시안 `web/economy/field.js`(현장 1인칭, three.js 0.160)와 `mockup.js`(계약 상세·현장 연결), 대상 ST-01 마구간 통로·WS-01 목공방.
- E 하나로 조준 대상에 맞는 동작: 2m 안의 폐기물 집기 → 수레(수거 구역) 조준 시 넣기(처리 완료, 같은 ID 재활성화 없음) → 바닥 조준 시 내려놓기(현장 상태로 복귀, 처리 아님) → 벽 등은 "내려놓을 수 없음". 운반은 한 개만, 운반 중 도구 변경 불가, 이동 2.4m/s.
- 검증(브라우저): ST 짚 집기 → 바닥에 내려놓기(짚 0/1 유지) → 다시 집어 수레에 넣기(1/1). WS 목재 조각 2개를 각각 처리해 2/2.

## 시장 빵집 문

Main에서 [빵집 입장](medieval-village.md#빵집-문-열기와-첫-방문-시점)은 문 앞에 서서 문을 조준한 상태에서 E로 시작한다. 도구 휠 사용 중이거나 문에서 멀어지면 안내가 사라진다. 씬에 배치한 BakeryEntrance에서만 처리하며 PlayerHands 코드는 변경하지 않았다.
