의뢰 09번(한 자리만 남겨 주세요)의 현장인 4층 항구 여관의 건물, 계단, 가구, 오염 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [창문 닦기](cleaning.md) · [작업 사이클](work-cycle.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Exterior.png>) · [식당](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Hall.png>) · [술청](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Bar.png>) · [주방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Kitchen.png>) · [눈금 의자](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Chair.png>) · [객실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-GuestRoom.png>) · [선장실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Captain.png>) · [목욕방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Bath.png>) · [선원 숙소](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Dormitory.png>) · [바다 전망 다락](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Attic.png>) · [1층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Plan1.png>) · [2층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Plan2.png>) · [3층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Plan3.png>) · [4층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarborInn-Plan4.png>)

## 현장

겨울 동안 닫았던 여관이 첫 배를 맞기 전날이다. 주인 마레가 묵은 짚을 걷고 식탁과 소금 낀 창을 닦아 달라고 한다. 1층 문 안에서 시작해 계단으로 4층까지 치운다.

층마다 안쪽 폭 20m, 깊이 16m로 네 층을 합치면 1,280㎡, [나무통 공방](river-cooperage.md)의 약 2.5배다. 층 사이 높이는 4.4m, 계단은 폭 1.9m에 높이 0.2m, 깊이 0.3m인 단이 22개다. 계단은 동쪽, 서쪽, 동쪽 벽을 번갈아 오른다.

| 층 | 공간 | 오염 | 주요 사물 |
|---|---|---:|---|
| 1층 | 식당, 술청, 접수대, 주방 | 25 | 큰 난로, 식탁 4, 눈금 의자, 카운터, 술통 거치대, 접수대, 화덕, 작업대, 식료품 선반 |
| 2층 | 객실 다섯, 복도, 휴게 공간 둘 | 16 | 침대 10, 옷장 5, 세면대 5, 궤짝, 긴 의자 |
| 3층 | 선장실, 목욕방, 세탁방, 해도실 | 20 | 네 기둥 침대, 목욕통 4, 빨랫줄, 제도 책상, 해도 |
| 4층 | 선원 숙소, 바다 전망 다락 | 19 | 이층 침대 6, 망원경, 난로, 궤짝, 술통 |

오염 80곳은 빗자루 32, 대걸레 18, 작은 솔 12, 작은 천 3, 창문 유리 15로 나뉜다. 여기에 맨손으로 줍는 호두 껍데기 20개가 네 층에 흩어져 있다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 의뢰집의 필수 할 일에 맞춰 1층에 묵은 짚 5더미, 소금 낀 바다 쪽 창 3곳, 식탁 얼룩 1곳을 두었다. 나머지는 층마다 치울 거리를 늘리려고 더한 오염이다.
- 눈금 의자는 바다 쪽 창을 보게 놓았다. 의뢰집의 선택 목표인 ‘의자를 바다 쪽으로 돌리기’는 아직 조작으로 만들지 않았다.
- 북쪽 창으로 바다와 부두, 배, 등대가, 남쪽 창으로 항구 마을이 보인다.
- 지도는 플레이어가 있는 층만 보여 준다. 방식은 [성벽 망루](wall-watchtower.md)와 같다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/HarborInn/HarborInnInterior | 네 층의 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/HarborInn/HarborInn | 여관 외관 |
| Prefabs/Quest/HarborInnField | 실내에 오염, 바다 풍경, 햇빛, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/HarborInn에, 원본 GLB는 Art/House/Source~에 있다. 이미지 18장과 3D 18종에 3,960포인트를 썼다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| HarborInnHouse | 여관 외관 | 20.0×21.8×10.7m | 89,999 | 4096 | `7cec05ed-876c-4574-81db-08a71630e537` |
| TavernBar | 술청 카운터 | 3.3×1.8×1.0m | 30,000 | 2048 | `198930a9-ded9-4c80-a874-2cf4cd2759e8` |
| GreatHearth | 식당 큰 난로 | 2.8×3.6×1.3m | 30,000 | 2048 | `050f3f0e-7ee5-435b-a96f-16d6a8a1cee2` |
| TavernTable | 식탁과 긴 걸상 | 2.4×0.9×1.9m | 20,000 | 2048 | `a65d3b12-046a-4642-b3df-d820d847ba95` |
| NotchedChair | 눈금이 새겨진 의자 | 0.7×1.5×0.8m | 19,999 | 2048 | `0f2c2326-86a7-45ab-b4c2-538147638b4a` |
| InnReception | 접수대와 열쇠 걸이 | 2.3×2.4×1.1m | 30,000 | 2048 | `dfe9251d-94e8-4e0e-ab68-86af2cca4fee` |
| CookRange | 주방 화덕 | 2.5×2.9×2.0m | 30,000 | 2048 | `b9967ae1-7918-4185-bcf1-d9bc929bb916` |
| PrepTable | 주방 작업대 | 1.5×1.4×1.0m | 25,000 | 2048 | `ab693ae8-3dcf-4168-94a6-1d852b60473f` |
| PantryShelf | 식료품 선반 | 2.0×2.4×0.6m | 30,000 | 2048 | `f7133561-4893-477b-88c4-9442965556ca` |
| KegRack | 술통 거치대 | 2.0×1.9×1.0m | 25,000 | 2048 | `6309d860-c73c-4b41-b6f9-1757cc7351e0` |
| GuestBed | 객실 침대 | 1.3×1.4×2.0m | 19,999 | 2048 | `2f2e9ca7-5b31-45e5-9624-2f69ac207cab` |
| CaptainBed | 선장 침대 | 2.5×2.7×3.1m | 29,999 | 2048 | `08561d11-a835-4d16-b6d3-3a707737d2df` |
| Wardrobe | 옷장 | 1.5×2.3×1.0m | 25,000 | 2048 | `a54aad27-d441-4c3b-a64b-7fd34bc8f75d` |
| Washstand | 세면대 | 1.1×1.6×0.7m | 20,000 | 2048 | `3afd9e55-cf62-4a1b-ae0b-04270ce2301e` |
| BathTub | 목욕통 | 1.9×0.8×2.0m | 19,999 | 2048 | `101a1ab5-e77f-4d82-95e3-61bf21e5423e` |
| BunkBed | 선원 이층 침대 | 2.4×2.0×1.7m | 25,000 | 2048 | `9d4d3f3c-6f34-4a8b-af98-3c36c15910b7` |
| Telescope | 망원경 | 0.7×1.6×1.3m | 18,000 | 2048 | `4fdc4a96-204d-438c-9b34-b8bdfd80f0bd` |
| SeaChest | 선원 궤짝 | 1.2×0.8×0.6m | 19,999 | 2048 | `6eb33765-a079-4e9e-9b06-61a0b2031f44` |

