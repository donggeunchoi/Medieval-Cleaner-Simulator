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
- `Quest53Anchors` 아래 FlagBodyNorth, FlagBodySouth, LandingBody는 시신 위치, CartBay1~3은 계단 아래 수레 위치다. BrokenArrows, TornStandard, StepBlood, ParapetSoot는 청소 목표의 위치를 표시한다. 모두 빈 오브젝트다. 이번 맵에 수레와 시신, 운반 동작, 의뢰 완료 판정은 연결하지 않았다.
- Play 후 대계단에서 중앙 붉은 융단을 따라 깃대까지 오른다. 깃대 양쪽과 계단참에서 계단 아래 세 인계 위치로 걸어갈 수 있어야 한다. 팀원이 시신과 수레를 연결한 후 운반 상태의 통행과 인계 판정을 확인한다.

Unity 6000.4.0f1의 EditMode에서 EastRampartTests.PlayerCanReachTheStandardAndReturnToEachCartBay와 EconomyManagersTests.QuestLetters_ReadFromCsv가 통과했다. 플레이어의 CharacterController를 이동시켜 세 위치와 인계 지점 사이를 확인했다. 운반 중인 시신의 충돌은 검사 대상에 포함되지 않는다.
