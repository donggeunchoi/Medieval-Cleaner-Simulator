의뢰 04번(대장장이의 검은 눈물)의 현장인 성벽 아래 대장간의 건물, 화덕, 가구, 오염과 쇳조각 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [창문 닦기](cleaning.md) · [쓰레기 보자기](litter-bag.md) · [작업 사이클](work-cycle.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Exterior.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Entry.png>) · [서쪽 화덕](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-ForgeWest.png>) · [물레 망치](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Hammer.png>) · [제철로](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Furnace.png>) · [딸의 가게](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Shop.png>) · [창고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Store.png>) · [다락에서 본 단조장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Gallery.png>) · [다락](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Loft.png>) · [1층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Plan1.png>) · [2층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BlacksmithForge-Plan2.png>)

## 현장

대장장이 오도가 딸에게 작업대를 물려주기 전날이다. 정문 안에서 시작해 단조장, 창고, 딸의 가게를 치우고 계단으로 다락에 오른다.

안쪽 폭 26m, 깊이 18m에 1층 468㎡와 다락 약 150㎡를 더해 약 620㎡다. 단조장은 지붕 트러스까지 트여 있어 다락 난간에서 화덕 두 기가 내려다보인다. 층 사이 높이는 4.4m, 계단은 폭 1.9m에 높이 0.2m, 깊이 0.3m인 단이 22개다.

| 층 | 공간 | 오염 | 주요 사물 |
|---|---|---:|---|
| 1층 | 단조장, 철 창고, 딸의 가게 | 57 | 화덕 2, 풀무 2, 모루 3, 물레 망치, 제철로, 담금질 물통 2, 공구걸이 2, 작업대 2, 숫돌, 숯 상자 4, 쇠막대 선반 2, 판매대, 진열장 3, 새 간판 |
| 2층 | 식사 자리, 침상, 손잡이 깎는 자리 | 23 | 식탁, 2층 침대 2, 제도 책상, 작업대, 목재 걸이, 깎기 말 |

도구별로는 빗자루 34곳, 작은 천 9곳, 대걸레 8곳, 작은 솔 13곳에 창문 유리 16곳이다. 여기에 맨손으로 줍는 쇳조각 20개가 있어 남은 오염은 100에서 시작한다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다. 화면 밖에서 쉬어도 되는 연출은 없다.

- 원래 필수 목표는 쇳조각 8개 수거와 그을음 5곳 닦기였다. 청소할 곳을 많이 늘려 달라는 요청에 따라 숯가루·쇳가루 쓸기, 젖은 바닥 닦기, 녹 긁어내기를 더해 목표 5개로 구성했다. 이야기와 은화 28닢은 원본 그대로다.
- 원본의 선택 목표 ‘구부러진 못을 새 간판에 걸기’와 사례금 8닢은 구현하지 않았다. 못은 가운데 작업대의 붉은 천 위에 놓인 장식이며, 새 간판은 가게에 세워 두었다.
- 쇳조각은 열 개마다 보따리로 묶인다. 바닥에 내려놓고 이어서 줍는다.
- 지도는 플레이어가 있는 층만 보여 준다. 방식은 [성벽 망루](wall-watchtower.md)와 같다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/BlacksmithForge/BlacksmithForgeInterior | 두 층의 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/BlacksmithForge/BlacksmithForge | 대장간 외관 |
| Prefabs/Quest/BlacksmithForgeField | 실내에 오염, 쇳조각, 성벽 풍경, 햇빛, 입장 위치를 더한 의뢰 현장 |
| Prefabs/Dirt/CharcoalSpill_A·B, ForgeScale_A·B | 숯 부스러기와 쇳가루. 빗자루로 쓴다 |
| Prefabs/Art/04/IronScrap_A~D | 줍는 쇳조각 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/BlacksmithForge에, 원본 GLB와 Blender 파일은 Art/House/Source~에 있다. 오염과 쇳조각 모델은 Art/Quests/Star2/04에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| ForgeHouse | 대장간 외관 | 30.0×21.7×14.9m | 80,297 | 4096 | `955aedd2-0edb-4a70-ad3b-b1e53764348c` |
| GreatForge | 벽돌 후드 화덕 | 3.8×4.8×3.5m | 30,000 | 2048 | `79dd7aab-3bbc-4c57-be8c-62e01da00ef8` |
| GreatBellows | 대형 풀무 | 3.2×2.0×1.8m | 24,000 | 2048 | `1ba4a3af-9c43-426d-8b08-72614fc438c4` |
| AnvilStump | 그루터기 모루 | 1.1×1.1×0.9m | 17,999 | 2048 | `a050dff4-446f-4e38-aaa7-e21a2612e3b8` |
| TripHammer | 물레 망치 | 4.4×3.1×1.7m | 25,999 | 2048 | `121c79c6-8db8-4daa-9405-2c5e4fb324dc` |
| BloomFurnace | 제철로 | 3.1×4.4×3.1m | 23,999 | 2048 | `3fc9079f-e05b-4da2-bb82-4a493db9b69b` |
| QuenchTrough | 담금질 물통 | 2.3×0.9×1.4m | 17,999 | 2048 | `f2132942-2f2b-4e06-93cd-82d6ea09f824` |
| SmithToolRack | 집게·망치 걸이 | 2.2×2.2×1.2m | 27,999 | 2048 | `78a9bd06-d324-4d94-9ace-deba13148187` |
| SmithBench | 바이스 작업대 | 2.7×1.1×1.0m | 23,999 | 2048 | `8210708f-c3cf-4e2c-9ad1-32c3ef27c773` |
| CharcoalBin | 숯 상자 | 1.7×1.7×1.7m | 20,000 | 2048 | `0e476487-50a4-4646-9ee0-ad992a1aceb2` |
| IronStockRack | 쇠막대 선반 | 2.3×1.9×1.2m | 23,999 | 2048 | `0ac6d7c2-6dfb-47e2-904f-c3c5d53cc11e` |
| ScrapBarrel | 고철통 | 0.9×1.0×0.9m | 16,000 | 2048 | `476726f4-b157-4116-9e66-e568515d8e08` |
| GrindWheel | 발판 숫돌 | 1.9×1.6×1.2m | 20,000 | 2048 | `77f4485d-6b36-4218-a6c5-f8332d5409c7` |
| ShopCounter | 가게 판매대 | 3.0×1.8×1.0m | 28,000 | 2048 | `ebe6e7a9-9ffc-4abb-b004-afec97b356fc` |
| IronwareShelf | 철물 진열장 | 2.3×2.2×0.6m | 28,000 | 2048 | `15dea9ab-7418-4f4f-9867-a8b17d6b50a3` |
| NewSignboard | 딸의 새 간판 | 1.8×2.3×0.7m | 17,999 | 2048 | `a1bcea87-59fe-49fb-9d03-722086ab5857` |

