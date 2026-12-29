현장의 작업 공간과 대상 배치 및 동선을 담당한다.

[기능 목차](README.md) · [현장 배치와 동선](../../features/graphics/placement.md)

## 담당 범위

씬별 대상 위치와 수거 구역, 도구가 접근할 수 있는 범위를 기록한다.

## 검증 방법

Play 전에 씬에서 작업 대상과 수거 구역의 위치를 확인하고, 담당 컴포넌트의 Inspector에서 실제 씬 오브젝트가 할당되어 있는지 확인한다. [오브젝트와 UI 배치 규칙](../../AGENTS.md#오브젝트와-ui-배치)

현장 도면을 기준으로 작업 지점에 접근하고, 폐기물을 수거 구역까지 운반할 수 있는지 확인한다.

## 작업 기록

새 현장의 천장, 지붕, 벽 모델에는 충돌체를 붙이고, 야외 현장은 걸어서 나가지 못하게 바깥을 막는다. MapBoundaryTests가 Main에 연결된 모든 현장을 검사한다. [맵 이탈 해결 기록](../troubleshooting/jump-through-ceiling.md)

<!-- 작업할 때 관련 파일, 결정 사항, 실제 검증 결과와 해결 기록 링크를 여기에 추가한다. -->

Player_Test.unity의 Worktable은 상판과 다리 네 개가 한 가구로 이동한다. 왼쪽 책상에 상자와 빗자루를 올리고 회전 이동한 결과와 검증 절차는 [가구 운반](interaction.md#가구-운반)에 기록했다.

Player_Test.unity 시작 지점 오른쪽 앞에 나무틀과 유리로 구성된 Window를 배치했다. Play 모드에서 유리와 프레임을 렌더링하고 [작은 천 닦기](cleaning.md)를 확인했다.

Player_Test.unity의 DryDust와 MudTracks 각 두 묶음은 시작점 왼쪽과 오른쪽의 바닥 가까이에 놓인 트리거다. 플레이어 이동과 가구 배치 충돌에는 참여하지 않는다. [바닥 청소 시험](cleaning.md)에서 두 대상의 위치와 제거를 확인했다.

Player_Test.unity에서 시작점 뒤쪽에 작은 솔 전용 오염 두 묶음을 배치했다. 뒤돌아보면 왼쪽이 마른 핏자국, 오른쪽이 굳은 때다. 두 오염의 렌더링과 [제거 테스트](cleaning.md)를 확인했다.

Player_Test.unity에서 물통을 제거하고 시작점 뒤편의 젖은 피 두 곳을 유지했다. HandItem.cs의 물통 분류도 제거했다. [검증 결과](cleaning.md)

Player_Test.unity의 시작점 오른쪽 뒤에 [시체와 임시 수레](body-delivery.md)를 배치하고 인계 전후 모습을 확인했다.

Player_Test.unity 왼쪽에 쓰레기 10개를 추가했다. Cart 측면 선반에 [보따리와 시체를 함께 실어 확인했다](litter-bag.md).

- [버들나루 마을 기획안](medieval-village.md)에 거점 동선, 현장 연결, VARCO 3D 제작 순서와 검수 기준을 기록했다.
