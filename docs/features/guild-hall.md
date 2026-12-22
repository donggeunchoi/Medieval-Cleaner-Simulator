의뢰 62번(왕국에서 가장 깨끗한 장화)의 청소 목표 다섯 가지와 재 퍼내기 동작, 길드 회관 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장](royal-square.md) · [54번 의상실](dressing-room.md) · [56번 시계탑](clock-tower.md) · [58번 헛간](herb-barn.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 들보의 거미줄 걷기 | 빗자루, 좌클릭 유지 | FloorDirt의 Cobweb 2곳 |
| 긴 탁자의 술자국 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 DrinkStain 3곳 |
| 벽난로의 묵은 재 퍼내기 | 빈손, 좌클릭 유지 약 3초 | PullAway.cs의 퍼 담기. 다섯 번에 나눠 줄고 옆 양동이가 찬다 |
| 돌바닥의 먼지 쓸기 | 빗자루, 좌클릭 유지 | FloorDirt의 HallDust 3곳 |
| 현관의 장화 한 켤레 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 BootDirt. 때가 사라지고 광이 나는 장화가 남는다 |

### 퍼내기

- PullAway의 Scoops를 1 이상으로 두면 퍼내는 더미가 된다. 진행도는 이어서 오르지만 모양은 한 삽씩 끊어서 줄고, 끝나면 더미를 숨긴다. 0이면 기존처럼 한 번에 걷힌다.
- Container에 담긴 양을 보여 줄 물체를 할당하면 처음에는 숨겼다가 퍼낸 만큼 Container Rise 높이까지 올린다. 통 아래가 좁으므로 바닥에서는 좁게 보여 준다.
- 삽이나 양동이를 직접 들지는 않는다. 손을 떼거나 시선을 돌려도 퍼낸 만큼 유지된다.
- 펄, 고인 물, 젖은 재 등 다른 의뢰의 퍼내기에도 같은 설정을 쓴다.

EResidue는 DrinkStain 39, HallDust 40, BootDirt 41이다. 순서는 자유이며 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다.

## 에셋

모델과 재질은 Art/Quests/Star5/62, 프리팹은 Prefabs/Art/62에 있다. 때 묻은 장화 한 덩어리였던 DirtyBoots는 CleanBoots와 BootDirt로 나누고 지웠다. 배경용 GuildTable, GuildBench, AshBucket, AshFill, LetterWall, GuildCrest, CandleWheel, Tankard를 추가했고 바닥은 12번의 PlazaPaving을 함께 쓴다. 벽난로는 안쪽을 조준할 수 있도록 돌을 하나씩 쌓아 충돌체를 나눴다. 씬은 Scenes/TestScenes/GuildHall_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. GuildHall_Test에서 Play한다. 앞쪽 들보 양 끝에 거미줄, 가운데에 긴 탁자, 왼쪽 안에 벽난로, 시작점 오른쪽 받침대에 장화가 있다.
2. 빈손으로 벽난로의 재를 조준하고 좌클릭을 유지한다. 재가 다섯 번에 나눠 줄고 옆 양동이에 차오른다. 중간에 손을 떼면 그 상태로 멈춘다.
3. 빗자루로 거미줄 두 곳과 바닥 먼지 세 곳을, 작은 천으로 탁자의 술자국 세 곳과 장화를 닦는다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 GuildHallTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

Unity 6000.4.0f1에서 GuildHallTests 3건이 통과했다. 눈높이 1.62m에서 대상 앞 0.9~1.2m에 선 조건으로 메서드를 직접 호출했다. 카메라 렌더링으로 재가 줄고 양동이가 차는 모습과 장화를 닦기 전후를 확인했다. 오염 셰이더는 주광원만 받아 실내의 때 묻은 장화가 실제 재질보다 어둡게 보인다. 실제 마우스 입력으로 다섯 목표를 수행하는 검사는 하지 않았다.