- 생성 모델은 Blender에서 방향과 크기를 맞추고 삼각형 수를 줄였다. 외관 앞벽 아래에 뚫려 나온 틈은 옆 돌벽 조각으로 메웠다.
- 화덕과 제철로는 색 텍스처에서 달아오른 부분만 뽑아 발광 텍스처를 만들었다. 화덕 위 숯은 Blender로 만들어 얹었다.
- 벽, 바닥, 트러스 지붕, 계단, 난간, 굴뚝, 등불, 쇠 덩이, 수레바퀴, 쇠찌꺼기, 못, 숯과 쇳가루, 성벽 풍경은 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓰고, 1층 석재만 그을음을 먹은 어두운 색(M_Soot*)으로 따로 두었다.
- 침대, 식탁, 책상, 술통 더미, 선반, 무기 걸이, 갑옷은 [성벽 망루](wall-watchtower.md)의 모델을, 목재 걸이, 깎기 말, 대팻밥 바구니는 [목공소](village-carpentry.md)의 모델을 다시 쓴다.
- 공유 이름과 겹치는 판매대 원본은 `BlacksmithCounter.glb`로 저장했다.

## 검증 방법

1. `Scenes/TestScenes/BlacksmithForgeInterior_Test`에서 Play한다. 정문 안에서 시작하고 ‘남은 오염 100 / 100’과 1F 도면이 표시된다.
2. 동쪽 칸막이 앞 계단으로 다락에 오른다. 도면이 2F로 바뀐다. 난간을 밀어도 단조장으로 떨어지지 않는다.
3. 오염은 우클릭을 유지해 맞는 도구를 고르고 좌클릭을 유지해 닦는다. 얼룩진 창 열여섯 곳은 작은 천으로 닦고, 쇳조각은 맨손으로 줍는다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판 맨 왼쪽 위의 04번을 수락한다. 대장간으로 이동하고, 모두 치운 뒤 E를 누르면 은화 28닢을 받는다.
5. `BlacksmithForge_Test`에서 외관을 본다.

Test Runner의 EditMode에서 BlacksmithForgeTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- 의뢰서 CSV의 19번과 21번 사이에 04번을 더했다. 이동 화면용 사진 BlacksmithA/B.jpg는 Features/UI/QuestLoading에 준비해 두었고, QuestLoading 프리팹에 등록했다.
- 같은 날 Main과 WorkCycle_Test, 마을과 집 게시판, 이동 화면, 층별 도면에 연결했다. 게시판 자리는 맨 왼쪽 위, 현장 위치는 x -3900이다. WorkCycleTests에서 수락, 이동, 1F·2F 도면 전환, 113개 청소, 은화 28닢, 복귀, 다시 맡기를 확인했다.
- VARCO 이미지 16장(320P)과 모델 16개(3,200P)에 모두 3,520포인트를 썼다.
- 자동 검사: BlacksmithForgeTests 8건 통과. 문 앞에서 걸어 오염 105곳과 쇳조각 8개에 모두 손이 닿고, 계단 왕복과 지도 전환, 도구 구분, 쇳조각 8개 담기, 난간, 창 방향을 확인했다.
- 처음에는 북쪽 담금질 물통이 계단 옆 통로를 막아 오염 3곳에 닿지 못했다. 물통을 남동쪽으로 옮긴 뒤 다시 검사해 통과했다.
- EditMode 전체 272건 가운데 270건 통과, 2건 건너뜀. 건너뛴 두 건(상점 구매 키, 상점 주인 말 걸기)은 게임 화면 포커스가 필요해 배치 모드에서 실행되지 않는다. 한 번에 돌리면 10분을 넘겨 묶음으로 나눠 실행했다.
- 의뢰가 하나 늘어 EconomyManagersTests에 04번 확인을 더하고 보상 합계 기대값을 고쳤다.
- 사람이 직접 플레이하는 확인과 프레임 측정은 하지 않았다.
