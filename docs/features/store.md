StoreManager가 담당하는 가격, 의뢰, 작업일, 월세, 장부와 구매·정산 처리를 기록한다.

[기능 목차](README.md) · [사용자 정보](user.md) · [경제 웹 시제품](economy.md) · [경제 기획](../../features/systems.md#eco-01--경제와-성장)

## 담당 범위

| 매니저 | 정보 | 동작 |
|---|---|---|
| [UserManager](user.md) | 금화, 은화, 의뢰서 목록, 평판, 장비·세정제·가구, 집·거점·마차 단계 | 보유 확인, 보관·적재 칸, 가구 배치·회수 |
| StoreManager | 작업일, 장부, 진행 중 의뢰, 정산 결과 | 구매, 해금, 수락, 진척, 정산, 포기, 예정 지출 |

금화와 보유품은 장부와 함께 바뀌어야 하므로 구매와 정산은 StoreManager를 호출한다. 판매 상품의 가격은 ShopData.csv에서, 계약 수치는 `Features/Economy/Scripts/EconomyCatalog.cs`에서 고친다.

[상점 판매 목록](../../features/systems.md#상점과-보관)에서 상품별 ID·이름·가격을 확인한다. 기획서 정리 시 시작 지급품 2종을 제외한 판매 상품 16종을 Unity 카탈로그와 대조했다.

청소도구 8종을 실물로 진열한 상점 공간은 [마을 도구 상점](tool-shop.md)에서 다룬다.

[ShopData.csv](../../Medieval%20Cleaner%20Simulator/Assets/_Project/Data/Shop/ShopData.csv)는 판매 상품의 원본이다. EconomyManagers.prefab의 StoreManager에 연결된 TextAsset을 새 게임 시작 시 읽는다. 기본 지급품 2개는 카탈로그에 유지한다.

## 다른 기능에서 호출하기

`EconomyManagers.prefab`은 Lobby 씬에 있고 Main으로 넘어가도 유지된다. Main이나 기능별 테스트 씬에서 바로 Play하면 매니저가 없으므로, 테스트 씬에는 프리팹을 함께 놓는다. 두 매니저는 `Awake`에서 준비된다. 다른 기능은 `Start` 이후에 `Instance`로 호출한다.

| 기능 | 호출 |
|---|---|
| 상점 | `CheckPurchase(itemId)`로 버튼 상태와 거부 사유 표시, `Purchase(itemId)`로 구매 |
| 게시판 | `IsUnlocked`, `UnlockConditions`, `CheckLoadout`, `Accept(contractId, 장비, 세정제)` |
| 청소·운반 | 수락 때 받은 `RunId`로 `ReportProgress(runId, targetId, 현재 누적량)`, `UseCleaner(runId)` |
| 은화 의뢰서 | `QuestManager.Accept(id)`로 수락. `StoreManager.CompleteQuestLetter(id)`도 현재 의뢰와 Ready 단계를 확인한 뒤 은화·경험치를 지급하고 `RepDelta`에 실제 평판 증가량 기록 |
| 정산·포기 | `Settle(runId, out result)`, `CloseResult()`, `Abandon(runId)` |
| HUD | `UserManager.Instance.Gold` 등 읽기, `Upcoming()`으로 다음 월세 |

```csharp
private void Start()
{
    UserManager.Instance.Changed.Subscribe(_ => Refresh()).AddTo(this);
    Refresh();
}
```

`Changed`는 두 매니저가 모두 반영된 뒤 한 번 발행된다. 실패한 동작은 값을 바꾸지 않고 `Errors` 또는 `Message`로 사유를 돌려준다.

## 검증 방법

- `Economy_Test` 씬에서 Play하면 도달 검산 7건을 자동 진행한다. Console 마지막 줄이 `[Economy_Test] 통과`이고 직전 단계가 7일, 975금화, 평판 65이면 정상이다.
- `Shop_Test` 씬에서 Play하고 `마구간 의뢰 완료`를 누르면 100은화가 생긴다. 넓은 빗자루를 사면 40은화가 남고 카드와 버튼이 `보유 중`으로 바뀐다. 은화가 모자란 상품은 부족액을 표시하고 구매 버튼이 잠긴다.
- Test Runner의 EditMode에서 `EconomyManagersTests`와 `ShopScreenTests`를 실행한다.

## 작업 기록

### 2026-12-22 · UserManager와 StoreManager 구현

- 추가: `Core/Managers`의 `UserManager.cs`, `StoreManager.cs`와 `Prefabs/Managers`의 `EconomyManagers.prefab`. `Core/Enums`의 `EItemKind`, `EPurchaseFailReason`, `EContractPhase`. `Features/Economy/Scripts`의 `EconomyCatalog.cs`, `EconomyResults.cs`. `Scenes/TestScenes/Economy_Test.unity`, `Tests/EconomyTest.cs`, `Tests/Editor/EconomyManagersTests.cs`.
- 결정: 금화와 평판은 유저가 가진 정보로 보아 UserManager에 둔다. 같은 `runId`로 다시 정산하면 저장된 결과를 돌려주고 보상은 다시 주지 않는다. 씬을 옮겨도 유지되고, 중복 생성된 매니저는 제거된다.
- 검증: main 35fcf4a를 복사한 임시 프로젝트의 Unity 6000.4.0f1에서 20건 통과. 기획 검수 시험(T04~T70)의 금액, 실제 Play에서 도달 검산, Main 씬 이동 뒤 유지와 중복 제거, Lobby에서 시작해 Main에서 정산하고 Lobby로 돌아와도 진행이 유지되는지를 포함한다.
- main 37d2097(대장간 UI) 반영 후 팀 프로젝트의 Unity 6000.4.0f1에서 같은 20건을 다시 실행해 모두 통과했다.
- Lobby 씬에 프리팹을 배치했다. 기존 오브젝트의 직렬화 내용은 바꾸지 않았다.
- 미적용: 파일 저장, 게시판과 청소 기능 연결. 현재는 게임을 끄면 진행이 사라진다.
- 확인 필요: [게시판 의뢰서](quest-letters.md)의 의뢰 11건은 은화 보상과 두 자리 번호를 쓰며, 여기서 쓰는 [계약 원장](../../features/systems.md#p1--계약-원장)의 11건과 다르다. 어느 쪽을 게임 의뢰로 쓸지 정해지면 연결한다.

### 2026-12-22 · 도구 상점 화면

- 추가: `Prefabs/Economy`의 `ShopScreen.prefab`, `ShopItemCard.prefab`. `Features/Economy/Scripts`의 `ShopScreen.cs`, `ShopItemCard.cs`. `Features/Economy/UI`의 PNG 31장. `Scenes/TestScenes/Shop_Test.unity`, `Tests/ShopTest.cs`, `Tests/Editor/ShopScreenTests.cs`.
- 사용: 씬에 `ShopScreen.prefab`과 EventSystem을 놓고 `Open()`으로 연다. 닫히면 `Closed`가 발행된다. 매니저가 있는 상태에서만 동작한다. 플레이어 입력 차단과 커서 표시는 여는 쪽이 맡는다.
- 결정: [05 대장간의 불씨](ui.md)의 shop 화면 구성을 따르되, 판매 상품이 16종이어서 왼쪽을 청소 도구·확장·가구 목록으로 바꿨다. 구매 가능 여부와 거부 사유는 StoreManager의 `CheckPurchase` 결과를 그대로 보여 준다.
- 그림: 05-Forge 부품 SVG를 PNG로 변환했고 원본 SVG는 바꾸지 않았다. 들것, 세정제, 마차, 침대, 탁자, 의자, 수납장, 장식은 원본이 없어 같은 색으로 새로 그렸다. UI 담당자의 확인이 필요하다.
- 상품을 추가하면 해당 목록 페이지에 카드를 놓고 상품 번호와 그림을 지정한 뒤 `ShopScreen`의 Tabs에 연결한다. 카드가 빠지면 `ShopScreenTests`가 실패한다.
- 검증: 팀 프로젝트의 Unity 6000.4.0f1 Play에서 화면 좌표 클릭으로 구매, 금화 부족, 중복 구매 차단, 세정제 2회, 가구, 닫기와 다시 열기, Esc 닫기를 확인했다. 매니저 시험을 포함한 당시 22건이 통과했다. 1920×1080, 1280×720, 2560×1080 렌더링에서 겹침이 없었다.
- Main에서는 상인에게서 연다. [직업 라이선스와 실습](license.md)

### 2026-12-22 · Lobby 경제 매니저와 메뉴 통합

- PR #18의 EconomyManagers와 PR #19의 로비 UI를 Lobby.unity에 함께 유지하고 씬 루트 참조를 합쳤다.
- `LobbyIntegrationTests.cs`로 Inspector 참조, 설정·크레딧과 게임 시작 후 경제 상태 유지를 확인한다. Unity 6000.4.0f1 배치 EditMode에서 기존 경제·상점 24건과 신규 통합 2건, 총 26건이 통과했다(실패·건너뜀 0). 게임 시작 버튼으로 Main에 이동한 뒤 같은 매니저, 100금화·1작업일 유지도 확인했다. 실제 장치 입력과 독립 실행 빌드 종료는 이번 검사에 포함하지 않았다.
- [병합 충돌 해결 기록](../troubleshooting/lobby-economy-ui-merge.md)

### 상점 CSV와 통화별 결제

- 열 순서는 `id,name,kind,priceGold,priceSilver,effect,license`다. 2026-12-28부터 16개 상품을 같은 숫자의 은화로 판다. `license`는 구매에 필요한 [라이선스](license.md) 번호다. 금화 검산 시험은 `Tests/Data/GoldShopData.csv`를 쓴다. 쉼표를 포함한 설명은 큰따옴표로 감싼다. CsvRows.cs를 의뢰서와 공유한다.
- 상품 ID는 프리팹 카드의 ItemId와 일치해야 한다. 새 상품은 카드와 탭 연결이 필요하다. 잘못된 헤더·분류·중복 번호·음수 가격은 카탈로그 교체 전에 거부한다.
- ShopScreen과 ShopItemCard가 같은 상품 데이터를 읽는다. 두 가격이 모두 양수면 두 통화를 동시에 지불한다. 구매 전에 두 잔액을 검사하고 UserManager.TrySpend 성공 후 보유품과 장부를 갱신한다. 통화별 행은 같은 거래 키를 공유한다.
- Shop_Test에서 의뢰 완료 → 100은화 → 넓은 빗자루 구매 → 40은화. EconomyManagersTests에서 임시 CSV의 37금화·4은화 상품을 80금화·3은화로 구매 거부, 80금화·6은화로 구매 후 43금화·2은화와 장부 2행을 확인한다.
- Unity 6000.4.0f1에서 상품 카드 일치, 좌표 클릭 구매, 혼합 가격의 잔액 부족·성공, 은화 단독 결제와 통화별 장부 검사 통과. 테스트용 가격은 메모리에서만 적용했다.

### 마을 게시판·상점

Village_Test에서 [현장 게이지와 마을 상호작용](ui.md#24-이후-현장-게이지와-마을-상호작용)을 검사한다. 수락은 Accept, 상품 표시는 CheckPurchase, 결제는 Purchase를 사용한다. 기존 경제 규칙에 따라 의뢰 도중에는 구매가 차단된다. 별도 시험에서 정산 후 넓은 빗자루 1개 구매와 60금화 차감을 확인했다.

## 수락과 잔액 경계

- 같은 StoreManager의 새 게임에서도 이전 계약 번호로 진행을 보고하거나 계약을 취소·정산할 수 없다.
- 은화 의뢰를 수락한 뒤 결과를 닫을 때까지 금화 계약을 받지 않는다. 반대 순서도 같은 규칙을 적용한다.
- 판매 후 금화나 은화가 정수 상한을 넘으면 판매할 수 없다. 보유 수량과 잔액, 장부를 그대로 유지한다. 상한과 같으면 판매할 수 있다.
- 금화 계약 정산 시 보수나 평판이 정수 범위를 벗어나면 정산 전에 거부한다.

[새 게임에서 이전 계약 요청이 새 계약에 적용됨](../troubleshooting/contract-run-reset.md) · [은화 의뢰 중 금화 계약 동시 수락](../troubleshooting/contract-overlap.md) · [판매 대금이 잔액 상한을 넘으면 음수로 표시](../troubleshooting/sale-balance-overflow.md)

Unity 6000.4.0f1에서 EconomyManagersTests.cs의 신규 경계값 검사 8건을 포함한 경제 검사 36건이 통과했다. Main에서 StoreManager를 직접 호출해 이전 요청의 거부, 중복 수락 방지, 판매 실패 시 보유품과 잔액 유지를 확인했다.

## 안정성 개선 검증 기준

재산세와 미납금 상환은 제거한다. 기존 금화 계약 28일마다 금화 잔액의 10% 월세를 유지한다. 은화 의뢰는 금화 계약 작업일에 포함하지 않는다. 구매·판매 후 실제 도구 상태와 진열대 수량을 갱신한다. 가구는 상점에서 빈칸에 배치하거나 회수하며 가구 배치 칸을 저장한다. 정산과 구매 내역은 재실행 후 복원한다.

StoreManager·UserManager·ShopScreen·EconomyLedgerView 수정. EconomyManagersTests와 [상점 구매·배치·회수 검사](../troubleshooting/shop-layout-click.md) 통과. 배치는 저장 칸과 상점 표시에 한정한다.

features의 시스템·저장 계약·인수표·화면·제작·사업 문서와 목차에서 게임 내 정기 지출을 월세로 통일했다. EconomyManagersTests의 28일 기본 계약 반복은 주택 등급 0과 1 모두 월세 280, 잔액 2,520으로 통과했다.

## 미등록 거래와 적재 입력

상품·라이선스 ID가 없거나 카탈로그에 없으면 구매·판매를 거부한다. 금화·은화와 장부는 바뀌지 않는다. 등록되지 않은 금화 계약은 잠금 상태로 다루며 장비 목록이 null이거나 미등록 항목이 포함되면 출발할 수 없다. 정상 계약의 해금과 정산 조건은 유지한다.

[미등록 거래·적재 ID 예외](../troubleshooting/store-invalid-catalog-id.md) — EconomyManagersTests와 LicenseShopTests의 잘못된 입력 9건 중 수정 전 7건 실패, 수정 후 9건 통과. 거래 전후 잔액·장부, 계약 미시작 확인.

### 2026-12-30 · 가방 연동

- 소모품 구매는 거점 보관 칸 대신 [가방](inventory.md) 공간을 검사한다. 가격, 세정제 한도 5개, 장비 판매 규칙은 그대로다.
- `CanSell`은 은화 의뢰로 현장에 나가 있을 때도 거짓이다. 귀중품의 `SaleValue`는 절반이 아니라 자료의 판매가다.
- 상점 상세 화면은 소모품을 고르면 `거점 보관` 대신 `가방` 사용 칸을 보여 준다.
- 상인에게서 연 상점 화면에는 `가방 판매` 단추가 있다. [가방](inventory.md)에서 고른 물품을 판다.
