청소도구를 파는 마을 도구 상점의 건물, 실내, 거리 가판대와 진열 상품 구매를 담당한다.

[기능 목차](README.md) · [경제 · StoreManager](store.md) · [버들나루 마을 배치](medieval-village.md) · [도구](tools.md)

![상점 외관](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Art/House/Previews/ToolShop-Exterior.png)

![변경 전 상점 실내](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Art/House/Previews/ToolShop-Entry.png)

## 구성

| 프리팹 | 내용 |
|---|---|
| `Prefabs/Art/House/ToolShop/ToolShop.prefab` | 돌벽과 목골조 상점 건물, 충돌체 |
| `Prefabs/Art/House/ToolShop/StreetStall.prefab` | 줄무늬 차양의 거리 가판대, 충돌체 |
| `Prefabs/Art/House/ToolShop/ToolShopInterior.prefab` | 가로 9m, 세로 7m, 높이 3.5m 실내와 판매 도구 2종, 기본 지급 대걸레, 조명, 충돌체 |

- 실내 프리팹의 `Entry`는 입장 위치, `Keeper spot`은 상점 주인 NPC가 설 자리다. 계산대 뒤에서 남쪽(손님 쪽)을 바라본다.
- 1안 일렬 배치. 계산대 왼쪽 벽감 3곳에 왼쪽부터 넓은 빗자루, 대걸레, 작은 솔을 진열한다. 중앙 탁자를 제거해 이동 공간을 확보했다. 계산대와 상점 주인의 자리는 유지했다.
- 판매 상품은 `Goods/Display <상품번호>`다. `VillageInteractionView`에서 조준하면 [ShopData.csv](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Data/Shop/ShopData.csv)의 가격과 효과를 표시하고 E로 `StoreManager.Purchase`를 호출한다. 개별 가격 간판은 제거했다.
- 대걸레는 기존 플레이어의 기본 도구다. `Goods/Display Mop`을 별도 필드 `mopDisplay`에 연결했다. 조준 시 사용법만 안내하고 구매 요청과 결제는 발생하지 않는다.

| 도구 | 가격 | 자리 |
|---|---|---|
| BR-02 넓은 빗자루 | 60은화 | 왼쪽 벽감 |
| SB-01 작은 솔 | 25은화 | 오른쪽 벽감 |
| 대걸레 | 기본 지급 | 가운데 벽감 |

## 확인 방법

