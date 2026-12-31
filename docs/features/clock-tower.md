의뢰 56번(종이 한 번 더 울린 까닭)의 청소 목표 다섯 가지를 수행하는 동작과 시계탑 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장](royal-square.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md) · [오염](dirt.md)

2026-12-31 이 맵의 선택 조경을 청소 의뢰에서 빼고 별도의 [조경 의뢰](landscape-quests.md)로 옮겼다. 이 문서의 F키 조경 설명은 독립 테스트 씬에만 해당한다.

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 들보의 거미줄 걷기 | 빗자루, 좌클릭 유지 | FloorDirt의 Cobweb 2곳. 공통 거미줄과 도구·재질이 같다 |
| 도르래에 감긴 삼실 빼기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs. 실이 풀려 바닥에 사려진다 |
| 톱니 사이 먼지 털기 | 작은 솔, 좌클릭 유지 | FloorDirt의 GearDust 3곳 |
| 축에 굳은 기름 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 AxleGrease 2곳 |
| 종 아래 쇳가루 쓸기 | 빗자루, 좌클릭 유지 | FloorDirt의 IronFilings 3곳 |

- 원본 의뢰의 거미줄은 별도 조작으로 분류되어 있지만, 먼저 정한 공통 거미줄 규칙에 맞춰 빗자루로 걷는다.
- 순서는 자유이며 손을 떼도 진행한 만큼 유지된다.
- EResidue는 GearDust 31, AxleGrease 32, IronFilings 33이다.
- 테스트 씬은 게시판 의뢰, 보상과 연결하지 않았다. 의뢰 현장은 아래 ‘의뢰 현장 연결’에 적었다. 톱니와 종은 움직이지 않는 배경이다.

## 에셋

모델과 재질은 Art/Quests/Star5/56, 프리팹은 Prefabs/Art/56에 있다. 배경용 ClockGearLarge, ClockGearSmall, Pulley, TowerBell, TowerFloor, ClockFace를 추가했다. 씬은 Scenes/TestScenes/ClockTower_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. ClockTower_Test에서 Play한다. 앞쪽 들보 양 끝에 거미줄, 왼쪽에 큰 톱니, 가운데에 쇠축, 오른쪽에 도르래, 그 뒤에 종이 있다.
2. 빈손으로 도르래의 실을 조준하고 좌클릭을 유지한다. 실이 풀려 바닥에 둥글게 사려진다.
3. 빗자루로 거미줄 두 곳과 종 아래 쇳가루 세 곳을, 작은 솔로 큰 톱니 위 먼지 세 곳을, 작은 천으로 쇠축의 기름 두 곳을 지운다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 ClockTowerTests를 실행하면 같은 항목을 자동으로 검사한다. 조준과 조작을 대신하는 코드는 12번과 함께 QuestCleanupDriver.cs를 쓴다.

## 작업 기록

Unity 6000.4.0f1에서 ClockTowerTests 3건이 통과했다. 눈높이 1.62m에서 대상 앞 0.9~1.2m에 선 조건으로 삼실의 부분 진행 유지와 완료, 네 오염의 도구 제한과 제거를 Play 모드에서 메서드를 직접 호출해 확인했다. 카메라 렌더링으로 씬 구성과 실이 풀리는 모양, 강조 윤곽을 확인했다. 실제 마우스 입력과 걸어 다니며 하는 조작은 검사하지 않았다.

## 확장 시계실과 전망대

Assets/_Project/Scenes/TestScenes/ClockGallery_Test.unity는 원본 ClockTower_Test를 보존한 별도 씬이다. 시계실 바닥은 13m × 12m이며 전망대는 14m × 4.9m다. 중앙 장치 주위를 돌아 종 아래와 톱니 뒤편에 접근할 수 있다. 시계판과 장식용 톱니는 고정 배경이다.

시작 지점에서 뒤돌아 돌계단 네 단을 올라간다. 전망대 금색 끈이 달린 담쟁이를 2.3m 이내에서 바라보고 F키로 다듬는다. 세 곳을 다듬으면 ClockIvy.IsComplete가 참이 된다. 이 선택 목표는 기존 필수 청소 다섯 가지와 독립적이다. 별도 보상과 저장은 없으며 씬을 다시 열면 초기화된다.

ClockGalleryTests로 기존 도구별 청소, 삼실 진행 유지, 담쟁이 거리 제한과 중복 입력 및 완료 처리를 확인한다.

## 의뢰 현장 연결

2026-12-30 게시판, Main, 작업 사이클에 연결했다. [현장 연결](work-cycle.md#대성당-시계탑과-왕궁-조리실-연결)

현장은 `Prefabs/Quest/ClockGalleryField.prefab`이다. 원래 청소 대상에 쇳조각·못·잔가지 11개와 먼지·기름·쇳가루·대팻밥·촛농·발자국·새똥·깃털·낙엽·이끼·빗물 24곳을 더해 치울 것은 모두 46개다. 선택 조경은 완료 조건에 들어가지 않는다. 계단 옆으로 떨어지지 않도록 양쪽에 충돌체를 두었다. [해결 기록](../troubleshooting/clock-tower-stair-side-fall.md)
