의뢰 56번(종이 한 번 더 울린 까닭)의 청소 목표 다섯 가지를 수행하는 동작과 시계탑 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장](royal-square.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md) · [오염](dirt.md)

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
- 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다. 톱니와 종은 움직이지 않는 배경이다.

## 에셋

모델과 재질은 Art/Quests/Star5/56, 프리팹은 Prefabs/Art/56에 있다. 배경용 ClockGearLarge, ClockGearSmall, Pulley, TowerBell, TowerFloor, ClockFace를 추가했다. 씬은 Scenes/TestScenes/ClockTower_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. ClockTower_Test에서 Play한다. 앞쪽 들보 양 끝에 거미줄, 왼쪽에 큰 톱니, 가운데에 쇠축, 오른쪽에 도르래, 그 뒤에 종이 있다.
2. 빈손으로 도르래의 실을 조준하고 좌클릭을 유지한다. 실이 풀려 바닥에 둥글게 사려진다.
3. 빗자루로 거미줄 두 곳과 종 아래 쇳가루 세 곳을, 작은 솔로 큰 톱니 위 먼지 세 곳을, 작은 천으로 쇠축의 기름 두 곳을 지운다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 ClockTowerTests를 실행하면 같은 항목을 자동으로 검사한다. 조준과 조작을 대신하는 코드는 12번과 함께 QuestCleanupDriver.cs를 쓴다.

## 작업 기록

Unity 6000.4.0f1에서 ClockTowerTests 3건이 통과했다. 눈높이 1.62m에서 대상 앞 0.9~1.2m에 선 조건으로 삼실의 부분 진행 유지와 완료, 네 오염의 도구 제한과 제거를 Play 모드에서 메서드를 직접 호출해 확인했다. 카메라 렌더링으로 씬 구성과 실이 풀리는 모양, 강조 윤곽을 확인했다. 실제 마우스 입력과 걸어 다니며 하는 조작은 검사하지 않았다.
