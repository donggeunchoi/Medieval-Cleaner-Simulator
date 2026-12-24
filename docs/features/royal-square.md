의뢰 12번(행렬이 멈춘 광장)의 청소 목표 다섯 가지를 수행하는 동작과 광장 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [왕궁 대광장 현장](royal-plaza.md) · [의뢰서 데이터](quest-letters.md) · [상호작용](interaction.md) · [쓰레기 보자기](litter-bag.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 젖은 천막 걷기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs. 천막이 다섯 겹으로 접혀 한쪽에 남는다 |
| 널빤지에서 빠진 못 줍기 | 빈손, 좌클릭 | HandItem의 Litter. 8개를 기존 보자기에 담는다 |
| 돌바닥의 나뭇조각 쓸기 | 빗자루, 좌클릭 유지 | FloorDirt의 WoodSplinters 3곳 |
| 배수구를 막은 꽃줄 빼기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs. 꽃줄이 풀려 나온 뒤 고인 물이 내려간다 |
| 광장의 붉은 물감 씻어 내기 | 대걸레, 좌클릭 유지 | FloorDirt의 RedPaint 3곳 |

- 손을 떼거나 시선을 돌려도 진행한 만큼 유지된다. 순서는 자유다.
- PullAway는 메시의 첫 번째 블렌드 셰이프로 모양을 바꾼다. 물이 내려가는 동안에만 Update를 돌린다.
- PlayerHands.cs가 조준한 PullAway를 처리하고 안내와 진행률을 표시한다. BareArms.cs의 Pull은 양손을 뻗어 번갈아 당기는 자세다.
- InteractionGlow.cs는 HandItem 대신 Renderer 배열을 받으며, 재질이 여러 개인 물건도 전체 윤곽을 그린다.
- 새 EResidue는 저장된 번호가 바뀌지 않도록 마지막에 추가했다. PR 26번의 Cobweb~FloorWater, PR 28번의 PaintChips~BrassTarnish와 겹치지 않게 WoodSplinters는 29, RedPaint는 30이다.
- 보자기는 10개가 차야 묶인다. 못은 8개라 다 주워도 보자기를 든 상태로 남는다.
- 게시판 의뢰, 목표 진척 집계, 보상과는 연결하지 않았다.

## 에셋

모델과 재질은 Art/Quests/Star5/12, 프리팹은 Prefabs/Art/12에 있다. 배경용 PlazaPaving, ArchPlank, DrainGrate, DrainWater를 추가했다. 씬은 Scenes/TestScenes/RoyalSquare_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. RoyalSquare_Test에서 Play한다. 왼쪽 앞에 천막, 가운데에 배수구, 오른쪽에 무너진 장식문, 안쪽에 붉은 물감이 있다.
2. 빈손으로 천막을 조준하고 좌클릭을 유지한다. 파란 윤곽과 진행률이 보이고 천막이 접힌다. 중간에 손을 떼면 그 상태로 멈춘다.
3. 널빤지 주변의 못 8개를 좌클릭한다. 왼쪽 아래 보자기 개수가 8이 된다.
4. 배수구의 꽃줄을 조준하고 좌클릭을 유지한다. 꽃줄이 풀려 나오고 웅덩이가 줄어 사라진다.
5. 우클릭 휠에서 빗자루를 골라 나뭇조각을, 대걸레를 골라 붉은 물감을 지운다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 RoyalSquareTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

Unity 6000.4.0f1에서 RoyalSquareTests 4건이 통과했다. 천막과 꽃줄의 부분 진행 유지와 완료, 물 빠짐, 못 8개 줍기, 나뭇조각과 물감의 도구 제한과 제거를 Play 모드에서 메서드를 직접 호출해 확인했다. 카메라 렌더링으로 접히는 모양, 강조 윤곽, 손 자세를 확인했다. 실제 마우스 입력과 걸어 다니며 하는 조작, 화면의 안내 글자는 검사하지 않았다.

전체 EditMode 31건 중 6건이 실패했다. 작업 환경에서 EconomyManagers 프리팹과 Economy_Test 씬을 지운 상태라 생긴 경제·로비·상점 테스트 실패이며 이 기능과 관련이 없다.
