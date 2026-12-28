의뢰 07번(피로 물든 결투장)의 현장인 중세 기사 훈련장의 지형, 건물, 가구, 오염 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [쓰레기 보자기](litter-bag.md) · [화면](ui.md) · [환경](environment.md)

[전경](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Bird.png>) · [성문](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Gate.png>) · [결투장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Arena.png>) · [관람석](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Stand.png>) · [활터](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Targets.png>) · [수련장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Dummies.png>) · [마상창 연습로](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Tilt.png>) · [의원 천막](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Tents.png>) · [무기고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Armory.png>) · [기사 대기실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Barracks.png>) · [체리즙 방패](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Cherry.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/KnightYard-Plan.png>)

## 현장

무기 관리인 롤프가 결투로 붉어진 훈련장을 맡긴 맑은 오후다. 성벽으로 둘러싼 마당의 남쪽 성문 안에서 시작한다. 북쪽 성벽 너머로 본성이 보인다.

할 일이 많고 청소한 보람이 느껴지도록 크게 만들어 달라는 요청에 따라 폭 72m, 깊이 56m(4,032㎡)로 넓혔다. 세 층을 합쳐 585㎡인 성벽 망루의 약 7배다. 오염 80곳과 부러진 목검 20개를 치운다.

| 구역 | 오염 | 종류 | 주요 사물 |
|---|---:|---|---|
| 모래 결투장 | 6 | 핏자국, 체리즙, 발자국, 짚 | 울타리, 관람석, 목검 걸이, 체리즙 주머니가 숨은 방패 |
| 관람석 앞과 양쪽 길 | 7 | 엎지른 포도주, 파이, 낙엽, 진흙 | 관람석, 화로 2, 무기 수레 |
| 성문과 중앙 길 | 5 | 진흙, 발굽 자국, 낙엽, 짚 | 성문, 기사 석상 2, 깃대 |
| 서쪽 활터 | 7 | 짚, 진흙, 낙엽, 재, 술, 이끼 | 과녁 4, 건초 더미 4, 지붕 사대 |
| 동쪽 수련장 | 5 | 짚, 재, 진흙, 코피, 낙엽 | 허수아비 6, 목마 2, 목검 걸이 |
| 남동쪽 마상창 연습로 | 5 | 발굽 자국, 말똥, 진흙, 짚, 물웅덩이 | 칸막이, 회전 표적 2, 창 걸이 3 |
| 남서쪽 의원 천막 | 5 | 선혈, 마른 피, 엎지른 물, 진흙 | 천막 2, 의원 침대 2 |
| 우물가 | 4 | 물, 이끼, 진흙, 낙엽 | 지붕 우물, 술통, 장작 |
| 무기고 | 18 | 녹, 기름, 그을음, 먼지, 촛농, 피, 거미줄, 유리 그을음, 방패 얼룩 | 무기·방패·창·목검 걸이, 정비대, 숫돌, 갑옷걸이 4 |
| 기사 대기실 | 18 | 포도주, 죽, 먼지, 진흙, 촛농, 짚, 재, 거미줄, 유리 그을음, 방패 얼룩 | 2단 침대 3, 난로, 식탁, 우승컵 진열장, 당직 책상 |

도구별로는 빗자루 25곳, 대걸레 23곳, 작은 솔 15곳, 작은 천 9곳에 창유리 8곳이다. 오염과 목검은 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 원래 의뢰서의 할 일은 모래 5곳, 방패 4개, 목검 2개였다. 넓은 현장에 맞춰 활터, 수련장, 무기고, 기사 대기실 청소를 더하고 방패를 5개, 목검을 20개로 늘렸다. 이야기와 후일담, 보상 은화 35닢은 그대로다.
- 목검은 열 개가 한 보따리로 묶인다. 현장에 수레가 없으므로 첫 보따리는 바닥에 내려놓고 나머지를 줍는다.
- 선택 목표인 체리즙 주머니는 결투장 남동쪽 받침대에 뒤집어 놓은 방패 안쪽에 있다. 눈으로 찾는 소품이며, 찾아도 사례금 10닢은 지급되지 않는다. 선택 보상을 처리하는 기능이 아직 없다.
- 모래를 갈아 넣는 동작은 없다. 모래 위의 핏자국은 대걸레와 작은 솔로 지운다.
- 흙바닥과 비슷해 잘 보이지 않는 마른 먼지는 실내에만 두었다.
- `FieldAtmosphere`로 오후 하늘과 햇빛, 먼 안개를 켠다.

