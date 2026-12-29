의뢰 52번(마지막 밤의 별자리)의 청소 목표 네 가지와 뚫은 별구멍만큼 천장에 별이 드러나는 성탑 천문대 테스트 씬을 담당한다.

[기능 목차](README.md) · [별 4개 의뢰의 치울 것 모델](four-star-quest-props.md) · [의뢰서 데이터](quest-letters.md) · [청소](cleaning.md) · [도구](tools.md)

## 동작

| 청소 목표 | 조작 | 담당 |
|---|---|---|
| 들보의 거미줄 걷기 | 빗자루, 좌클릭 유지 | FloorDirt의 Cobweb 3곳 |
| 구리판의 먼지 털기 | 작은 천, 좌클릭 유지 | FloorDirt의 ShelfDust 3곳 |
| 막힌 별구멍 뚫기 | 솔, 좌클릭 유지 | FloorDirt의 PlateRust 12곳. 구멍마다 따로 뚫는다 |
| 등잔 유리의 그을음 닦기 | 작은 천, 좌클릭 유지 | FloorDirt의 WindowSoot 3곳 |

- 새 동작과 새 오염 종류 없이 앞 의뢰의 기능을 다시 쓴다.
- 천장의 별은 처음부터 켜져 있고, 별마다 천장과 같은 재질의 덮개(StarCap)가 앞을 가린다. 덮개는 그 별구멍의 때(StarHolePlugs)의 자식이라, 때를 다 뚫어 오브젝트가 꺼지면 덮개도 함께 사라져 별이 드러난다. 별을 켜는 코드는 없다.
- StarHolePlugs 1~7이 사라가 그린 삐뚤빼뚤한 북두칠성이다. 구멍마다 별 하나만 연결해 국자 모양이 읽히게 한다. 8~12에는 작은 별을 함께 연결한다.
- 순서는 자유다. 등잔을 닦지 않아도 별은 드러난다. 게시판 의뢰, 목표 진척 집계, 보상, 테스트 씬 공용 HUD와는 연결하지 않았다.

## 씬과 에셋

- 모델과 재질은 Art/Quests/Star4/52, 프리팹은 Prefabs/Art/52에 있다. 배경용 CopperPlate, PlateStand, StarHole, OilLamp, StarDome, CeilingStar, StarCap, Telescope, PupilStool을 추가했다.
- StarDome과 StarCap의 재질은 같은 M_NightDome이어야 한다. 다르면 덮개가 천장에 비쳐 보인다. M_NightDome은 불투명도 1의 투명 재질로 두고 깊이를 쓴다. 불투명 재질로 바꾸면 화면 음영(SSAO)이 덮개 둘레에 둥근 자국을 남긴다.
- 씬은 Scenes/TestScenes/StarPlate_Test이며 빌드 목록에 넣지 않는다. 모두 미리 배치하므로 풀을 두지 않는다.

## 검증 방법

1. StarPlate_Test에서 Play하고 천장을 올려다본다. 별이 하나도 보이지 않는다.
2. 빗자루로 뒤쪽 들보의 거미줄 세 곳을 걷는다.
3. 작은 천으로 구리판의 먼지 세 곳과 그 아래 등잔 유리의 그을음 세 곳을 닦는다.
4. 솔로 구리판의 막힌 구멍 열두 개를 하나씩 뚫는다. 뚫을 때마다 천장에 별이 드러난다.
5. 다 뚫은 뒤 천장을 본다. 왼쪽에 삐뚤빼뚤한 북두칠성이 있고, 뒷벽의 그림과 같은 모양이다.

Test Runner의 EditMode에서 StarPlateTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

Unity 6000.4.0f1에서 StarPlateTests 3건이 통과했다. 작업 환경에서 지운 경제 파일을 되돌린 복사본에서 실행했다. 대상 앞 0.9m에 선 조건으로 메서드를 직접 호출했다. 카메라 렌더링으로 씬 구성과 구멍을 뚫기 전후의 천장을 확인했다. 실제 키보드와 마우스 입력으로 하는 검사는 하지 않았다.

## 52번 성탑 천문대 확장 씬

`Assets/_Project/Scenes/TestScenes/Observatory52_Test.unity`는 기존 StarPlate_Test에서 구리판, 등잔, 별구멍과 천장 별을 가져온 독립 씬이다. Play 후 중앙 관측실에서 뒤로 나와 황동 눈금을 따라 회랑을 돌면 아치창 12개와 천구의, 독서대를 볼 수 있다. 메인 씬이나 게시판에서는 진입할 수 없다.

조경 선택 목표는 관측창을 가리는 화분의 웃자란 가지 다듬기다. Play 중 Hierarchy에서 `Meridian Gallery` 아래 `Optional 52 - Prune overgrown branches`를 껐다 켜면 북쪽 창가의 오른쪽 화분에서 웃자란 가지와 꽃만 사라졌다 돌아온다. 가위 입력과 목표 판정은 연결하지 않았다.

회랑과 화분, 외부 풍경은 `Art/Observatory52`의 메시와 재질을 사용한다. 모두 씬에 미리 배치한 정적 오브젝트라 반복 생성이나 풀링이 필요 없다. 가지의 활성 상태는 관측창이 화면 밖에 있을 때도 유지한다.
