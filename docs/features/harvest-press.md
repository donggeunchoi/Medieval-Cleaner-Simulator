의뢰 34번(첫 포도주는 장화 속에)의 현장인 수확제 포도 압착장의 건물, 지하 저장고, 마당과 포도밭, 언덕 풍경의 맵, 오염과 쓰레기의 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [수도원 양봉장](monastery-apiary.md) · [나무통 공방](river-cooperage.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Exterior.png>) · [조감도](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Bird.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Entry.png>) · [압착실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Hall.png>) · [압착기](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Press.png>) · [촌장님의 장화](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Boots.png>) · [배수로](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Drain.png>) · [시음방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Tasting.png>) · [저장고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Cellar.png>) · [식탁과 덩굴 시렁](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Pergola.png>) · [포도밭](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Vineyard.png>) · [문밖](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HarvestPress-Gate.png>)

## 현장

수확제 날 늦은 오후다. 촌장이 마개를 직접 뽑아 첫 즙을 장화로 받은 뒤라, 첫 술통 앞에 포도주가 찬 장화 한 켤레와 뽑힌 마개가 남아 있다. 압착실의 배수로는 압착기, 포도 밟는 통, 첫 술통 앞에서 모여 정문을 지나 마당의 하수구까지 이어진다.

정문 앞마당의 수확제 아치 아래에서 시작한다.

| 구역 | 크기(m) | 주요 사물 |
|---|---|---|
| 마당 | 24×12 | 수확제 아치, 포도 수레, 우물, 덩굴 시렁 아래 식탁, 사과나무 |
| 포도밭 | 11×12 | 포도 덩굴 12그루, 네 이랑 |
| 압착실 | 14×12 | 압착기, 포도 밟는 통, 발효통 2, 첫 술통과 장화, 양조 작업대, 도구걸이 |
| 시음방 | 6.6×6.5 | 시음 탁자, 벽난로, 그릇장, 술단지 선반, 장부 책상 |
| 지하 저장고 | 11.8×9 | 대형 술통 2, 작은 통 선반 4, 술단지 선반, 탁자 |

- 압착실은 지붕 들보가 드러나며 용마루 높이는 9.4m다. 시음방 천장은 3.35m, 저장고의 둥근 천장은 가장 높은 곳이 3.2m다.
- 저장고 바닥은 -2.6m다. 계단은 폭 2m에 높이 0.2m, 깊이 0.3m인 단이 13개다.
- 배수로는 폭 0.4m, 깊이 0.1m다. 바닥 충돌체를 나눠 실제로 패여 있어 걸어서 건널 수 있다.
- 시음방은 압착실과 마당 두 쪽으로 문이 있다. 마당의 담과 나무 문 밖으로는 나갈 수 없다.

## 치울 것

`HarvestPressField` 프리팹에 배치한다. 맵 프리팹에는 오염이 없다. 오염 75곳과 줍는 쓰레기 20개다.

| 의뢰서 목표 | 수 | 도구 | 자리 |
|---|---:|---|---|
| 1 압착판의 포도 껍질 긁어 내기 | 6 | 작은 솔 | 압착기 아래판. 높이 0.52m라 서서 긁는다 |
| 2 솔로 배수로의 포도씨 털기 | 12 | 작은 솔 | 배수로 바닥. 안쪽 10곳과 문밖 2곳 |
| 3 문밖까지 이어진 발자국 씻기 | 10 | 대걸레 | 장화 앞에서 정문을 지나 아치까지 |

| 도구 | 수 | 그 밖의 오염 |
|---|---:|---|
| 빗자루 | 25 | 포도 잎 7, 먼지 7, 거미줄 3, 음식 부스러기 3, 짚 2, 대팻밥 2, 재 1 |
| 대걸레 | 10 | 엎지른 포도주 5, 흙발 3, 우물물 2 |
| 작은 솔 | 5 | 촛농 3, 저장고 이끼 2 |
| 작은 천 | 7 | 탁자의 술잔 자국 |
| 맨손 | 20 | 포도 줄기 10, 깨진 술단지 10. 10개마다 보따리 하나 |