## 넓은 현장을 위한 공통 수정

- DirtSurface.cs는 오염 종류와 모양 번호가 같으면 한 번 계산한 그림을 나눠 쓴다. 299곳이 57가지 그림을 쓴다. 닦은 자국은 전처럼 오염마다 따로 남는다.
- MapDebrisView.cs는 도면 배율이 1m에 6px보다 작으면 오염 한 곳을 한 칸으로 그린다. 8×8칸으로 나누면 UI 메시의 정점 한도 65,000개를 넘을 수 있다. 다른 현장의 도면은 배율이 커서 표시가 달라지지 않는다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/KnightYard/KnightYard | 지형, 성벽, 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/KnightYard/BrokenSwordHilt, BrokenSwordBlade | 줍는 부러진 목검 |
| Prefabs/Quest/KnightYardField | 훈련장에 오염, 목검, 본성 풍경, 햇빛, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/KnightYard에, 원본 GLB와 KnightYard.blend는 Art/House/Source~에 있다. 숫돌 원본은 대장간 모델과 이름이 겹치지 않게 KnightYard-GrindWheel.glb로 저장했다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| GrandStand | 관람석 | 11.0×8.1×5.4m | 45,000 | 4096 | `2d787434-1d34-4091-bf88-01b61c0041dd` |
| TrainingDummy | 수련용 허수아비 | 2.0×2.0×1.3m | 16,000 | 2048 | `ace4db7e-d690-4955-a108-cec7be2a36d4` |
| Quintain | 마상창 회전 표적 | 2.1×2.7×2.9m | 18,000 | 2048 | `08343b82-4ba5-4307-a539-e891bbd99f1d` |
| ArcheryTarget | 활 과녁 | 1.3×1.9×1.1m | 16,000 | 2048 | `b29af7d7-eb01-4058-b9e8-a96782ad029d` |
| PracticeSwordRack | 목검 걸이 | 2.2×1.3×0.7m | 22,000 | 2048 | `7c9d1377-0bad-4b70-b156-1af85f3b9e0c` |
| ShieldRack | 문장 방패 걸이 | 2.8×1.5×0.5m | 23,999 | 2048 | `e5e9cbe6-35e6-4086-bd0d-5b7ddfcc67e8` |
| GrindWheel | 발판 숫돌 | 1.9×1.1×0.9m | 25,000 | 2048 | `633797e9-d172-4915-b029-1443d5d9d98e` |
| ArmorerBench | 갑옷 정비대 | 2.3×1.7×1.2m | 28,000 | 2048 | `e50ce600-4f8e-42b5-a8fd-0b72f209690b` |
| KnightTent | 줄무늬 천막 | 6.8×5.4×6.6m | 32,000 | 4096 | `62da109a-14a4-48a2-abdb-5b1912ab81b0` |
| StoneWell | 지붕 우물 | 2.7×3.1×2.2m | 30,000 | 2048 | `5683ac84-af4a-4b1f-ac76-ba992899542a` |
| VaultingHorse | 승마 연습용 목마 | 1.8×1.8×1.0m | 21,999 | 2048 | `427c529a-5e35-44d3-be54-e86bb5d7806b` |
| LanceRack | 마상창 걸이 | 2.1×3.0×0.7m | 17,999 | 2048 | `f3902d78-b2cd-4df6-8545-f2dbb694740f` |
| HayBales | 건초 더미 | 2.9×2.1×1.7m | 22,000 | 2048 | `9d8a60a1-0d06-4bf9-ab28-e80e044a73dc` |
| WeaponCart | 무기 수레 | 2.4×2.7×2.4m | 26,000 | 2048 | `24cbcb0c-390a-40d8-be7e-1f103ca9e489` |
| KnightStatue | 기사 석상 | 1.3×3.6×1.3m | 23,999 | 2048 | `0f232b6f-3b29-41dd-9eaf-b7bd152e4b0d` |
| HealerCot | 의원 침대와 약 탁자 | 2.3×1.4×2.3m | 26,000 | 2048 | `134ff5ba-6d1e-4702-900a-401aef229f9a` |
| TrophyCabinet | 우승컵 진열장 | 2.6×2.6×0.8m | 30,000 | 2048 | `0bfb7021-35ab-4f47-bc62-289941fce0d6` |

