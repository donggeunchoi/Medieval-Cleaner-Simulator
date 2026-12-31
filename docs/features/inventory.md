소모품과 귀중품을 담는 12칸 가방의 획득·판매·저장과 화면을 담당한다.

[기능 목차](README.md) · [경제 · StoreManager](store.md) · [사용자 진행 저장](user-progress.md) · [귀중품 발견과 정산](quest-valuables.md)

## 가방 팝업과 상점 UI

- 일반 가방, 상점, 판매 가방, 판매 확인창에서 이동·시점 회전·우클릭 도구 휠 입력을 차단한다. 마지막 창을 닫으면 조작이 복귀한다.
- InventoryTooltipUI는 가방 하단에 물품명을 표시한다. InventorySlotUI와 InventoryDetailUI는 선택 표시와 등급 가독성을 조정한다. InventorySellPopup은 확인창에 물품 아이콘을 표시한다.
- ShopItemCard의 구매 불가 상태 대비를 높이고 ShopScreen은 현재 탭만 갱신한다. 자격 바로가기는 대상 라이선스를 직접 선택한다.

- 가방은 1920×1080 기준 화면 가운데 1100×720 창으로 표시한다. 화면 전체의 반투명 배경이 뒤쪽 클릭을 막는다. 상점은 가방을 닫을 때까지 선택한 상품을 유지하고 입력을 받지 않는다.
- 왼쪽 4열 3행 아래에는 보관 공간 숫자와 사용 비율을 함께 표시한다. 분류와 무관하게 실제 사용 칸 수를 쓴다. 오른쪽 양피지에는 선택한 물품과 가격을 표시한다.
- 상점 하단의 가방 판매 단추는 은화 문양으로 나가기와 구분한다. 판매 확인 → 가방 → 상점 순으로 Esc를 처리한다.

## 동작

- `I`로 열고 `I`, `Esc`, 닫기 단추로 닫는다. 판매 확인창이 떠 있으면 `Esc`는 확인창부터 닫는다.
- 열려 있는 동안 이동, 시점, 청소, 상호작용을 멈추고 커서를 켠다. 상점, 의뢰서, 일시정지, 이동 연출처럼 다른 기능이 조작을 꺼 둔 동안에는 열리지 않는다.
- 전체·소모품·귀중품으로 거른다. 거르면 해당 물품을 앞 칸부터 보여 주지만 실제 칸 위치는 바뀌지 않는다.
- 좌클릭은 선택, 마우스를 올리면 이름을 띄운다. 가방에는 사용 기능이 없다.
- `I`로 연 가방은 보기만 한다. 상점 상인에게 `E`를 눌러 연 상점 화면의 `가방 판매`를 누르면 같은 화면이 판매 단추와 함께 열린다. 닫으면 상점 화면으로 돌아간다.
- 설명란에 소모품은 판매 가격과 구매 가격을, 귀중품은 판매 가격을 적는다.
- 화면은 열 때와 `UserManager.Changed`가 올 때만 다시 그린다.

## 규칙

| 구분 | 소모품 | 귀중품 |
|---|---|---|
| 중첩 | 아이템 자료의 `Max Stack`까지 (세정제 5) | 한 칸에 하나 |
| 판매가 | 구매가의 절반, 소수점 버림 | `ValuableData.csv`의 값 그대로 |

- 획득은 전부 들어갈 때만 반영한다. 같은 물품 칸을 먼저 채우고 남으면 앞쪽 빈칸에 넣는다. 12칸이 차 있어도 겹칠 수 있으면 담는다.
- 담지 못하면 `인벤토리 공간이 부족합니다.`를 띄운다. 구매는 재화를 쓰지 않고, 현장 귀중품은 바닥에 남는다.
- 판매는 상점 상인과 거래할 때만 한다. 잠긴 상품이나 훈련장에서 연 상점 화면에는 `가방 판매`가 없다. 확인창은 한 번 누르면 먼저 닫혀 두 번 팔리지 않는다.
- 세정제는 현장에서 작은 솔로 굳은 얼룩을 겨냥하고 `E`를 눌러 쓴다. 가방의 수량이 줄고 0개가 되면 칸이 빈다.
- 상점의 세정제 보유 한도 5개(`EconomyConfig.CleanerStack`)와 가격은 바꾸지 않았다.

## 구성

| 파일 | 역할 |
|---|---|
| `Core/Managers/InventoryManager.cs` | 획득 검증, 아이템 자료 조회. `EconomyManagers.prefab`에 있다 |
| `Core/Managers/InventorySlots.cs` | 12칸의 추가·제거. `UserProgress.Inventory`가 갖고 있는 유일한 수량 원본이다 |
| `Core/Managers/StoreManager.cs` | 구매, 판매(`SellSlot`), 정산과 장부 |
| `Features/Inventory/Scripts/InventoryUI.cs` | 열기·닫기, 거르기, 선택, 전체 갱신 |
| `InventorySlotUI`, `InventoryDetailUI`, `InventoryTooltipUI`, `InventorySellPopup` | 칸, 상세, 이름 띄우기, 판매 확인 |
| `Features/Inventory/Scripts/InventoryItemData.cs` | 아이콘, 최대 중첩, 판매 여부, 귀중품 등급. 이름·설명·종류는 카탈로그에서 읽는다 |
| `Data/Inventory/Items` | 물품별 자료. 아이콘은 Inspector에서 바꾼다 |
| `Data/Inventory/ValuableData.csv` | 귀중품 번호, 이름, 판매가, 설명 |
| `Prefabs/Inventory` | 화면과 칸 프리팹. Main에 `InventoryUI`로 놓고 Movement, Hands, Shop을 연결했다 |
| `ShopScreen`의 `BagRequested` | 상인 화면의 `가방 판매` 단추. 가방이 위에 열린 동안 `Covered`로 상점의 Esc를 막는다 |
| `Features/Inventory/UI` | 나무 틀, 가죽 칸, 양피지. 귀중품 아이콘은 `Art/Valuables/ValuablesAtlas.png`를 쓴다. 05-Forge의 모서리 장식과 색을 썼다 |

