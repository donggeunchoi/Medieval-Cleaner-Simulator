의뢰 35번(까마귀가 보관한 편지)의 현장인 북쪽 봉화탑 전령실의 탑, 마당, 산 풍경의 맵, 오염과 쓰레기의 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [성벽 망루](wall-watchtower.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Exterior.png>) · [조감도](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Bird.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Entry.png>) · [1층](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Ground.png>) · [전령실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Room.png>) · [까마귀](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Raven.png>) · [벽장 뒤](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Nook.png>) · [책상](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Desk.png>) · [회랑](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Gallery.png>) · [봉화대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Deck.png>) · [서쪽 요새](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Fortress.png>) · [골짜기](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BeaconMessenger-Valley.png>)

## 현장

맑은 날 오전, 북쪽 산기슭의 봉화탑이다. 서쪽 요새에서 온 답장이 사라진 까닭은 전령실 들보의 까마귀다. 북쪽 벽의 작은 구멍으로 드나들며 들보 위에 둥지를 틀었고, 세드릭의 붉은 봉인을 물고 있다. 둥지 바로 아래에 벽장이 있어 편지통이 벽장 뒤로 떨어졌다.

마당 남쪽 문 앞에서 탑을 보고 시작한다. 탑 안쪽은 층마다 14×12m다.

| 구역 | 바닥 높이 | 크기(m) | 주요 사물 |
|---|---:|---|---|
| 마당 | 0 | 32×14 | 말을 매는 헛간, 우물, 길 표지, 짐수레, 봉화용 목재 |
| 1층 | 0 | 14×12 | 안장걸이 2, 벽난로, 식탁, 무기걸이, 근무표 |
| 전령실 | 4.4 | 14×12 | 세드릭의 책상, 편지 선반장, 지도 탁자, 전서구 새장, 침대, 벽장과 장부 책장 |
| 벽장 뒤 | 4.4 | 3.3×1.5 | 가죽 편지통 |
| 회랑 | 4.4 | 9.4×2 | 담쟁이가 가린 전령실 창 |
| 봉화대 | 9.6 | 14×12 | 봉화대, 신호 나팔, 경종, 신호 깃발 |

- 계단은 폭 1.8m에 높이 0.2m, 깊이 0.3m다. 1층에서 전령실까지 22단, 봉화대까지 26단이다.
- 전령실 천장은 4.75m, 까마귀가 앉은 들보는 3.15m 높이다.
- 봉화대에서 서쪽 요새와 북동쪽 봉화탑, 남쪽 골짜기 마을이 보인다. 모두 갈 수 없는 배경이다.
- 봉화대의 벽돌담과 마당의 담, 나무 문 밖으로는 나갈 수 없다.

## 치울 것

`BeaconMessengerField` 프리팹에 배치한다. 맵 프리팹에는 오염이 없다. 오염 73곳과 줍는 쓰레기 20개다.

| 의뢰서 목표 | 수 | 도구 | 자리 |
|---|---:|---|---|
| 1 들보 아래 잔가지 모으기 | 12 | 맨손 | 전령실 둥지 아래 10곳, 봉화대의 빈 둥지 아래 2곳 |
| 2 벽장 뒤 깃털 쓸기 | 8 | 빗자루 | 벽장과 북쪽 벽 사이 6곳, 벽장 앞 2곳 |
| 3 편지통의 진흙을 닦아 책상에 놓기 | 2 | 작은 천 | 편지통의 양쪽 끝. 닦은 뒤 맨손으로 들어 세드릭의 책상에 놓는다 |

| 도구 | 수 | 그 밖의 오염 |
|---|---:|---|
| 빗자루 | 34 | 나뭇잎 10, 먼지 9, 짚 4, 재 4, 거미줄 4, 빵 부스러기 2, 비둘기 모이 1 |
| 대걸레 | 15 | 전령의 흙발 11, 빗물 3, 우물물 1 |
| 작은 솔 | 11 | 새 배설물 6, 촛농 3, 봉화대 이끼 2 |
| 작은 천 | 3 | 식탁의 술잔 자국 |
| 맨손 | 8 | 세드릭이 답장을 쓰다 구겨 버린 편지 |

