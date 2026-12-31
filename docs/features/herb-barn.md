의뢰 58번(아홉 바구니의 약초)의 청소 목표 다섯 가지를 수행하는 동작과 약초 건조 헛간 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장](royal-square.md) · [54번 의상실](dressing-room.md) · [56번 시계탑](clock-tower.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

2026-12-31 이 맵의 선택 조경을 청소 의뢰에서 빼고 별도의 [조경 의뢰](landscape-quests.md)로 옮겼다. 이 문서의 F키 조경 설명은 독립 테스트 씬에만 해당한다.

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
- 순서는 자유다. 테스트 씬은 게시판 의뢰, 보상과 연결하지 않았다. 의뢰 현장은 아래 ‘의뢰 현장 연결’에 적었다. 약초를 말려 다시 거는 동작은 없다.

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

## 확장 건조 헛간과 종류별 약초 옮겨 심기

Assets/_Project/Scenes/TestScenes/HerbalistBarn_Test.unity는 기존 HerbBarn_Test와 별도로 실행한다. 약 23m × 17m 울타리 안에 14m × 12m의 헛간과 작업 마당이 있다. 남쪽 문과 동쪽 개방부는 단차가 없다. 바구니와 잎, 시렁과 물기, 빗물받이와 솔잎을 각각 함께 이동했다.

시작 지점 오른쪽 마당에서 묘상 위 모종을 바라보고 F키를 누른다. 맞은편 큰 화분의 흙을 바라보고 F키를 눌러 심는다. 박하는 흰 띠 한 개, 라벤더는 두 개, 금잔화는 세 개다. 순서는 자유이며 다른 화분에 시도하면 모종을 유지한다. 조준 거리는 2.5m다. 세 곳에 심으면 HerbTransplant.IsComplete가 참이 된다. 진행도는 씬을 다시 열면 초기화하며 게시판, 보상 및 필수 청소 목표와 독립적이다.

기존 VARCO 3D 모델은 Art/House/MonasteryApiary의 HerbBed, HoneyShelf, HoneyCart, AppleTree, AbbeyWell, HoneyStore와 Art/House/AlmshouseKitchen의 HerbRack을 참조한다. 건물과 이식용 약초는 Blender에서 제작했다. HerbalistBarnTests로 기존 청소 동작과 약초 옮겨 심기를 확인한다.

## 의뢰 현장 연결

2026-12-30 게시판, Main, 작업 사이클에 연결했다. [현장 연결](work-cycle.md#천장화-작업장과-약초-헛간-등대-연결)

현장은 `Prefabs/Quest/HerbalistBarnField.prefab`이다. 원래 청소 대상에 시든 꽃·깨진 단지·잔가지 11개와 먼지·마른 잎·짚·씨앗·낙엽·빗물·발자국·촛농·이끼·꿀 자국 24곳을 더해 치울 것은 모두 57개다. 선택 조경은 완료 조건에 들어가지 않는다.