- 생성 모델은 Blender에서 비틀림과 방향, 크기를 맞추고 삼각형 수를 줄였다.
- 땅, 성벽, 탑, 성문, 울타리, 두 건물, 사대, 칸막이, 문장 방패, 목검, 본성과 숲은 치수를 맞춰야 해서 Blender 스크립트로 제작했다.
- 침대, 갑옷걸이, 무기 걸이, 난로, 식탁, 화로, 술통, 선반, 장작 등은 [성벽 망루](wall-watchtower.md)의 모델을, 돌과 나무 재질은 [종탑](bell-tower.md)의 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/KnightYard_Test`에서 Play한다. 성문 안에서 시작하고 ‘남은 오염 100 / 100’와 훈련장 도면이 표시된다.
2. 길을 따라 결투장으로 들어가 핏자국을 닦는다. 우클릭을 유지해 도구를 고르고 좌클릭을 유지한다. 닦은 곳은 지도에서 사라진다.
3. 훈련장 곳곳에서 부러진 목검 20개를 맨손으로 줍는다. 열 개가 모이면 보따리로 묶인다.
4. 결투장 남동쪽 구석의 뒤집힌 방패를 본다. 끈 사이에 터진 체리즙 주머니가 있다.
5. 북서쪽 무기고와 북동쪽 기사 대기실에 들어가 벽의 방패 5개와 창유리를 닦는다.

Test Runner의 EditMode에서 KnightYardTests를 실행하면 배치, 도달 가능 여부, 도구별 제거, 목검 줍기, 진행률을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- KnightYardTests는 성문에서 걸어서 오염 299곳과 목검 10개 모두에 조준이 닿는지, 성벽 밖으로 나갈 수 없는지 검사한다.
- 첫 검사에서 창유리 8곳과 방패 핏자국 5곳에 조준이 닿지 않았다. 유리의 판정 상자를 벽 충돌체보다 방 쪽으로 옮기고 방패의 충돌체를 없앴다. [해결 기록](../troubleshooting/dirt-behind-collider.md)
- 배치 모드 에디터에서 그림을 처음부터 계산하는 조건으로 현장 사본 생성에 1.46초, 지도 한 번 그리기에 0.76ms가 걸렸다.
- EditMode 전체 282건을 네 묶음으로 나눠 배치 모드로 실행했다. 278건 통과, 2건 실패, 2건 건너뜀. 실패는 의뢰 수와 경험치 합계의 옛 기대값이었다. EconomyManagersTests의 기대값을 고치고 관련 테스트를 다시 실행해 모두 통과했다.
- 건너뛴 2건은 ShopkeeperTalkTests와 ToolShopTests의 키 입력 검사로, 게임 화면 포커스가 필요하다. 이번에는 창 모드로 실행하지 않았다.
- Main과 WorkCycle_Test의 게시판과 작업 사이클에 연결했다. 은화 35닢을 받는다. [연결 기록](work-cycle.md#07번-기사-훈련장과-40번-양봉장-연결)
- 구역별 화면과 평면, Play 중의 로딩 화면과 HUD를 캡처해 확인했다. 개발자가 KnightYard_Test 확인을 마쳤다고 응답했다. 클리어까지 걸리는 시간과 화면 프레임은 수치로 재지 않았다.
- 2026-12-28 돌길이 만나는 곳에서 겹친 돌판을 잘라 바닥이 자글거리던 문제를 고쳤다. [해결 기록](../troubleshooting/paving-slab-flicker.md)
