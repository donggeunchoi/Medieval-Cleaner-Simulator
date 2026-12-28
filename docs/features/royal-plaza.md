의뢰 12번(행렬이 멈춘 광장)의 현장인 중세 왕궁 대광장의 지형, 건물, 사물, 오염 배치를 담당한다.

[기능 목차](README.md) · [12번 청소 동작](royal-square.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [쓰레기 보자기](litter-bag.md) · [화면](ui.md) · [환경](environment.md)

[전경](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Bird.png>) · [성문](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Gate.png>) · [무너진 장식문](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Arch.png>) · [분수](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Fountain.png>) · [왕궁](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Palace.png>) · [예배당](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Chapel.png>) · [시계 회관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Clock.png>) · [왕실 관람석](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-RoyalBox.png>) · [연주대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Stage.png>) · [음식 장터](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Market.png>) · [물감 작업장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Paint.png>) · [꽃시장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Flowers.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/RoyalPlaza-Plan.png>)

## 현장

왕실 전령 세드릭이 맡긴, 비가 막 그친 오전이다. 왕실 행렬을 맞으려고 세운 장식문이 밤비에 주저앉았고 왕의 마차는 성문 밖에서 기다린다. 남쪽 성문 안에서 시작해 무너진 장식문과 분수를 지나 북쪽 왕궁 계단에 이른다.

걸어 다니는 광장은 폭 84m, 깊이 72m(6,048㎡)로, 72×56m인 [기사 훈련장](knight-training-yard.md)의 1.5배다. 오염 69곳을 닦고, 못 20개를 줍고, 천막 6장과 배수구를 막은 꽃줄 5개를 걷는다.

| 구역 | 오염 | 종류 | 주요 사물 |
|---|---:|---|---|
| 무너진 장식문 | 4 | 나뭇조각, 꽃잎, 진흙, 붉은 물감 | 장식문, 받침돌 2, 부러진 널빤지 6 |
| 목수 작업장 | 3 | 나뭇조각, 짚, 바퀴 진흙 | 목수 수레, 목재 더미 |
| 물감 작업장 | 3 | 붉은 물감, 붓 헹군 물, 진흙 | 물감 작업대 3, 간판 |
| 성문과 행렬 길 | 5 | 발굽 자국, 말똥, 진흙, 낙엽 | 성문, 난간, 가로등, 전령의 책상 |
| 왕의 분수 | 5 | 넘친 물, 이끼, 장미 꽃잎, 포도주, 발굽 자국 | 분수, 돌의자 4, 장미 화분 8 |
| 음식 장터 | 5 | 파이, 맥주, 기름, 짚, 진흙 | 노점 3, 상자 |
| 꽃시장 | 4 | 꽃잎, 물, 진흙, 이끼 | 꽃수레 2, 화분 |
| 시민 관람석 | 9 | 음식 부스러기, 포도주, 물웅덩이, 낙엽 | 관람석 2, 해시계, 왕실 관람석, 연주대 |
| 왕궁 계단 앞 | 9 | 진흙, 물웅덩이, 물감, 낙엽, 이끼 | 기마상 2, 돌사자, 붉은 융단 |
| 왕궁 테라스 | 6 | 물웅덩이, 낙엽, 촛농, 진흙 | 왕궁 정문, 돌사자, 화분, 돌의자 |
| 양쪽 회랑 | 16 | 먼지, 낙엽, 이끼, 진흙, 촛농, 거미줄, 손자국 | 아치 회랑, 등불 |

도구별로는 대걸레 27곳, 빗자루 24곳, 작은 솔 15곳, 작은 천 3곳이다. 오염과 못은 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 의뢰서의 이야기, 목표 다섯 가지, 후일담, 보상 은화 60닢은 원문 그대로다.
- 천막과 꽃줄은 [12번 청소 동작](royal-square.md)의 PullAway와 모델을, 나뭇조각과 붉은 물감은 같은 작업의 오염을 쓴다. 꽃줄을 빼면 그 배수구의 고인 물이 내려간다.
- 못은 열 개가 한 보따리로 묶인다. 열 개는 부러진 널빤지 둘레, 열 개는 광장 곳곳에 떨어져 있다.
- 분수 난간이 눈높이보다 높아 물이 보이지 않아서 수조만 1.2m로 낮췄다.
- `FieldAtmosphere`로 비 갠 하늘과 무지개, 낮은 햇빛, 먼 안개를 켠다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/RoyalPlaza/RoyalPlaza | 광장, 왕궁, 건물, 사물, 조명, 충돌체 |
| Prefabs/Quest/RoyalPlazaField | 광장에 오염, 못, 천막, 꽃줄, 햇빛, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/RoyalPlaza에, 원본 GLB와 RoyalPlaza.blend는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| PalacePortal | 왕궁 정문 | 21.1×24.0×8.5m | 60,000 | 4096 | `c4f7c75c-e5a0-4228-bb0f-9032fabbee49` |
| RoyalChapel | 왕실 예배당 | 18.0×29.9×29.1m | 50,000 | 4096 | `aa9d86a0-059e-4fe7-86c8-c190aabdd69a` |
| ClockHall | 시계 회관 | 22.0×31.6×9.4m | 50,000 | 4096 | `f9be3948-15d5-4a44-8ff6-b55a53459fbb` |
| NobleHouse | 귀족 저택(14채) | 7.9×15.5×9.1m | 20,000 | 4096 | `61f97c67-42e5-46f4-85ef-9a8c97bd74f5` |
| KingFountain | 왕의 분수 | 10.0×7.8×10.0m | 42,000 | 4096 | `b236825d-1cae-4573-aa28-336937e5d48b` |
| EquestrianStatue | 기마상 2 | 3.5×7.2×3.0m | 28,000 | 4096 | `9ce49bf1-cd98-4bb8-be12-f15dd3c944ff` |
| RoyalBox | 왕실 관람석 | 8.0×7.4×6.9m | 37,999 | 4096 | `316ea3a2-84dc-4202-8a44-ea0d3deddc2f` |
| FallenArch | 무너진 장식문 | 9.6×5.1×5.6m | 42,000 | 4096 | `cee83035-7dee-4a89-afa7-5e2cf8915d4c` |
| CarpenterWagon | 목수 수레 | 2.5×2.3×4.6m | 24,000 | 2048 | `ed9a708e-4926-43be-b0b3-064c2f991358` |
| RoyalCarriage | 성문 밖에서 기다리는 왕실 마차 2 | 2.5×3.8×4.5m | 34,000 | 4096 | `be45cde1-7fdb-462a-9d50-dc50907e6491` |
| StoneLion | 문장 돌사자 6 | 1.3×3.0×1.5m | 18,000 | 2048 | `e2894fcc-1c88-4557-8362-770729b3abcc` |
| StreetLantern | 가로등 12 | 1.0×4.4×0.8m | 9,000 | 2048 | `4f37110e-9521-4954-9199-3d1cb52f4d01` |
| FlowerCart | 꽃수레 2 | 3.4×3.3×3.0m | 24,000 | 2048 | `1e4dba0c-989c-40e8-85c6-cdcd5d281d1d` |
| RoseUrn | 장미 화분 16 | 1.4×2.1×1.3m | 11,000 | 2048 | `f88fc517-b8be-4595-82aa-2ac90a4b6d2d` |
| PaintStation | 물감 작업대 3 | 2.0×1.8×1.4m | 22,000 | 2048 | `eee465a4-7418-4000-9fba-9d916d5aa02b` |
| GrandSundial | 해시계 | 2.7×2.2×2.7m | 18,000 | 2048 | `21bacc92-6176-4490-9451-3ee27e5178c5` |
| HeraldDesk | 전령의 책상 | 1.2×1.8×0.6m | 17,999 | 2048 | `abd798fc-e78d-4ffa-bc3c-df959e8a7b6f` |
| MusicStage | 악사 연주대 | 6.4×4.3×6.8m | 30,000 | 2048 | `b0a6f0d9-b056-4e0b-b39a-96348ceb360f` |
| FeastStall | 음식 노점 3 | 4.2×3.7×1.6m | 27,999 | 2048 | `945bdfe4-48c7-43a9-82ac-5fba0b1a8be2` |
| StoneBench | 사자발 돌의자 6 | 2.6×1.2×1.2m | 7,999 | 2048 | `6cf9e474-fdbe-4683-a266-8f5742d742b8` |
| BannerTrophy | 깃발과 투구창 장식 4 | 2.5×3.4×0.9m | 16,000 | 2048 | `b78c7f87-5bd3-4255-a9fc-fa1a3307c114` |
| ParadeBarrier | 행렬 길 난간 10 | 1.9×1.7×0.4m | 7,000 | 2048 | `c698d1e8-c4d7-48b3-8eba-8cdfd65d49aa` |

- 생성 모델은 Blender에서 비틀림과 방향, 크기를 맞추고 삼각형 수를 줄였다. 먼 거리에서는 Unity의 메시 LOD로 더 단순한 모양을 쓴다.
- 왕궁 본관과 탑, 테라스와 계단, 회랑, 성문, 판석 바닥, 관람석, 깃대와 삼각 깃발, 배수로는 치수를 맞춰야 해서 Blender 스크립트로 제작했다.
- 연주대 마루에 난 구멍은 Blender로 만든 마루판(SM_StageFloor)을 덧대 막았다.
- 돌과 나무 재질 일부는 [종탑](bell-tower.md)과 [성벽 망루](wall-watchtower.md)의 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/RoyalPlaza_Test`에서 Play한다. 성문 안에서 시작하고 ‘남은 오염 100 / 100’와 광장 도면이 표시된다.
2. 길을 따라 무너진 장식문으로 간다. 우클릭을 유지해 빗자루를 고르고 좌클릭을 유지해 나뭇조각을 쓴다. 쓴 곳은 지도에서 사라진다.
3. 맨손으로 널빤지 둘레와 광장의 못 20개를 줍는다. 열 개가 모이면 보따리로 묶인다.
4. 맨손으로 줄무늬 천막을 바라보고 좌클릭을 유지한다. 천막이 접힌다. 배수구의 꽃줄도 같은 방법으로 빼면 고인 물이 내려간다.
5. 대걸레로 남동쪽 물감 작업장의 붉은 물감을 닦는다.
6. 분수를 지나 왕궁 계단을 올라가 테라스까지 걸어간다.

Test Runner의 EditMode에서 RoyalPlazaTests를 실행하면 배치, 도달 가능 여부, 도구별 제거, 천막과 꽃줄, 진행률을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- RoyalPlazaTests는 성문에서 걸어서 오염 241곳, 못 10개, 천막 6장, 꽃줄 5개에 모두 조준이 닿는지, 광장 밖으로 나갈 수 없는지, 꽃줄마다 자기 배수구의 물과 이어졌는지 검사한다.
- 첫 검사에서 회랑 천장 구석의 거미줄 4곳에 손이 닿지 않아 벽 3.1m 높이로 내렸다. [해결 기록](../troubleshooting/dirt-out-of-reach.md)
- 배치 모드 에디터에서 오염 그림을 처음부터 계산하는 조건으로 현장 사본 생성에 1.42초, 지도 한 번 그리기에 3.92ms가 걸렸다. 241곳이 40가지 그림을 나눠 쓴다.
- EditMode 전체 351건을 열네 묶음으로 나눠 배치 모드로 실행했다. 348건 통과, 실패 0건, 건너뜀 3건이다. 건너뛴 ShopVisitTests, ShopkeeperTalkTests, ToolShopTests의 키 입력 검사는 게임 화면 포커스가 필요하며 이번에는 창 모드로 실행하지 않았다.
- 항구 여관과 새 맵 연결이 들어온 최신 main을 합친 뒤 현장, 의뢰서, 로딩, 작업 사이클 관련 테스트 172건을 다시 실행해 모두 통과했다.
- `QuestField`의 진행률은 오염, 못, 천막, 꽃줄을 모두 합쳐 100곳으로 센다. 천막과 꽃줄까지 걷어야 의뢰가 끝난다.
- Main과 WorkCycle_Test의 게시판과 작업 사이클에 연결했다. 은화 60닢을 받는다. [연결 기록](work-cycle.md#09번-항구-여관과-12번-왕궁-대광장-연결)
- 구역별 화면과 평면, Play 중의 로딩 화면과 HUD를 캡처해 확인했다. 개발자가 RoyalPlaza_Test 확인을 마쳤다고 응답했다. 클리어까지 걸리는 시간과 화면 프레임은 재지 않았다.