- 포도 껍질과 포도씨 각 2종, 자줏빛 맨발 자국, 포도 줄기는 새로 만들었다. 촌장이 장화를 벗어 즙을 받았으므로 발자국은 맨발이다. 색은 모델의 정점 색이 정한다.
- 오염 종류는 기존 것을 쓴다. 포도 껍질은 PlateRust, 포도씨는 GaugeMoss, 발자국은 DyeSpill이다. 모두 색을 모델이 정하는 종류이며 공통 코드와 `EResidue`는 바꾸지 않았다.
- 술잔 자국이 있는 탁자 세 개는 충돌체를 윗면 높이로 낮췄다. 모델 전체를 감싸면 윗면을 조준할 수 없다.
- 실내에서 검게 보이는 기존 재질은 원본을 두고, 등불을 받는 `_Lamplit` 사본을 이 현장에서만 쓴다.
- 선택 목표인 포도 덩굴 묶기는 넣지 않았다. 자리는 맵 프리팹의 `Cleaning spots` 아래에 있다.
- 의뢰 34번은 `QuestLetters.csv`에 없어 의뢰서 화면을 띄우지 않는다. 테스트 씬의 현장 이름은 씬에 직접 적었다.
- 지도는 플레이어가 있는 층만 보여 준다. 저장고에 내려가면 저장고 도면으로 바뀐다.

## 에셋

| 파일 | 용도 |
|---|---|
| `Prefabs/Art/House/HarvestPress/HarvestPress` | 건물, 가구, 조명, 충돌체, 마당, 포도밭, 언덕, 덩굴 자리 |
| `Prefabs/Quest/HarvestPressField` | 맵, 햇빛, 치울 것, 입장 위치 |
| `Prefabs/Art/34` | 포도 껍질 2종, 포도씨 2종, 자줏빛 발자국, 포도 줄기 |
| `Scenes/TestScenes/HarvestPress_Test` | 현장 프리팹, 플레이어, 빗자루, 진행 화면과 두 층의 도면이 있는 독립 씬. 빌드 목록에 넣지 않았다 |
| `Art/House/HarvestPress` | 모델, 재질, 텍스처 |

VARCO 3D 모델 12종에 이미지 240포인트, 3D 2,400포인트를 썼다.

| 모델 | 용도 | 크기(폭×높이×깊이 m) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| GrapePress | 대형 포도 압착기 | 4.01×4.00×4.04 | 45,000 | 4096 | `447cfb23-5967-4363-b060-79173a3d2445` |
| TreadingVat | 포도 밟는 통 | 2.90×1.26×2.62 | 30,000 | 2048 | `bc57ded7-2393-431c-8865-f96a14de348b` |
| MayorBoots | 촌장님의 장화 | 0.54×0.56×0.46 | 14,000 | 2048 | `f9088980-7c71-465d-bc5c-99e625bd1832` |
| GrapeVine | 포도 덩굴 지주 | 2.35×1.99×1.10 | 23,994 | 2048 | `ae6b6344-3066-4a7f-830d-4be359c43bcf` |
| HarvestWagon | 포도 수레 | 1.95×1.96×3.60 | 32,000 | 2048 | `fbce7f7a-51f3-4ac9-9418-afa69fe35995` |
| GrapeBaskets | 포도 바구니 | 1.35×0.72×1.36 | 22,000 | 2048 | `8d86e6c3-3eef-49a0-b86c-cef8537905e5` |
| FirstCask | 첫 술통 | 1.65×1.75×1.53 | 26,000 | 2048 | `93826e7b-bc3c-4076-ab36-2d19a876cb36` |
| FermentingVat | 발효통 | 2.30×3.30×2.95 | 26,000 | 2048 | `9ad0399b-101c-4047-bea4-c8b8b63d6bef` |
| WineJugShelf | 술단지 선반 | 2.20×2.06×0.68 | 35,000 | 2048 | `ae82058a-b797-41ef-8633-a21fec6c9ad3` |
| HarvestTable | 수확제 식탁 | 3.40×1.27×1.14 | 35,000 | 2048 | `d09c5b00-f8f5-47d1-b5d1-c7d3978e44f9` |
| VintnerBench | 양조 작업대 | 1.70×1.35×1.02 | 30,000 | 2048 | `5a07c1df-e890-4df0-acbd-ec1b80124dbe` |
| HarvestArch | 수확제 아치 | 3.70×3.60×0.77 | 31,998 | 2048 | `52bc7383-5aa4-4292-8321-06fe318c6f99` |

