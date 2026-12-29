의뢰 65번(통장이의 첫 주문)의 현장인 2층 강변 나무통 공방의 건물, 계단, 가구, 오염 배치를 담당한다.

[기능 목차](README.md) · [별 2개 의뢰 오염](two-star-quests.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [창문 닦기](cleaning.md) · [작업 사이클](work-cycle.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Exterior.png>) · [1층 작업장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Workshop.png>) · [첫 술통](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-FirstCask.png>) · [대형 술통](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-GreatTun.png>) · [2층 식당](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Supper.png>) · [권양기](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Hoist.png>) · [사무실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Office.png>) · [침실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Bedroom.png>) · [1층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Plan1.png>) · [2층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RiverCooperage-Plan2.png>)

## 현장

통장이 견습 마티아스가 첫 술통에서 물이 샌다고 믿는 아침이다. 1층 문 안에서 시작해 작업장과 창고를 치우고, 동쪽 벽 계단으로 2층에 오른다.

저장소에 올리지 않은 10×8m 단층 시안을 넓은 2층 공방으로 다시 만들었다. 층마다 안쪽 폭 18m, 깊이 14m로 두 층을 합치면 504㎡, 이전의 약 여섯 배다. 층 사이 높이는 4.4m, 계단은 폭 1.9m에 높이 0.2m, 깊이 0.3m인 단이 22개다.

| 층 | 공간 | 오염 | 주요 사물 |
|---|---|---:|---|
| 1층 | 작업장, 술통 창고 | 43 | 통 조립대, 굽는 화로, 대장 난로, 쇠테 모루, 숫돌, 긴 대패, 공구걸이, 첫 술통과 금 간 물동이, 대형 술통, 수레 |
| 2층 | 식당, 완성품 진열, 권양기, 사무실, 견습생 침실 | 43 | 식탁, 난로, 선반 3, 마무리 작업대, 권양기, 제도 책상, 장부장 2, 침대 2 |

도구별로는 빗자루 35곳, 대걸레 19곳, 작은 솔 18곳, 작은 천 6곳에 창문 유리 8곳이고, 맨손으로 줍는 잡동사니 10개가 있다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 의뢰서의 할 일은 대팻밥과 물기 두 가지에, 게시판에 연결하면서 아래 세 가지를 더해 다섯 가지다. 이야기, 은화 26닢, 경험치 20은 그대로다.
  - 1층 작업장의 톱밥과 재와 진흙 치우기: 빗자루, 대걸레, 작은 솔
  - 2층의 먼지와 엎지른 포도주 치우기: 빗자루, 대걸레, 작은 솔
  - 창문 여덟 곳의 먼지와 기름때 닦기: 작은 천
- 이야기의 결말에 맞춰 첫 술통 바로 옆에 금 간 물동이를 놓았다.
- 2층 바닥의 짐 구멍으로 1층 수레가 보인다. 짐 구멍과 계단 구멍은 난간과 충돌체로 막았다.
- 지도는 플레이어가 있는 층만 보여 준다. 방식은 [성벽 망루](wall-watchtower.md)와 같다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/RiverCooperage/RiverCooperageInterior | 두 층의 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/RiverCooperage/RiverCooperage | 공방 외관 |
| Prefabs/Quest/RiverCooperageField | 실내에 오염, 강변 풍경, 햇빛, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/RiverCooperage에, 원본 GLB는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| CooperageHall | 공방 외관 | 18.0×18.0×13.8m | 90,000 | 4096 | `15507503-598d-48ec-99b7-f9c87821cca5` |
| GreatTun | 대형 술통 | 2.5×2.7×2.5m | 26,000 | 2048 | `90407d9e-9d17-4154-9135-741fe55fc404` |
| BarrelRaising | 통 조립대 | 2.3×1.9×2.2m | 25,999 | 2048 | `ee382b64-8ff8-46f6-9fea-7f7754d06f8b` |
| ToastingBarrel | 통 굽는 화로 | 1.9×2.0×1.9m | 26,000 | 2048 | `a4c523ed-03e7-4e29-b429-d1f0e4296416` |
| JointerPlane | 긴 대패 | 2.7×1.2×0.6m | 19,999 | 2048 | `fa3f6bf3-6d6e-455f-8454-81d2a67ea502` |
| HoopAnvil | 쇠테 모루 | 1.2×1.2×1.0m | 20,000 | 2048 | `2a6849d5-790a-403a-8985-9936052f505a` |
| Grindstone | 숫돌 | 1.6×1.5×1.4m | 21,999 | 2048 | `8c6293fa-38aa-4d36-8f63-a27e066924f2` |
| ToolRack | 공구걸이 | 2.1×2.4×0.6m | 30,000 | 2048 | `55937068-7232-4409-b2c6-848bbfd1be71` |
| BarrelCart | 술통 수레 | 1.5×1.7×2.0m | 26,378 | 2048 | `b1183804-b8c4-4c24-af4e-f926e84ac236` |
| BucketShelf | 완성품 선반 | 2.1×2.4×0.8m | 29,999 | 2048 | `42aa2e78-f4f5-4218-bffd-8a7586dd6303` |
| HoistWindlass | 짐 올리는 권양기 | 1.9×1.7×2.0m | 25,999 | 2048 | `f055894c-285c-4649-8176-889849ba4b33` |
| DraftDesk | 장인의 제도 책상 | 1.4×1.4×1.2m | 25,999 | 2048 | `25fd6f2c-ee51-4981-b26a-cf5565d9bbe5` |
| LedgerCabinet | 장부장 | 1.5×2.5×0.7m | 29,999 | 2048 | `67412674-eab0-4ceb-8e91-cf0abaa5af0c` |
| ApprenticeBed | 견습생 침대 | 1.4×1.4×2.6m | 21,999 | 2048 | `27afea4c-7bce-4aad-8a28-d7583017d3d4` |
| SupperTable | 식탁과 긴 걸상 | 3.0×1.6×2.0m | 30,000 | 2048 | `3fecac67-6899-4a9e-a677-7b821106b42d` |

- 생성 모델은 Blender에서 비틀림과 방향, 크기를 맞추고 삼각형 수를 줄였다.
- 공구걸이 원본은 같은 이름의 다른 원본과 구분하려고 `CooperToolRack.glb`로 저장했다.
- 술통 수레는 한쪽 바퀴가 짧게 생성돼 온전한 쪽을 거울로 붙이고 손잡이 받침대를 더했다.
- 벽, 바닥, 천장, 계단, 난간, 등불, 깔개, 매단 술통, 첫 술통과 물동이, 통널 더미, 술통 묶음, 강변 풍경은 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.
- 난로, 술통 더미, 보급품 선반, 장작, 사물함, 책상, 긴 의자는 [성벽 망루](wall-watchtower.md)의 모델을, 작업대, 깎기 말, 톱질 받침, 목재 걸이, 대팻밥 바구니는 [목공소](village-carpentry.md)의 모델을 다시 쓴다.

## 검증 방법

1. `Scenes/TestScenes/RiverCooperageInterior_Test`에서 Play한다. 1층 문 안에서 시작하고 ‘남은 오염 96 / 96’과 1F 도면이 표시된다.
2. 동쪽 벽 계단으로 2층에 오른다. 도면이 2F로 바뀐다. 짐 구멍과 계단 구멍의 난간을 밀어도 떨어지지 않는다.
3. 오염은 우클릭을 유지해 맞는 도구를 고르고 좌클릭을 유지해 닦는다. 얼룩진 창 여덟 곳은 작은 천으로 닦는다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판 맨 왼쪽 아래의 65번을 수락한다. 공방으로 이동하고, 모두 치운 뒤 E를 누르면 은화 26닢을 받는다.
5. `RiverCooperage_Test`에서 외관을 본다.

Test Runner의 EditMode에서 RiverCooperageTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- 같은 날 Main과 WorkCycle_Test, 마을과 집 게시판, 이동 화면, 층별 도면에 연결했다. 게시판 자리는 맨 왼쪽 아래, 현장 위치는 x -4500이다. 이동 화면의 CooperageA/B.jpg는 작업장과 식당 미리보기 사진을 16:9로 잘라 만들었다. WorkCycleTests에서 수락, 이동, 1F·2F 도면 전환, 86곳 청소, 은화 26닢, 복귀, 다시 맡기를 확인했다.
- RiverCooperageTests는 1층 문에서 걸어서 86곳 모두에 조준이 닿는지, 이동 컨트롤러로 계단을 오르내릴 수 있는지, 층마다 도면이 바뀌는지, 구멍 위에 설 수 없는지, 오염 14종류가 맞는 도구에만 닦이는지 검사한다.
- 첫 검사에서 북동쪽 구석의 거미줄과 포도주에 손이 닿지 않아, 길을 막던 완성품 술통 묶음을 수레 옆으로 옮겼다. 모루 옆 그을음은 진흙 자국과 겹쳐 닦이지 않아 떼어 놓았다.
- EditMode 전체 271건 통과. 269건은 배치 모드에서 세 묶음으로, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다.
- 층마다 화면과 평면, HUD를 캡처해 확인했다. 실제 마우스·키보드 플레이, 클리어까지 걸리는 시간, 화면 프레임은 아직 확인하지 않았다.

## 1층 서쪽 창의 강변 풍경

공방은 공통 강변 재질 `M_River`로 지면·강·맞은편 집이 이어진 원화를 두 층에 투영한다. [1층·2층 시차 비교](daylight-backgrounds.md) 서쪽을 내려다볼 때 잔물결이 바다처럼 넓게 반복되던 공방 전용 수면 투영을 제거했다. 여덟 창은 닦은 부분에 중성 투명 유리를 드러낸다.

`RiverCooperageInterior_Test`에서 1층 서쪽 창을 닦고, 강둑을 내려다보며 옆으로 걷는다. 갈대와 둑이 그대로 보이고, 가까운 둑과 건너편 집의 위치가 서로 다른 속도로 변하는지 확인한다. [수정 전 보행 영상](daylight/cooperage-walk.mp4)에는 제거한 수면이 보인다.