`ToolShopInterior.prefab`의 `MapBackground`가 남쪽의 넓은 창과 양쪽 벽의 작은 창에 마을을 표시한다. `ToolShopInterior_Test`에서 창을 바라보고 옆걸음하면 나무 창틀과 쇠 격자 사이에서 풍경이 움직인다. [공통 배경과 창 배치](daylight-backgrounds.md#공통-배경-프리팹)

1. `ToolShopInterior_Test`에서 Play를 누른다. 의뢰 보상 100은화로 문 안쪽에서 시작한다.
2. 넓은 빗자루와 작은 솔을 각각 조준해 이름·가격·효과를 확인한다. 대걸레를 조준하면 기본 지급 표시와 사용법이 나오고 E를 눌러도 잔액은 그대로다.
3. 판매 도구를 조준하고 E를 누른다. `구매 완료`가 표시되고 은화가 줄며 보유량이 늘어난다. 은화가 모자라면 사유가 표시된다.
4. `ToolShop_Test`에서 건물과 거리 가판대의 외관을 본다.

자동 검사는 `ToolShopTests`와 `ForgeSceneTests`다.

## 작업 기록

### 2026-12-23 · 첫 제작

- VARCO 3D 플로우 `dec1a3e4-1b77-490a-824d-a952083263f1`에서 이미지 12장과 모델 12개를 만들었다. 비용은 이미지 240, 모델 2,400으로 2,640포인트다. 원본은 `Art/House/Source~`에 있다.
  - 건물, 거리 가판대, 계산대, 벽감, 상품 선반, 빗자루 통, 진열 탁자, 걸이대, 저울, 양동이 더미, 비누 상자, 담쟁이 화분
- 진열 상품 8종은 웹 시제품 `web/economy/models`의 VARCO 모델을 실제 크기로 맞추고 삼각형을 9,000~16,000개로 줄여 재사용했다.
- Blender에서 바닥, 벽, 문, 천장, 창, 등불, 깃발, 촛대, 깔개, 장부, 천 더미, 이름표, 돌길을 만들었다. 건물 텍스처의 계단과 차양에 번진 얼룩도 고쳤다.
- Main과 Village_Test의 기존 상점 블록아웃과 상품 16종은 바꾸지 않았다. 마을에 새 상점을 놓는 작업은 마을 담당자와 배치를 정한 뒤 진행한다.

### 2026-12-23 · 판매 도구 강조

- 갈색 도구가 나무 가구에 묻혀 찾기 어렵다는 의견을 반영했다. 도구 뒤에 크림색 천(들것은 청록 천)을 드리우고, 탁자 상품은 흰 천 받침대에 올렸다.
- 상품 8종에 이름·가격 간판을 달고 진열 자리의 조명을 밝게 했다. 작은 솔류와 세정제는 진열 크기를 1.5~1.7배, 가위와 잔디 도구는 1.12배로 키웠다.
- 상품처럼 보이던 탁자 위 여분 솔과 세정제, 글자 없는 이름표를 뺐다. 구매 기능과 상품 목록은 바꾸지 않았다.

![진열 탁자](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Art/House/Previews/ToolShop-Table.png)

### 검증 결과

- Unity 6000.4.0f1 EditMode 전체 197건 통과. 최신 main을 합친 상태에서 195건은 배치 모드, 게임 화면 포커스가 필요한 E키 구매와 상점 NPC 대화 2건은 창 모드로 실행했다.
- `ToolShopTests`는 상품 8종 앞에 설 자리가 있고 조준한 상품이 맞는지, 간판의 이름과 가격이 상품 목록과 같은지, 갈퀴 구매 시 30금화가 줄고 금화가 부족하면 거부되는지, 갈퀴를 조준하고 E를 입력하면 구매되는지, 문에서 계산대 뒤 NPC 자리까지 걸어갈 수 있는지 확인한다. 이 검사로 양동이 더미가 계산대 옆 길을 좁히는 문제를 찾아 옮겼다.
- E키 구매는 시험용 가상 키보드로 확인했다. 사람이 마우스와 키보드로 플레이한 확인은 하지 않았다.
- 상품이 흰색으로 나온 문제는 [해결 기록](../troubleshooting/webp-texture-white.md)에 남겼다.

### PR #45·#46 통합

PR #46 HUD 표시 제어와 함께 사용할 수 있도록 ToolShopInterior_Test의 기존 HUD에 CanvasGroup을 연결했다. [참조 보완 기록](../troubleshooting/tool-shop-hud-references.md)을 참고한다.

검증: Unity 6000.4.0f1에서 배치 164건과 창 모드 3건, 총 167건 통과. 로비→튜토리얼→Main 상인·상품 조준→필경소의 실제 카메라 로딩, 100→90→0% 오염 표시와 은화 18·경험치 10 지급을 자동 검사했다. E키 입력은 가상 입력으로 검사했으며 사람이 직접 플레이한 확인은 아니다.

## 집에서 방문

Main의 집 현관문 옆 상점 간판에서 상점 내부로 순간이동한다.

1. Main에서 Play하고 첫 아침 바닥 청소를 마친다.
2. 현관문 왼쪽의 `도구 상점` 간판을 조준하고 E를 누른다. 화면이 어두워졌다가 상점 문 안쪽에서 밝아지고 장소 이름이 `도구 상점`으로 바뀐다.
3. 빗자루와 작은 솔은 조준 후 E로 구매한다. 대걸레는 사용법만 확인한다.
4. 상점 문을 조준하고 E를 누르면 집의 간판 앞으로 돌아온다.

- `Features/Environment/HomeEntrance.cs`가 집·마을·상점(`Core/Enums/EPlace.cs`) 이동을 맡는다. 의뢰를 맡지 않은 동안에만 이동한다.
- Main의 `Tool shop interior`에 실내 프리팹을 두고 상점 안에 있을 때만 켠다. 간판은 `Home board and door/Shop sign`이다.
- 실내 판매 2종은 VillageInteractionView의 products에서 마을 상점 16종 뒤에 연결했다. 마을 상점은 바꾸지 않았다.
- `Keeper spot`에 [상인](shop-npc.md)을 배치했다. 계산대 앞에서 조준하고 E를 누르면 [상점 화면](license.md)이 열린다. 상인을 조준하는 동안에는 상품이 구매되지 않는다.

5안 변경 전 검증 기록. 2026-12-24 Unity 6000.4.0f1 배치 모드. WorkCycleTests의 HomeBoardRunsEachLetterAndReturnsHome이 간판과 상점 문 왕복 2회, 상품 8종과 계산대 너머 상인 조준, 복귀 후 의뢰 수락을 확인한다. ShopVisitTests는 창 모드에서 가상 키보드의 E 입력으로 간판 이동, 상인 대화, 상점 문 복귀를 확인한다. 배치 모드에서는 건너뛴다.

## 이전 5안 검증 기록

ToolShopInterior.prefab과 Main, ToolShopInterior_Test에 삼각 배치를 적용했다. 기존 상품 8개 중 판매용 2개를 남겼다. 진열용 대걸레는 Player.prefab의 MopGrip 모델을 복제해 오른쪽 벽감에 배치했다. 계산대 뒤 물품 선반, 여분 상품, 통, 가격 간판은 실내 인스턴스에서 제거했다. 마을 상점 16종, 원본 모델, 상점 CSV와 기본 도구 사용 규칙은 유지했다.

Unity 6000.4.0f1 창 모드에서 FirstMorningTests 4건, ToolShopTests 4건, ShopVisitTests 1건, WorkCycleTests.HomeBoardRunsEachLetterAndReturnsHome 1건 통과. 별도 캡처 검사 1건도 통과했다. 테스트 잔액 100금화에서 빗자루와 작은 솔 구매 후 15금화, 대걸레 조준 중 가상 E 입력 시 잔액 유지 확인. Main의 상점 왕복 2회, 상인 대화, 집 게시판 재수락 확인. [입장 직후 진열대 가림 해결 기록](../troubleshooting/shop-entry-focus.md)

5안 후속 검증. VillageInteractionView.cs에서 빗자루 조준 기준을 #57의 0.88로 복구했다. 실내 작은 솔과 대걸레는 0.96 유지. Unity 6000.4.0f1에서 하단과 손잡이 조준을 포함한 ToolShopTests 4건과 WorkCycleTests.HomeBoardRunsEachLetterAndReturnsHome 통과. ShopVisitTests 1건은 창 포커스 이탈로 판정 보류 후 단독 재실행 통과.

## 1안 적용과 검증

ToolShopInterior.prefab의 벽감 중심을 X -3.48, -2.13, -0.78m, Z 3.05m에 맞췄다. 작은 솔 받침대를 오른쪽 벽감으로 옮기고 중앙 탁자와 해당 충돌체를 제거했다. Main과 ToolShopInterior_Test는 기존 프리팹 참조를 사용한다. VillageInteractionView.cs의 조준 기준과 판매 규칙은 유지했다.

Unity 6000.4.0f1에서 FirstMorningTests 4건, ToolShopTests 4건, ShopVisitTests 1건, WorkCycleTests.HomeBoardRunsEachLetterAndReturnsHome 1건 통과. 최초 실행에서 대걸레 제목이 비었던 구매 검사와 포커스가 해제된 상점 왕복 검사는 같은 코드로 재실행해 통과했다. ToolShopTests.cs에서 세 도구의 좌표와 탁자 제거를 검사하고 별도 고정 카메라로 원본 1안과 배치를 대조했다.