- 쓰레기는 잔가지 12, 구겨진 편지 8로 20개다. 10개마다 보따리 하나가 된다.
- 편지통은 들어 옮기는 물건(HandItem의 Crate)이다. 책상에 놓는 동작은 되지만, 공통 진행률에는 놓았는지 세는 항목이 없어 진흙 2곳만 목표에 들어간다.
- 깃털 2종, 새 배설물 2종, 편지통 진흙 2종, 잔가지 2종, 구겨진 편지는 새로 만들었다. 종류는 기존 것(깃털 ThreadScraps, 배설물 PlateRust, 진흙 RobeMud)을 쓰며 공통 코드와 `EResidue`는 바꾸지 않았다. RobeMud는 공통 색이 곱해지므로 진흙 모델의 정점 색은 흰색에 가깝다.
- 식탁은 충돌체를 윗면 높이로 낮췄다. 모델 전체를 감싸면 술잔 자국을 조준할 수 없다.
- 실내에서 검게 보이는 기존 재질은 원본을 두고, 등불을 받는 `_Lamplit` 사본을 이 현장에서만 쓴다.
- 선택 목표인 담쟁이 다듬기는 넣지 않았다. 자리는 맵 프리팹의 `Cleaning spots` 아래에 있다.
- 의뢰 35번은 `QuestLetters.csv`에 없어 의뢰서 화면을 띄우지 않는다. 테스트 씬의 현장 이름은 씬에 직접 적었다.
- 지도는 플레이어가 있는 층만 보여 준다. 1층과 마당, 전령실과 회랑, 봉화대의 세 장이다.

## 에셋

| 파일 | 용도 |
|---|---|
| `Prefabs/Art/House/BeaconMessenger/BeaconMessenger` | 탑, 가구, 조명, 충돌체, 마당, 산, 담쟁이 자리 |
| `Prefabs/Quest/BeaconMessengerField` | 맵, 햇빛, 치울 것, 편지통, 입장 위치 |
| `Prefabs/Art/35` | 깃털, 새 배설물, 편지통과 진흙, 잔가지, 구겨진 편지 |
| `Scenes/TestScenes/BeaconMessenger_Test` | 현장 프리팹, 플레이어, 빗자루, 진행 화면과 세 층의 도면이 있는 독립 씬. 빌드 목록에 넣지 않았다 |
| `Art/House/BeaconMessenger` | 모델, 재질, 텍스처 |

VARCO 3D 모델 12종에 이미지 240포인트, 3D 2,400포인트를 썼다.

| 모델 | 용도 | 크기(폭×높이×깊이 m) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| Raven | 붉은 봉인을 문 까마귀 | 0.67×0.62×0.82 | 33,862 | 2048 | `aa3ef0af-7908-498c-bd2c-107803f3b353` |
| CourierDesk | 전령의 책상 | 1.55×1.56×1.20 | 25,000 | 2048 | `8b3a2c81-f573-4777-bb30-6994a4c30c18` |
| LetterCabinet | 편지 선반장 | 1.84×2.50×0.51 | 40,000 | 4096 | `356abdb1-cefe-4682-b58f-461dcb11b76d` |
| CourierWardrobe | 전령의 벽장 | 1.44×2.40×0.72 | 28,240 | 2048 | `447b5d32-b11d-43f5-a9eb-10c9ed9d2bff` |
| LetterTube | 가죽 편지통 | 0.52×0.18×0.24 | 10,000 | 2048 | `4b4c427a-ac3f-4d32-b438-70b7464a7053` |
| GreatBeacon | 봉화대 | 2.23×2.60×2.23 | 40,000 | 2048 | `71e6c0bd-f91c-450f-9c1b-7422693f1aa8` |
| SignalHorn | 신호 나팔 | 2.30×1.65×0.77 | 24,000 | 2048 | `bf7695af-fcf1-4f88-8f09-84fdd53ea515` |
| RouteMapTable | 지도 탁자 | 1.85×1.08×1.85 | 26,000 | 4096 | `00020c54-0057-4c1b-b19d-f6340e442439` |
| SaddleStand | 안장걸이 | 1.45×1.29×0.84 | 28,000 | 2048 | `024afc53-817c-492f-96bc-31eeb5140d77` |
| PigeonLoft | 전서구 새장 | 1.17×2.10×0.87 | 30,000 | 2048 | `471544e9-104e-45e6-b72a-5602c26241ee` |
| CourierBed | 전령의 침대 | 1.47×1.24×2.15 | 24,000 | 2048 | `301dbb58-8779-4beb-af97-b3104f0cb49a` |
| ClimbingIvy | 담쟁이 | 2.24×4.10×0.50 | 39,996 | 2048 | `f1d2778f-7125-464e-a4c8-d4be20e920b8` |