다른 기능에서 물품을 줄 때는 `InventoryManager.Instance.Acquire(itemId, 수량)`을 부르고, 거짓이면 월드 아이템을 지우지 않는다.

물품을 추가하려면 `ShopData.csv`(소모품) 또는 `ValuableData.csv`(귀중품)에 한 줄을 넣고, `Create > Medieval Cleaner > Inventory Item`으로 자료를 만들어 `EconomyManagers.prefab`의 `InventoryManager` 목록에 연결한다. 빠지면 `EveryStorableItemHasDisplayData`가 실패한다.

## 결정 사항 (2026-12-30 개발자 결정)

- 현장 귀중품: 2026-12-31에 현장 즉시 판매를 없앴다. 귀중품은 현장에서 좌클릭으로 주워 바로 가방에 저장한다. 의뢰를 마칠 때 `E`는 완료, `G`는 주운 것 반환이다. 판매는 상점 상인에게서만 한다.
- 2026-12-31: 가방의 사용 단추와 더블클릭 사용을 없애고, 판매는 상점 상인과 거래할 때만 하도록 바꿨다. 처음 기획서의 거점 어디서나 판매와 사용 기능을 대신한다.
- 저장 형식을 3으로 올린다. 새 게임이 한 번 저장한 파일은 이전 버전 게임에서 열리지 않는다.
- 별도 테스트 씬은 만들지 않는다.
- 2026-12-31: 귀중품은 [기획안](../../features/Valuables.md)의 5종(VA-01~05)만 쓴다. 기능 확인용으로 만들었던 샘플 5종은 뺐다. 상세 정보에는 `귀중품 · 전설`처럼 등급을 색으로 구분해 적는다. [발견 확률과 판매가](quest-valuables.md)
- 세정제는 거점 보관 칸을 더는 쓰지 않는다. 거점이 가득 찼던 진행은 한 칸이 빈다.

## 직접 확인

1. Lobby에서 Play하고 게임을 시작해 집에서 `I`를 누른다. 12칸과 금화·은화가 보여야 한다.
2. 상점에서 세정제를 두 개 산다. 가방 한 칸에 `2`가 표시되고 거점 보관 칸은 늘지 않아야 한다.
3. `Tools > Medieval Cleaner > Silver Charge`에서 `귀중품 담기`를 누른다. 저장에 남으므로 시험용 진행에서만 사용한다.
4. 집에서 `I`를 눌러 물품을 고르면 가격과 `판매는 상점 상인에게서 할 수 있습니다`가 보이고 판매 단추가 없어야 한다. 상점에서 상인에게 `E`를 누르고 `가방 판매`를 눌러 귀중품을 판매한다. 취소하면 그대로이고, 판매하면 표시된 금액만큼 은화가 늘고 칸이 비어야 한다.
5. 게임을 끄고 이어하기를 한다. 칸 위치와 수량이 같아야 한다.

## 검증 결과 (2026-12-31, Unity 6000.4.0f1)

- 최종 Unity 창 모드 검사 69건 통과(InventoryTests 36건, ShopScreenTests 2건, 임시 입력 검사 1건 포함). 임시 입력 검사에서 네 화면마다 Shift+W, 마우스 이동, 우클릭을 15회 연속 입력해 이동·회전·휠 차단을 확인했다. 화면 캡처를 포함한 동일 검사 재실행도 통과했다. Main의 일반 가방·상점·판매 팝업을 3840×2160으로 캡처해 창 위치, 보관량, 가격, 판매 단추를 확인했다.
- InventoryUI.prefab과 InventoryUI.cs에서 창 그림자와 보관량 표시를 변경했다. ShopScreen.prefab, ShopItemCard.prefab, ShopScreen.cs에서 판매 단추·상품 강조와 팝업 뒤 입력 차단을 변경했다. InventoryTests.cs에서 창 중앙 정렬, 상점 입력 복귀, 판매 후 게이지 비율을 검사한다.

- InventoryTests 35건 통과. 중첩과 한도, 전부 아니면 전무인 획득, 구매 실패 시 재화 유지, 표시 금액과 지급액 일치, 중복 판매 방지, 상인에게서만 판매, 형식 1·2 저장 이전, 손상 저장 복구, I·Esc 조작 순서, 기획안 표와의 일치를 확인한다.
- 글자 칸이 글자보다 낮아 수량과 판매 가격이 보이지 않던 문제는 AssertTextIsVisible로 확인한다. 고치기 전 프리팹에서 실패하고 고친 뒤 통과했다.
- ValuableTests는 난이도마다 1만 번 뽑아 개수와 등급 비율을 확인한다.
- 경제, 저장, 로비, 상점, 상인, 첫 아침, 자격증 게시판, 라이선스, 의뢰 진행 검사 143건 통과. 창 포커스가 필요한 5건은 에디터 창을 띄워 확인했다. 현장 51곳의 완료와 보관은 EveryFieldReturnsToBoardAndPaysOnce에서 확인한다.

![I로 연 가방](images/inventory-view.png)

![상인에게서 연 가방](images/inventory-sell.png)
