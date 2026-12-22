의뢰 54번(한 벌뿐인 예복)의 청소 목표 다섯 가지를 수행하는 동작과 의상실 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장](royal-square.md) · [56번 시계탑](clock-tower.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 젖은 덮개 걷기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs. 천이 들려 올라갔다가 옷궤 왼쪽 바닥에 접힌다 |
| 옷궤 위 물기 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 SurfaceWater 2곳. 덮개를 걷기 전에는 닦이지 않는다 |
| 안감의 나뭇조각 떼기 | 빈손, 좌클릭 | HandItem의 Litter 6개. 기존 보자기에 담는다 |
| 예복의 흙점 지우기 | 작은 천, 좌클릭 유지 | FloorDirt의 RobeMud 3곳 |
| 은단추 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 ButtonTarnish 4곳. 때만 지워지고 단추는 남는다 |

- PullAway는 메시에 두 번째 블렌드 셰이프가 있으면 걷는 중간에 그 모양으로 들어 올린다. 덮개가 옷궤를 뚫고 지나가지 않게 한다.
- 물기는 공통 오염에서는 대걸레를 쓰지만 가구 위의 물기는 작은 천을 쓴다. 그래서 FloorWater와 별도로 SurfaceWater를 두었고 [58번](herb-barn.md)의 시렁도 함께 쓴다.
- EResidue는 SurfaceWater 34, RobeMud 35, ButtonTarnish 36이다.
- 덮개 외의 순서는 자유다. 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다.

## 에셋

모델과 재질은 Art/Quests/Star5/54, 프리팹은 Prefabs/Art/54에 있다. 배경용 ClothesChest, FittingTable, FineRobe, SilverButton, CoatRack, StandMirror, DripBucket을 추가했고 바닥은 56번의 TowerFloor를 함께 쓴다. 씬은 Scenes/TestScenes/DressingRoom_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. DressingRoom_Test에서 Play한다. 왼쪽에 흰 덮개를 씌운 옷궤, 오른쪽에 예복을 펼친 탁자가 있다.
2. 빈손으로 덮개를 조준하고 좌클릭을 유지한다. 덮개가 옆으로 접히고 옷궤 위의 물기가 드러난다.
3. 작은 천으로 물기 두 곳을 닦는다.
4. 빈손으로 예복의 밝은 안감에 있는 나뭇조각 6개를 줍는다. 보자기 개수가 6이 된다.
5. 작은 천으로 보라색 겉감의 흙점 세 곳과 단추 네 개의 때를 지운다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 DressingRoomTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

- 첫 검사에서 4건이 모두 실패했다. 제작 스크립트를 두 번 실행해 프리팹 4개에 PullAway, FloorDirt, HandItem이 두 개씩 붙은 것이 원인이었다. 뒤의 것을 떼고 다시 검사해 통과했다.
- Unity 6000.4.0f1에서 DressingRoomTests 4건이 통과했다. 눈높이 1.62m에서 대상 앞 0.9~1.25m에 선 조건으로 메서드를 직접 호출했다. 카메라 렌더링으로 씬 구성과 덮개가 걷히는 모양을 확인했다. 실제 마우스 입력으로 다섯 목표를 끝까지 수행하는 검사는 하지 않았다.
