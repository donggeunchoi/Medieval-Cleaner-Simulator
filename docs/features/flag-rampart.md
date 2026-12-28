의뢰 53번(성루에 걸린 마지막 깃발)의 청소 목표 다섯 가지를 수행하는 동작과 왕궁 동쪽 성루 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [12번 광장의 막힌 배수구](royal-square.md) · [54번 예복의 흙](dressing-room.md) · [60번 등대의 계단](lighthouse.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 깃대에 남은 노끈 걷기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs 2곳. 깃대에서 풀려 앞쪽 바닥에 사려진다 |
| 계단의 황동 고리 줍기 | 빈손, 좌클릭 | HandItem의 Litter 5개. 기존 보자기에 담는다 |
| 배수로의 낙엽 퍼내기 | 빈손, 좌클릭 유지 약 2.8초 | PullAway.cs의 퍼내기 2곳. 다섯 번에 나눠 양동이에 담기고, 다 퍼내면 막혀 있던 물이 빠진다 |
| 돌바닥의 흙탕물 밀어 내기 | 대걸레, 좌클릭 유지 | FloorDirt의 MuddyWater 3곳 |
| 흰 깃발에 튄 흙 씻기 | 작은 천, 좌클릭 유지 | FloorDirt의 RobeMud 3곳. 54번 예복의 흙과 같은 종류다 |

- 새 동작 없이 앞 의뢰의 기능을 다시 쓴다. 낙엽은 퍼 담기와 막힌 물 빼기를 함께 쓰는 첫 사례다.
- EResidue는 MuddyWater 49다.
- 경비병이 깃대를 내려 두었다는 이야기에 맞춰 깃대는 받침대에 눕히고 깃발은 작업대에 펼친다. 치운 뒤 깃발을 다시 거는 동작은 없다.
- 순서는 자유다. 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다.

## 씬과 에셋

- 아래 계단참에서 계단 7단(한 단 0.2m)을 오르면 높이 1.4m의 성루다. 총안 성벽 위의 보이지 않는 충돌체가 떨어지는 것을 막는다.
- 모델과 재질은 Art/Quests/Star5/53, 프리팹은 Prefabs/Art/53에 있다. 배경용 Flagpole, PoleTrestle, FlagTable, LeafFill, CornerTower를 추가했다. 양동이는 62번, 창 거치대는 59번, 밧줄은 60번, 통은 58번의 프리팹을 함께 쓴다.
- Flagpole의 충돌체는 깃대 굵기에만 맞춘다. 더 크면 감긴 노끈을 조준할 수 없다.
- 씬은 Scenes/TestScenes/FlagRampart_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. FlagRampart_Test에서 Play한다. 앞에 성루로 오르는 계단이 보인다.
2. 빈손으로 계단의 황동 고리 다섯 개를 줍는다. 보자기 개수가 5가 된다.
3. 성루에 올라 대걸레로 바닥의 흙탕물 세 곳을 민다.
4. 빈손으로 왼쪽 배수로의 낙엽 두 곳을 조준하고 좌클릭을 유지한다. 옆 양동이가 차고, 다 퍼내면 뒤에 고인 물이 빠진다.
5. 빈손으로 안쪽 깃대에 감긴 노끈 두 곳을 조준하고 좌클릭을 유지한다. 노끈이 풀려 바닥에 놓인다.
6. 작은 천으로 오른쪽 작업대의 깃발에 튄 흙 세 곳을 닦는다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 FlagRampartTests를 실행하면 같은 항목과 시작점에서 성루까지 걸어가는지를 자동으로 검사한다.

## 작업 기록

Unity 6000.4.0f1에서 FlagRampartTests 5건이 통과했다. 걷기 검사는 CharacterController를 직접 움직여 성루 바닥에 서는지 확인했다. 나머지는 대상 앞 0.9m에 선 조건으로 메서드를 직접 호출했다. 카메라 렌더링으로 씬 구성, 노끈이 풀린 모습, 양동이가 차고 배수로의 물이 빠지는 모습을 확인했다. 실제 키보드와 마우스 입력으로 하는 검사는 하지 않았다.

같은 시점의 전체 EditMode 92건도 통과했다. 작업 환경에서 지운 경제 파일을 되돌린 복사본에서 실행했다.

## 왕궁 동쪽 성루 탐색 맵

`Assets/_Project/Scenes/TestScenes/EastRampart_Test.unity`는 53번 ‘교대 종이 울린 뒤’의 탐색 씬이다. 기존 `FlagRampart_Test.unity`는 위의 청소 동작을 확인하는 독립된 씬으로 유지한다.

- `Prefabs/Quest/EastRampart.prefab`은 약 66 × 76m 규모다. 서쪽 왕궁 앞 정원에서 동쪽 대계단을 오르면 높이 3.6m에 계단참이 있고, 높이 7.2m에 왕실 깃대와 경보종이 있다. 강과 시가지는 성벽 너머 배경이다.
- `Art/Quests/EastRampart/EastRampart.fbx`에 Blender로 제작한 성루와 계단, 깃발, 정원, 배경을 담았다. 국경 요새의 FortStone 재질과 RoyalPlaza, KnightYard, Watchtower, GateScriptorium의 기존 VARCO 3D 제작물을 참조한다.
- `Quest53Anchors` 아래 FlagBodyNorth, FlagBodySouth, LandingBody는 시신 위치, CartBay1~3은 계단 아래 수레 위치다. BrokenArrows, TornStandard, StepBlood, ParapetSoot는 청소 목표의 위치를 표시한다. 모두 빈 오브젝트다. 이 탐색 씬에는 수레와 시신, 의뢰 완료 판정이 없으며, 의뢰는 [아래 현장 프리팹](#의뢰-현장-연결)으로 진행한다.
- Play 후 대계단에서 중앙 붉은 융단을 따라 깃대까지 오른다. 깃대 양쪽과 계단참에서 계단 아래 세 인계 위치로 걸어갈 수 있어야 한다.

Unity 6000.4.0f1의 EditMode에서 EastRampartTests.PlayerCanReachTheStandardAndReturnToEachCartBay와 EconomyManagersTests.QuestLetters_ReadFromCsv가 통과했다. 플레이어의 CharacterController를 이동시켜 세 위치와 인계 지점 사이를 확인했다. 운반 중인 시신의 충돌은 검사 대상에 포함되지 않는다.

## 의뢰 현장 연결

`Prefabs/Quest/EastRampartField.prefab`은 EastRampart 맵에 53번 의뢰의 대상과 조명, 하늘을 더한 현장이다. 게시판과 보상은 [작업 사이클](work-cycle.md#53번-왕궁-동쪽-성루-연결)에서 연결한다.

| 청소 목표 | 배치 | 조작 |
|---|---|---|
| 부러진 화살 | 계단의 돌 단 10곳. Arrowhead 프리팹을 2.2배로 키웠다 | 맨손 |
| 찢어진 깃발 | 깃대 둘레에 큰 천 3장(WetAwning의 재질을 남색과 금색으로 교체)과 조각 10개(FabricScraps) | 큰 천은 좌클릭을 유지해 걷고, 조각은 줍기 |
| 시신 세 구 | 깃대 옆 Corpse_Soldier_FallenA와 Corpse_Knight_FallenB, 계단참 Corpse_Soldier_FallenB. 자세가 모두 다르다 | 맨손으로 들어 수레 한 대에 한 구씩 싣기 |
| 핏자국 | 계단 단 10곳과 시신 곁 7곳, 깃대 앞 1곳, FreshBlood | 대걸레 |
| 난간의 검댕 | 동쪽 성벽 안쪽 8곳, WindowSoot | 작은 천 |

- 수레는 [중세 수레](body-delivery.md#중세-수레-varco) 세 대를 CartBay1~3에 놓았다. 의뢰서에 맞춰 Wrapped Bodies를 한 구로 줄였다.
- 화살과 깃발 조각은 모두 20개라 남김없이 자루 둘로 묶인다. 개수를 바꿀 때는 10의 배수로 맞춘다.
- 계단은 보이는 단과 달리 충돌체가 경사면이다. 단의 안쪽 절반은 경사면이 더 높으므로 화살은 단의 앞쪽에 놓고, 핏자국은 충돌체를 위로 두껍게 해 조준되게 했다. 난간의 검댕도 충돌체를 성루 안쪽으로 두껍게 했다.
- 아래 정원과 성루 바닥은 보이는 돌보다 충돌면이 약 7cm 높다. 그곳에 시신이나 자루를 내려놓으면 그만큼 떠 보일 수 있다. 맵 원본의 충돌체라 고치지 않았다.
- 대상을 모두 미리 배치하므로 풀을 두지 않는다. 자루만 줍는 도중에 두 개 만들어진다.
- 개수와 위치는 연결하면서 정한 값이라 난이도 조정 대상이다.
- 도면은 `Features/UI/ForgeTests/Meshes/EastRampart-Plan.asset`(1m에 3.1px, 중심 x -9), 이동 화면은 `Features/UI/QuestLoading/EastRampartA.jpg`와 `EastRampartB.jpg`다.

검증: EastRampartTests의 QuestTargetsAndCartsCanBeReachedOnFoot이 목표별 개수와, 입구에서 걸어가 모든 대상과 수레에 손이 닿는지 검사한다. MapDrawsTheFountainToTheNorthWest는 도면의 남북이 [뒤집히지 않았는지](../troubleshooting/harbor-map-upside-down.md) 검사한다. Unity 6000.4.0f1에서 통과했다.

입구에서 던진 보따리는 앞의 수레에 바로 실릴 수 있다. BundleThrowTests의 EveryQuestField_KeepsThrownBundlesReachable은 수레에 실린 보따리를 정상으로 본다. 현장 19곳에서 152회 던져 통과했다.
