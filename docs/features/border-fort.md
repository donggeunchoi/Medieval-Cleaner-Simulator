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
