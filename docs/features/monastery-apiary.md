의뢰 40번(벌집을 닮은 왕관)의 현장인 중세 수도원 양봉장과 작업실의 건물, 사물, 오염 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [창문 닦기](cleaning.md) · [쓰레기 보자기](litter-bag.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[게임 화면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Gameplay.png>) · [전경](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Overview.png>) · [우물 광장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Plaza.png>) · [벌통 마당](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-SkepYard.png>) · [약초밭](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-HerbGarden.png>) · [과수원](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Orchard.png>) · [예배당](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Chapel.png>) · [꿀 창고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-HoneyStore.png>) · [작업실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Workshop.png>) · [밀랍 작업대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-WaxBench.png>) · [거름망](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-StrainTable.png>) · [전체 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-Plan.png>) · [작업실 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/MonasteryApiary-WorkshopPlan.png>)

## 현장

양봉 수사 안셀름이 꿀을 거르던 날, 견습생이 벌집 왕관을 쓰고 왕위를 선포한 늦은 오후의 수도원 양봉장이다. 남문 안에서 시작해 우물 광장을 지나 작업실로 들어간다.

돌아다니며 청소하도록 넓게 만들었다. 담장 안이 64×52m, 3,328㎡다. [성벽 망루](wall-watchtower.md) 세 층을 합친 585㎡의 약 5.7배다. 작업실 안쪽은 16×11m(176㎡), 높이는 4.1m다.

| 구역 | 위치 | 주요 사물 |
|---|---|---|
| 남문과 큰길 | 남쪽 가운데 | 문루, 빗장문, 판석 길 |
| 우물 광장 | 가운데 | 지붕 우물, 둥근 돌바닥 |
| 벌통 마당 | 남서쪽 | 벌통 선반집 6채, 꿀 수레, 벌통 짜는 작업대 |
| 약초밭 | 남동쪽 | 라벤더·약초 밭 12개, 받침대 벌통 |
| 예배당 앞 | 북서쪽 | 예배당, 밀랍초 걸이, 사과나무 |
| 작업실 | 북쪽 가운데 | 화덕, 밀랍 작업대, 거름망 탁자, 압착기, 꿀단지 선반, 왕관 |
| 과수원과 꿀 창고 | 북동쪽 | 사과나무, 통나무 벌통, 꿀 창고 |

담장 벽감 28곳에도 짚 벌통을 넣었다. 중세 수도원에서 벌통을 비바람에서 지키던 방식이다.

| 도구 | 수 | 대상 |
|---|---:|---|
| 대걸레 | 21 | 흐른 꿀, 진흙 발자국, 물, 떨어진 사과즙 |
| 빗자루 | 23 | 낙엽, 짚, 재, 먼지, 거미줄 |
| 작은 솔 | 19 | 밀랍, 이끼, 새똥, 눌어붙은 찌꺼기 |
| 작은 천 | 5 | 기름, 그을음, 손자국 |
| 작은 천(유리) | 12 | 작업실 창 4개의 그을린 유리 |
| 맨손 | 20 | 벌집 조각. 거름망 안 5개, 바닥과 마당 15개 |

모두 100곳이다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 의뢰서의 할 일 세 가지는 작업대의 밀랍(Workbench wax, South bench wax), 거름망과 바닥의 벌집 조각(Honeycomb piece), 바닥의 꿀(honey)이다. 나머지는 넓은 맵에 맞춘 추가 일감이다.
- 벌집 조각은 열 개마다 보따리로 묶인다. 이 현장에는 수레가 없으므로 바닥에 내려놓고 이어서 줍는다.
- 꿀(`HoneySpill`)은 51번의 MeadSpill 모델을 쓰고 재질만 실내등을 받게 바꿨다. 밀랍(`Beeswax_A`, `Beeswax_B`)은 새 모델이며 오염 종류는 기존 Wax다. 새 오염 종류는 추가하지 않았다.
- 작업대와 거름망 탁자의 충돌 상자는 상판 높이까지만 둔다. 모델 전체로 두면 위에 놓인 밀랍과 벌집 조각을 조준할 수 없다.
- 풀은 오염과 사물이 있는 자리를 비워 심었다. 오염을 옮기면 풀에 가리지 않는지 확인한다.
- `FieldAtmosphere`가 오후 하늘, 안개, 환경광을 켠다. 하늘의 해와 `Afternoon sun`의 방향을 같게 유지한다.

## 에셋

| 경로 | 용도 |
|---|---|
| Prefabs/Art/House/MonasteryApiary/MonasteryApiary | 양봉장 건물, 사물, 조명, 충돌체 |
| Prefabs/Quest/MonasteryApiaryField | 양봉장에 오염, 벌집 조각, 햇빛, 입장 위치를 더한 의뢰 현장 |
| Prefabs/Interaction/CombPiece_A, B, C | 줍는 벌집 조각 |
| Prefabs/Art/40 | 꿀과 밀랍 오염 |
| Art/House/MonasteryApiary | 모델, 재질, 텍스처, 하늘 셰이더 |

VARCO 3D 플로우 `90298d88-3295-4f83-b7a2-20f18ff4ae77`에서 이미지 20장과 모델 20개를 만들었다. 원본 GLB는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| AbbeyChapel | 수도원 예배당 | 10.3×13.0×11.7m | 70,000 | 4096 | `edcad422-3c00-4976-a58e-ed86ff1ba97f` |
| HoneyStore | 꿀 창고 | 8.8×8.5×7.1m | 69,999 | 4096 | `4f2683a5-3498-4dc9-b9f5-766433a8b7d9` |
| SkepShelter | 벌통 선반집 6채 | 4.6×3.8×1.6m | 21,999 | 2048 | `212d5152-8ac9-4f89-aa87-c7eb4bda55c1` |
| StrawSkep | 받침대 벌통 8개 | 0.9×1.7×0.9m | 8,999 | 2048 | `936c6f03-6b54-4983-bd3a-c0f2dcc0dfb8` |
| LogHive | 수사 얼굴을 새긴 통나무 벌통 8개 | 0.8×2.1×0.9m | 11,000 | 2048 | `c6008ee4-f2e7-4aa3-8642-897e059ebfd6` |
| HoneyPress | 꿀 압착기 | 2.3×2.4×1.7m | 26,000 | 2048 | `ad0a6a3d-f646-413c-9cad-b19dd7d5e963` |
| StrainTable | 구리 거름망 탁자 | 1.6×1.1×1.4m | 23,999 | 2048 | `dd6d2b14-a410-4b81-90d2-61638a17684b` |
| WaxBench | 밀랍 작업대 2개 | 2.5×1.2×0.9m | 22,000 | 2048 | `4480e339-d620-46aa-b179-cc978ca0d1a0` |
| WaxHearth | 밀랍을 녹이는 화덕 | 3.0×3.7×2.2m | 29,999 | 2048 | `478732f4-57c1-48e8-bff0-f9f5ed88a236` |
| CandleRack | 밀랍초 걸이 2개 | 1.7×2.1×0.8m | 23,999 | 2048 | `c0be7b56-376a-44b3-83e4-976226e48688` |
| HoneyShelf | 꿀단지 선반 2개 | 2.3×2.4×0.8m | 25,999 | 2048 | `45850209-03b2-4186-8462-bc6931070b27` |
| KeeperStand | 양봉 수사복 걸이 | 1.0×1.9×0.6m | 21,999 | 2048 | `b6c6d41a-1fa3-4938-84fc-643477208f01` |
| HoneyCart | 꿀 수레 2대 | 1.9×1.9×2.8m | 24,000 | 2048 | `28a4d1a9-f9ea-45be-82cf-b694faca8e3b` |
| AbbeyWell | 지붕 우물 | 2.1×3.4×2.9m | 28,000 | 2048 | `5cfbc414-b4f9-41bb-83a5-dbc75f2f8d8c` |
| AppleTree | 사과나무 16그루 | 5.4×5.2×3.8m | 13,000 | 2048 | `bb91f40c-d795-4cfe-9786-565a0a1e611d` |
| HerbBed | 라벤더·약초 밭 12개 | 4.2×0.9×1.6m | 11,000 | 2048 | `fde594e4-d00d-496d-b751-e82ecbf202bc` |
| BeeSaint | 양봉가의 수호성인상 | 1.1×3.0×0.7m | 23,999 | 2048 | `a84534ac-e0c7-4e97-9b35-08987a01ffc2` |
| HoneyBarrels | 꿀통 받침 3개 | 1.7×1.5×1.0m | 19,999 | 2048 | `d54106ba-5b1f-412d-9b0b-01edfbbff3d7` |
| SkepBench | 벌통 짜는 작업대 3개 | 1.7×1.4×1.1m | 20,000 | 2048 | `61ded818-6842-4cb1-aa88-95651f2d2d31` |
| AbbeyGate | 남문 문루 | 7.0×7.0×2.9m | 45,000 | 2048 | `9e04679f-8f35-4b8a-88ac-db027b6760e7` |

- 생성 모델은 Blender에서 비틀림, 방향, 크기를 맞추고 삼각형 수를 줄였다. 밀랍 작업대와 거름망 탁자는 선 눈높이에서 윗면이 보이도록 높이만 80%로 낮췄다.
- 작업실 벽·바닥·천장·지붕, 담장과 벽감 벌통, 길, 풀과 들꽃, 바깥 풍경, 벌집 조각, 왕관, 밀랍, 꿀통은 치수를 맞춰야 해서 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/MonasteryApiary_Test`에서 Play한다. 남문 안에서 시작하고 ‘남은 오염 100 / 100’과 양봉장 도면이 표시된다.
2. 큰길을 따라 우물을 돌아 작업실로 들어간다. 담장과 남문 밖으로는 나갈 수 없다.
3. 작은 솔로 작업대의 밀랍을 문지르면 사라진다. 다른 도구로는 변하지 않는다.
4. 거름망의 벌집 조각을 맨손으로 클릭하면 보자기에 담긴다.
5. 대걸레로 바닥의 꿀을 닦는다. 창유리는 클릭해 작은 천으로 문지른다.

Test Runner의 EditMode에서 MonasteryApiaryTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- MonasteryApiaryTests는 남문에서 걸어서 223곳 모두에 조준이 닿는지, 담장 밖으로 나갈 수 없는지, 이동 컨트롤러로 작업실을 지나 동쪽 문으로 나올 수 있는지, 도구 구분과 벌집 조각 줍기를 검사한다.
- 의뢰서 CSV에 40번을 추가했다. 의뢰 수와 경험치 합계를 세는 EconomyManagersTests의 기대값도 고쳤다.
- 전체 EditMode 테스트 272개가 모두 통과했다. 게임 화면 포커스가 필요한 상점 테스트 2개는 창 모드로 실행했다.
- Main과 WorkCycle_Test의 게시판과 작업 사이클에 연결했다. 은화 36닢을 받는다. [연결 기록](work-cycle.md#07번-기사-훈련장과-40번-양봉장-연결)
- 구역별 화면과 평면, HUD를 캡처해 확인했다.
- 테스트 씬을 Play 모드로 실행해 로딩 화면이 끝나고 이동할 수 있게 되는 것까지 확인했다. RTX 3070, 에디터 Game 창 1918×953에서 남문·남서쪽·남동쪽·작업실 네 자리의 프레임 시간 중앙값은 9.7~10.4ms, 상위 5%는 11.1ms 이하다. 현장 전체는 약 185만 삼각형이며 그림자를 포함한 한 화면의 렌더링은 최대 약 873만 삼각형이다. 낮은 사양의 기기와 빌드에서는 재지 않았다.
- 사람이 마우스·키보드로 처음부터 클리어까지 플레이한 시간은 아직 재지 않았다.
- 2026-12-28 돌길이 만나는 곳에서 겹친 돌판을 잘라 바닥이 자글거리던 문제를 고쳤다. [해결 기록](../troubleshooting/paving-slab-flicker.md)