- 생성 모델은 Blender에서 비틀림과 방향, 크기를 맞추고 삼각형 수를 줄였다.
- 선장 침대는 이불에 구멍이 뚫린 채 생성돼, 이불 무늬를 이어서 메웠다. 카운터 윗면의 붉은 줄무늬는 닦이지 않는 얼룩처럼 보여 나무색으로 바꿨다.
- 벽, 바닥, 천장, 경사 지붕, 계단, 난간, 문, 커튼, 깔개, 등불, 조타륜 촛대, 빨랫줄, 식기, 짐 궤짝, 해도와 배 그림, 바다 풍경은 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.
- 작은 난로, 장작, 술통 더미, 선반, 책상, 긴 의자는 [성벽 망루](wall-watchtower.md)의 모델을, 술통 묶음, 제도 책상, 장부장은 [나무통 공방](river-cooperage.md)의 모델을 다시 쓴다. 빨래 바구니는 [목공소](village-carpentry.md), 밀가루 포대는 [물레방앗간](water-mill.md)의 모델이다.

## 검증 방법

1. `Scenes/TestScenes/HarborInnInterior_Test`에서 Play한다. 1층 문 안에서 시작하고 ‘남은 오염 100 / 100’과 1F 도면이 표시된다.
2. 동쪽 벽 계단으로 2층, 서쪽 벽 계단으로 3층, 다시 동쪽 벽 계단으로 4층에 오른다. 층마다 도면이 바뀐다. 계단 구멍의 난간을 밀어도 떨어지지 않는다.
3. 오염은 우클릭을 유지해 맞는 도구를 고르고 좌클릭을 유지해 닦는다. 얼룩진 창 15곳은 작은 천으로 닦는다.
4. `HarborInn_Test`에서 외관을 본다.

Test Runner의 EditMode에서 HarborInnTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- Main과 WorkCycle_Test의 게시판, 이동 화면, 작업 사이클과 `QuestLetters.csv`에 연결했다. 은화 32닢을 받는다. [연결 기록](work-cycle.md#09번-항구-여관과-12번-왕궁-대광장-연결)
- 선장실에서 책상과 침대 사이가 좁아 서쪽 구석의 포도주 얼룩과 거미줄에 갈 수 없던 문제를 자동 검사로 찾아, 침대와 궤짝을 동쪽으로 0.7m 옮겼다.
- HarborInnTests 7건을 모두 통과했다. 문에서 걸어서 모든 오염에 닿는지, 세 계단을 오르내릴 수 있는지, 오염과 도구가 맞는지를 포함한다.
- 실내와 외관 사진으로 네 층의 배치를 확인했다. 사람이 직접 하는 플레이와 프레임 측정은 하지 않았다.
- 여관을 뺀 기존 EditMode 검사 52개 묶음, 302건 중 300건을 통과했다. 게임 창 포커스가 필요한 2건(`PressE_ShowsGreetingThenVariedLinesAndHides`, `PressingEBuysTheToolInView`)은 배치 모드에서 건너뛰었다.
- 최신 `main`(864fa92)을 합친 뒤 여관과 공통 기능 검사 13개 묶음 158건을 다시 실행해 모두 통과했고, 건너뛰었던 2건도 창 모드에서 통과했다. 상단 표시 이름은 `main`의 변경에 맞춰 ‘청결도’로 바꿨다.
