의뢰 59번(흰 깃발을 펴는 날)의 청소 목표 다섯 가지를 수행하는 동작과 국경 요새 테스트 씬을 담당한다.

[기능 목차](README.md) · [치울 것 모델](quest-cleanup-props.md) · [62번 길드 회관의 퍼내기](guild-hall.md) · [54번 의상실](dressing-room.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 벽에 걸린 낡은 군기 걷기 | 빈손, 좌클릭 유지 약 1.8초 | PullAway.cs 2곳. 봉은 남고 군기는 아래 바닥에 접힌다 |
| 창틀의 그을음 씻기 | 작은 천, 좌클릭 유지 | FloorDirt의 WindowSoot 2곳. 창문 위 돌이다 |
| 바닥의 화살촉 모으기 | 빈손, 좌클릭 | HandItem의 Litter 6개. 기존 보자기에 담는다 |
| 탁자에 굳은 봉랍 떼기 | 빈손, 좌클릭 유지 약 1.6초 | PullAway.cs 3곳. Scoops 4로 두어 조금씩 줄다가 사라진다 |
| 긴 의자의 두 문장에 광내기 | 작은 천, 좌클릭 유지 | FloorDirt의 CrestTarnish 2곳. 때만 지워지고 문장은 남는다 |

- 새 동작 없이 앞 의뢰의 기능을 다시 쓴다. 봉랍처럼 담을 통이 없는 물건은 Container를 비워 둔다.
- 벽에 붙은 오염은 판을 세워 놓는다. 회전값은 X -90이며 모델의 -Y가 위쪽이다.
- 두 군기는 같은 프리팹이며 씬에서 바탕색 재질만 바꿨다.
- EResidue는 WindowSoot 44, CrestTarnish 45다.
- 순서는 자유다. 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다. 흰 깃발은 처음부터 걸려 있는 배경이다.

## 에셋

모델과 재질은 Art/Quests/Star5/59, 프리팹은 Prefabs/Art/59에 있다. 때 묻은 문장 한 덩어리는 HouseCrest와 TarnishedCrest(때)로 나눴다. 배경용 BannerPole, WhiteFlag, HouseCrest, HouseBench, TreatyPapers, SpearRack, RestingShields를 추가했다. 바닥은 12번, 탁자는 62번의 프리팹을 함께 쓴다. 씬은 Scenes/TestScenes/BorderFort_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. BorderFort_Test에서 Play한다. 안쪽 벽 양 끝에 군기, 그 안쪽에 창문 두 개, 가운데에 긴 의자, 그 앞에 탁자, 앞쪽 바닥에 화살촉이 있다.
2. 빈손으로 군기 두 장을 조준하고 좌클릭을 유지한다. 봉만 남고 군기가 바닥에 접힌다.
3. 빈손으로 화살촉 여섯 개를 줍는다. 보자기 개수가 6이 된다.
4. 빈손으로 탁자의 봉랍 세 곳을 조준하고 좌클릭을 유지한다. 조금씩 줄다가 사라진다.
5. 작은 천으로 창문 위의 그을음 두 곳과 의자의 문장 두 곳을 닦는다. 다른 도구로는 지워지지 않는다.

Test Runner의 EditMode에서 BorderFortTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

Unity 6000.4.0f1에서 BorderFortTests 4건이 통과했다. 눈높이 1.62m에서 대상 앞 0.9~1.2m에 선 조건으로 메서드를 직접 호출했다. 카메라 렌더링으로 씬 구성과 군기가 걷히는 모습을 확인했다. 실제 마우스 입력으로 다섯 목표를 수행하는 검사는 하지 않았다.

## 국경 요새 탐색 씬과 시신 수습 의뢰

`Assets/_Project/Scenes/TestScenes/BorderFortMap_Test.unity`를 열고 재생한다. 서문 안에서 동쪽 회담장을 바라보고 시작한다. 기존 `BorderFort_Test.unity`의 다섯 가지 청소 동작 검사는 별도로 유지한다. 이 탐색 씬에는 의뢰 수락, 목표 판정이나 수레와 운반 동작이 연결되어 있지 않다.

- `Assets/_Project/Prefabs/Quest/BorderFortMap.prefab`은 성벽 기준 72 × 60 m의 정적인 맵이다. 동쪽 회담장과 서문 밖 인계 공간은 중앙 석재 도로로 이어진다. 성벽 위와 외곽 산지는 배경이다.
- Blender로 만든 성벽, 탑, 회담장, 도로와 외곽 지형은 `Art/Quests/BorderFortMap`에 있다. 가구와 장비는 프로젝트의 VARCO 3D 제작물인 Watchtower, KnightYard, GateScriptorium 모델을 참조한다.
- `Quest59Anchors` 아래의 빈 위치 오브젝트는 팀원이 배치에 사용할 기준점이다. CourtyardBody와 HallBody는 각각 북쪽과 남쪽에 한 곳씩 있다. WestCartInner와 WestCartOuter는 서문 밖에 각각 두 곳씩 있다. 나머지는 부러진 화살대, 무기 파편, 핏자국, 창틀 그을음 위치다.
- 확인할 때는 회담장 양쪽 탁자 사이와 안뜰에서 중앙 도로로 나온 뒤 흰 깃발 아래를 지나 서문 밖 인계 지점까지 이동한다. 실제 시신과 수레를 연결한 뒤에는 운반 중 충돌과 각 수레의 인계 판정을 다시 확인한다.

Unity 6000.4.0f1에서 새 씬을 다시 열고 모델, 재질, 스크립트 누락 여부와 카메라 다섯 곳의 렌더링을 확인했다. 반경 0.61 m의 캡슐로 시신 위치에서 중앙 도로, 서문, 수레 자리까지 연결되는 10개 구간을 검사해 충돌이 없었다. EconomyManagersTests.QuestLetters_ReadFromCsv도 통과했다.
