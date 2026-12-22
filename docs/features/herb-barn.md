의뢰 58번(아홉 바구니의 약초)의 청소 목표 다섯 가지를 수행하는 동작과 약초 건조 헛간 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장](royal-square.md) · [54번 의상실](dressing-room.md) · [56번 시계탑](clock-tower.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 젖은 약초 골라내기 | 빈손, 좌클릭 | HandItem의 Litter 5개. 마른 약초 5개는 집히지 않고 남는다 |
| 바구니 9개 틈의 잎 털기 | 작은 솔, 좌클릭 유지 | FloorDirt의 BasketLeaves 9곳. 바구니마다 하나씩이다 |
| 시렁에 맺힌 물기 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 SurfaceWater 3곳 |
| 바닥의 씨앗 쓸어 담기 | 빗자루, 좌클릭 유지 | FloorDirt의 SpilledSeeds 3곳 |
| 빗물받이의 솔잎 걷기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs 2곳. 솔잎이 들려 나와 앞쪽 바닥에 모인다 |

- 젖은 약초는 진한 녹색에 물방울이 있고 마른 약초는 누렇다. 젖은 것만 조준할 때 파란 윤곽이 보인다.
- 잎과 씨앗은 색이 여러 가지라 FloorDirt가 밝은 바탕을 칠하고 모델의 정점 색이 색을 정한다.
- EResidue는 BasketLeaves 37, SpilledSeeds 38이다.
- 순서는 자유다. 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다. 약초를 말려 다시 거는 동작은 없다.

## 에셋

모델과 재질은 Art/Quests/Star5/58, 프리팹은 Prefabs/Art/58에 있다. 배경용 DryHerbs, HerbBasket, DryingRack, SortingTable, HangingHerbs, SeedSack, RainTrough, RainBarrel을 추가했고 바닥은 56번의 TowerFloor를 함께 쓴다. 씬은 Scenes/TestScenes/HerbBarn_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. HerbBarn_Test에서 Play한다. 왼쪽에 바구니 9개와 쓰러진 씨앗 자루, 가운데에 약초 탁자, 안쪽에 시렁, 오른쪽 마당에 빗물받이가 있다.
2. 빈손으로 탁자의 젖은 약초 다섯 다발을 줍는다. 보자기 개수가 5가 되고 마른 약초는 남는다.
3. 작은 솔로 바구니 아홉 개의 잎을, 작은 천으로 시렁 위의 물기 세 곳을, 빗자루로 자루 앞의 씨앗 세 곳을 지운다. 다른 도구로는 지워지지 않는다.
4. 마당의 빗물받이에서 빈손으로 솔잎 두 곳을 조준하고 좌클릭을 유지한다. 솔잎이 앞쪽 바닥에 모인다.

Test Runner의 EditMode에서 HerbBarnTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

- 첫 검사에서 씨앗 한 곳이 지워지지 않았다. 쓰러진 자루의 충돌 상자가 쏟아진 씨앗까지 덮어 조준을 막은 것이 원인이었다. 상자를 자루 몸통에 맞추고 씨앗을 옮긴 뒤 통과했다. 오염 옆에 소품을 놓을 때는 충돌 상자가 오염을 덮지 않는지 확인한다.
- Unity 6000.4.0f1에서 HerbBarnTests 4건이 통과했다. 눈높이 1.62m에서 대상 앞 0.9~1m에 선 조건으로 메서드를 직접 호출했다. 카메라 렌더링으로 씬 구성과 솔잎이 걷히는 모양을 확인했다. 실제 마우스 입력으로 다섯 목표를 수행하는 검사는 하지 않았다.