- 담 너머의 가까운 포도나무는 삼각형을 6,238개로 줄인 GrapeVineFar를 쓴다. 더 먼 이랑은 언덕 모델에 들어 있다.
- 벽, 바닥, 배수로, 지붕과 트러스, 저장고, 담, 덩굴 시렁, 언덕과 작은 소품은 Blender 5.2 스크립트로 제작했다.
- 재질은 [종탑](bell-tower.md), [왕궁 대광장](royal-plaza.md), [기사 훈련장](knight-training-yard.md)의 것을, 하늘은 [항구 생선 가판대](herring-quay.md)의 GoldenHour를 함께 쓴다. 나머지 가구와 마을 건물, 사과나무는 기존 맵의 모델이다.
- 종탑의 Abbey 재질은 여러 무늬를 모은 그림이라 돌벽에 쓰지 않는다.
- 원본 GLB는 용량이 커서 저장소에 넣지 않았다. 위 작업 ID로 다시 받는다.

## 검증 방법

1. `Scenes/TestScenes/HarvestPress_Test`에서 Play한다. 수확제 아치 앞에서 압착장을 보고 시작한다.
2. 정문으로 들어가 배수로를 건너며 압착기, 포도 밟는 통, 첫 술통과 장화를 둘러본다.
3. 동쪽 문으로 시음방에 들어가 마당 쪽 문으로 나온다.
4. 압착실 북동쪽 문에서 계단을 내려가 저장고를 한 바퀴 돌고 올라온다. 걸리거나 떨어지지 않는다.
5. 포도밭 이랑 사이를 걷고, 담과 나무 문을 향해 걷는다. 밖으로 나가지 않는다.
6. 압착판의 껍질과 배수로의 씨는 작은 솔, 발자국은 대걸레로 치운다. 다른 도구로는 지워지지 않는다. 배수로에서는 앉고 압착판에서는 서서 닦는다.
7. 포도 줄기와 깨진 술단지를 맨손으로 줍는다. 보자기에 담기고 남은 오염 수가 줄어든다.

EditMode의 HarvestPressTests는 재질과 메시 누락, 구역마다 남은 바닥 넓이, 오염과 쓰레기마다 걸어간 자리에서 가리지 않고 조준되는지, 오염끼리 겹치거나 가구에 묻히지 않는지, 오염 75곳이 맞는 도구로만 지워지는지, 쓰레기 20개가 보따리 2개가 되는지, 작은 솔이 바닥에서만 앉는지, 가구의 겹침과 뜸, 플레이어 몸으로 마당에서 저장고까지 돈 결과, 벽과 담으로 밀었을 때의 이탈을 검사한다.

## 작업 기록

### 2026-12-29

- 기존 씬과 프리팹, 공통 코드는 바꾸지 않았다. 게시판, Main, 작업 사이클에는 당시 연결하지 않았다.
- Unity 6000.4.0f1 배치 모드에서 HarvestPressTests 4건 통과. 첫 검사에서 작업대와 바구니, 벽난로와 천장, 술통과 벽이 겹친 곳을 찾아 고쳤고, 길을 막던 포도 바구니를 옮겼다.
- 오염 75곳과 쓰레기 20개를 넣었다. 압착판의 충돌체가 실제 판보다 0.19m 높던 것을 판과 테두리로 나눴고, 탁자에 가려 닦을 수 없던 술잔 자국을 고쳤다. HarvestPressTests 11건과 FieldMixTests의 이 현장 검사가 통과했다.
- 개발자가 확인용 빌드를 직접 플레이하고 확인을 마쳤다. 그 뒤 최신 main에 맞췄고 이 현장은 바뀌지 않았다. HarvestPressTests 11건과 FieldMixTests 22건이 다시 통과했다. 프레임 측정은 하지 않았다.
- 2026-12-29 게시판, Main, 작업 사이클에 연결했다. [현장 연결](work-cycle.md#3성-다섯-곳과-4성-두-곳-연결)
