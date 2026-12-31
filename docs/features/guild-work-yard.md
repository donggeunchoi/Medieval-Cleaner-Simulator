마차 정비, 말 손질, 대장간 의뢰를 수행할 의뢰용 야외 훈련장 맵의 배치를 담당한다.

[기능 목차](README.md) · [직업 라이선스와 실습](license.md) · [작업 사이클](work-cycle.md)

## 배치

`Prefabs/Art/Training/GuildWorkYard.prefab` 이 원본이다. 라이선스 훈련장 `GuildHall.prefab`의 배리언트라서 구역의 설비를 고치면 이 맵에도 반영된다.

- 정문에서 보아 왼쪽부터 마구간, 대장간, 마차 정비소 구역이 나란히 있다.
- 관리인(쓰레기 줍기)과 조경 구역, 그 소품은 없다. 대장간은 조경이 있던 가운데로 옮겼다.
- 앞마당은 남북으로 6m 줄였다. 상점으로 돌아가는 간판은 뺐고, 정문은 장식이다.

| 자식 이름 | 용도 |
|---|---|
| `Yard arrival` | 정문 안쪽 도착 지점 |
| `LC-03 entry`, `LC-04 entry`, `LC-05 entry` | 마차, 대장간, 말 구역 앞 도착 지점 |
| `WheelwrightTraining`, `BlacksmithTraining`, `HorseTraining` | 구역별 작업 배치. 꺼져 있다 |
| `Station 3`, `Station 4`, `Station 5` | 마차, 대장간, 말 구역의 간판과 설비 |
| `Divider west`, `Divider east` | 구역 사이 울타리. 늘 켜져 있다 |
| `LC-03 closed`, `LC-04 closed`, `LC-05 closed` | 구역 입구를 막는 울타리. 원본에서는 꺼져 있다 |

## 의뢰별 맵

받은 의뢰의 구역에만 들어갈 수 있다. 나머지 두 구역은 입구 울타리로 막히고, 앞마당은 걸어 다닐 수 있다. 울타리의 충돌체는 짚 더미를 밟고 뛰어도 넘지 못하게 4m로 두었다.

| 의뢰 | 프리팹 (`Prefabs/Art/Training`) | 도착 지점 |
|---|---|---|
| 마차 | `WagonWorkYard` | `LC-03 entry` |
| 대장간 | `ForgeWorkYard` | `LC-04 entry` |
| 말 | `HorseWorkYard` | `LC-05 entry` |

셋 다 `GuildWorkYard`의 배리언트이고 입구 울타리만 다르다. 배치는 원본에서 고친다.

## 의뢰에 연결할 때

의뢰서와 현장 연결은 다른 담당자가 맡으며 아직 연결되지 않았다.

- 현장 배리언트 `Field번호.prefab`은 위 표의 의뢰별 맵을 상속하고, `QuestField`의 입장 위치에 표의 도착 지점을 연결한다.
- 작업 배치를 켤 때는 같은 자리의 전시물을 숨겨야 겹치지 않는다. 훈련장에서는 `HomeEntrance.stations`의 `display`가 이 일을 한다.
- `QuestField`는 지금 오염, 쓰레기, 걷을 물건만 세고 `IsPlayable`도 이것만 본다. 마차·말·대장간 작업의 진행도는 `TrainingCourse`에 있으므로 완료 판정에 넣는 코드가 필요하다.
- `LicenseTraining`은 작업을 마치면 자격을 기록한다. 의뢰에서는 자격 기록 없이 `TrainingCourse`와 `PracticeTools`만 써야 한다.

## 결정 사항

- 2026-12-31 개발자 결정: 훈련장을 하나 더 만들고 마차, 말, 대장간만 둔다. 이 의뢰는 해당 직업 라이선스가 있어야 받는다.
- 2026-12-31 개발자 요청: 의뢰를 받으면 그 구역에만 갈 수 있게 한다.
- 2026-12-31 개발자 요청으로 정문 간판을 `야외 길드 훈련장`에서 `길드 작업장`(`Board7`)으로 바꿨다. 라이선스 훈련장의 간판은 그대로다.
- 2026-12-31 개발자 요청으로 구역 간판을 직업 이름 대신 `마차 정비소`(`Board8`), `대장간`(`Board9`), `마구간`(`Board10`)으로 바꿨다.
- 구역을 한 줄로 놓은 것과 앞마당 크기는 작업 중 정한 값이라 바꿀 수 있다.
- `Main.unity`에는 놓지 않았다.

## 직접 확인 방법

`GuildWorkYard.prefab`을 Prefab Mode로 연다 → 위에서 내려다본다 → 말, 대장간, 마차 구역만 나란히 있고 조경 화단과 관리인 선반이 없다. 꺼진 작업 배치를 켜면 해당 구역 자리에 나타난다.

## 검증 기록

2026-12-31, Unity 6000.4.0f1 배치 모드. `GuildWorkYardTests` 4건과 `MapBoundaryTests` 2건, 기존 훈련장의 `FiveStationsShareOneOpenYardAndHaveWalkableEntrances`를 실행해 통과했다. 세 구역 구성, 작업 배치 위치, 도착 지점, 정문에서 걸어가는 길, 맵 밖 이탈을 검사한다. 위와 1인칭 시점을 촬영해 겹침이 없는 것을 확인했다. 이 맵에서 작업을 직접 플레이하지는 않았다.

구역 막기 추가 후 `GuildWorkYardTests` 7건 통과. 의뢰별 맵 세 개에서 도착 지점부터 걸어 갈 수 있는 자리를 모두 넓혀 가며, 맡은 구역에만 들어가지는 것을 확인했다. 짚 더미를 밟고 뛰어넘는 경우는 검사하지 않았다.