- VARCO 결과에서 둥지와 벽장 틀이 빠졌다. 까마귀만 남기고 둥지는 Blender로 새로 만들었고, 벽장은 옷과 장화를 살려 틀을 새로 짰다.
- 벽, 바닥, 천장, 계단, 회랑, 봉화대 담, 마당, 산과 요새는 Blender 5.2 스크립트로 제작했다. 먼 산은 층을 오를 때 요새와 마을이 다르게 보이도록 공통 배경 프리팹 대신 실제 모델로 두었다.
- 재질은 [종탑](bell-tower.md), [왕궁 대광장](royal-plaza.md), [기사 훈련장](knight-training-yard.md)의 것을, 하늘은 기사 훈련장의 M_AfternoonSky를 함께 쓴다. 눈 재질만 새로 만들었다. 나머지 가구와 마을 건물은 기존 맵의 모델이다.
- 원본 GLB는 용량이 커서 저장소에 넣지 않았다. 위 작업 ID로 다시 받는다.

## 검증 방법

1. `Scenes/TestScenes/BeaconMessenger_Test`에서 Play한다. 마당 문 앞에서 탑을 보고 시작한다.
2. 1층에 들어가 동쪽 벽의 계단 북쪽 끝에서 전령실로 오른다.
3. 벽장 위 들보의 까마귀를 보고, 벽장 서쪽으로 돌아 뒤편의 편지통까지 걸어간다.
4. 남쪽 문으로 회랑에 나가 창을 가린 담쟁이 앞에 선다.
5. 서쪽 벽의 계단으로 봉화대에 올라 한 바퀴 돌고 1층까지 내려온다. 걸리거나 떨어지지 않는다.
6. 난간, 봉화대 담, 마당 담을 향해 걷는다. 밖으로 나가지 않는다.
7. 벽장 뒤 편지통의 진흙을 작은 천으로 닦고, 편지통을 들어 책상에 놓는다.
8. 잔가지와 구겨진 편지는 맨손, 깃털은 빗자루로 치운다. 다른 도구로는 지워지지 않는다.

EditMode의 BeaconMessengerTests는 재질과 메시 누락, 구역마다 남은 바닥 넓이, 오염마다 가리지 않고 조준되는지, 오염끼리 겹치거나 가구에 묻히지 않는지, 오염 73곳이 맞는 도구로만 지워지는지, 쓰레기 20개가 보따리 2개가 되는지, 작은 솔이 모든 층에서 앉는지, 편지통이 책상에 놓이는지, 가구의 겹침과 뜸, 플레이어 몸으로 마당에서 봉화대까지 오르내린 결과, 벽과 난간으로 밀었을 때의 이탈을 검사한다.

## 작업 기록

### 2026-12-29

- 기존 씬과 프리팹, 공통 코드는 바꾸지 않았다. 게시판, Main, 작업 사이클에는 당시 연결하지 않았다.
- Unity 6000.4.0f1 배치 모드에서 BeaconMessengerTests 4건 통과. 첫 검사에서 건초와 칸막이가 겹치고 목재 더미가 바닥에 묻힌 것을 찾아 고쳤다.
- 오염 73곳과 쓰레기 20개를 넣었다. 봉인 때문에 바닥에서 떠 있던 편지통을 굴려 몸통이 바닥에 닿게 했고, 마루에 묻혀 보이지 않던 잔가지의 색을 밝혔다. BeaconMessengerTests 12건과 FieldMixTests의 모든 현장이 통과했다.
- 개발자가 확인용 Windows 빌드를 직접 플레이하고 확인을 마쳤다. 프레임 측정은 하지 않았다.
- 2026-12-29 게시판, Main, 작업 사이클에 연결했다. [현장 연결](work-cycle.md#3성-다섯-곳과-4성-두-곳-연결)
