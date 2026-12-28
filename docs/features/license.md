상점에서 직업 라이선스를 비교·구매하고, 상점 안에서 실습해 자격을 얻는 기능을 담당한다.

[기능 목차](README.md) · [경제 · StoreManager](store.md) · [상점 NPC](shop-npc.md) · [라이선스 기획](../../features/License.md) · [상점 기획](../../features/Shop_NPC.md)

## 동작

- 상인을 조준하고 E를 누르면 대사 없이 상점 화면이 열린다. 마을 가판대에서 잠긴 상품을 조준하고 E를 누르면 필요한 라이선스가 바로 열린다. 상인이 없어도 같은 화면을 쓴다.
- `라이선스` 탭은 5종의 작업, 도구, 요구 레벨, 가격, 실습 난이도와 시간을 비교한다. 구매 전에 확인창에서 잔액과 환불 불가를 알린다.
- `자격 관리` 탭은 실습 시작, 이어하기, 재교육을 고르고 열리는 장비와 의뢰를 보여 준다.
- 구매만으로는 자격을 얻지 못한다. 실습 단계를 모두 마치면 자격을 얻는다. 단계의 순서는 자유다.
- 실습은 상점 실내 바닥에서 한다. 다른 곳에서 고르면 상점 안으로 옮긴다. 상점을 나가면 중단되고 마친 단계는 남는다. 재교육을 중단해도 자격은 유지된다.

## 결정 사항 (2026-12-28 개발자 결정)

- 결제: 게시판 의뢰가 은화만 지급하므로 상점 상품과 라이선스를 은화로 판다. 가격 숫자는 기획서와 같다.
- 레벨: 평판 + 1. 경험치 100마다 1 오른다.
- 실습: 관리인만 준비했다. 나머지 4종은 내용만 볼 수 있고 구매를 막는다.
- 잠금: 갈퀴, 잔디 도구, 전정가위는 조경, 말 전용 솔은 말 조련사 자격이 필요하다. 게시판 의뢰는 기본 의뢰로 두고 잠그지 않는다.
- 판매가는 구매가의 절반이며 소수점은 버린다. 장비와 세정제만 팔 수 있다. 기획서에 없는 값이라 조정할 수 있다.
- 기획의 `지정 수거함`은 기존 보자기에 담는 동작으로 대신했다.

## 구성

| 파일 | 역할 |
|---|---|
| `Data/Shop/LicenseData.csv` | 라이선스 5종. `steps`는 `\|`로 나누고 `ready`가 true인 것만 판다 |
| `Data/Shop/ShopData.csv`의 `license` 열 | 상품 구매에 필요한 라이선스 번호 |
| `StoreManager` | `CheckLicense`, `PurchaseLicense`, `CanSell`, `Sell` |
| `UserManager` | `Level`, `OwnsLicense`, `HasLicense`, `CompleteTrainingStep` |
| `Features/Economy/Scripts/ShopScreen.cs` | 상품, 라이선스, 자격 관리 탭 |
| `Features/Economy/Scripts/ShopVisit.cs` | 화면을 열고 닫을 때의 조작 잠금, 실습 시작 |
| `Features/Economy/Scripts/LicenseTraining.cs` | 실습 진행, 단계 기록, 진행 안내 |
| `Prefabs/Economy/ManagerTraining.prefab` | 관리인 실습 배치. 먼지 5, 쓰레기 5, 얼룩 3 |

실습을 추가하려면 `TrainingCourse`가 붙은 배치 프리팹을 만들어 Main의 `Tool shop interior` 아래에 꺼 두고, `LicenseTrainingHud`의 Courses에 연결한 뒤 CSV의 `ready`를 true로 바꾼다.

## 검증 방법

1. Main에서 Play하고 첫 아침 청소를 마친 뒤 의뢰로 300은화를 모은다.
2. 집의 상점 간판에서 E → 상인을 조준하고 E → 대사 없이 상점 화면이 열린다.
3. 갈퀴를 고르고 `필요 자격 보기` → 조경 라이선스가 열리고 `준비 중`으로 잠겨 있다.
4. 관리인을 구매한다 → 은화가 300 줄고 자격 관리 탭으로 바뀐다. `실습 시작` → 상점 바닥에 먼지, 쓰레기, 얼룩이 생기고 위쪽에 진행도가 나온다.
5. 먼지만 쓸고 상점을 나갔다가 돌아온다 → `이어하기`로 표시되고 먼지는 5/5다. 나머지를 치우면 자격을 얻는다.

자동 검사는 `LicenseShopTests`다.

TrainingCourse.cs는 실습 쓰레기의 Changed를 구독하고 IsCollected로 수거 수를 센다. [병합 후 컴파일 오류와 16건 검증](../troubleshooting/license-training-item-event.md)

## 작업 기록

### 2026-12-28 · 라이선스와 상점 메뉴 연결

- 추가: 위 표의 새 파일과 `LicenseTrainingHud.prefab`, `Tests/Editor/LicenseShopTests.cs`, 금화 검산용 `Tests/Data/GoldShopData.csv`.
- 변경: Main에 `ShopScreen`, `Shop visit`, `LicenseTrainingHud`와 실습 배치를 놓았다. `Shopkeeper.prefab`의 `keepsShop`을 켰다. `LitterBag.Clear`는 담는 중이던 쓰레기도 놓는다. 실습 중 상점을 나가면 지워진 쓰레기를 옮기려 할 수 있었다.
- 검증: Unity 6000.4.0f1 배치 모드의 EditMode 394건 중 390건 통과, 실패 0건, 건너뜀 4건. 건너뛴 검사는 게임 창 포커스가 필요한 E와 R 입력이며 상인에게 E를 눌러 화면을 여는 검사도 포함한다. 화면 7장과 실습 바닥을 캡처해 겹침과 글자 잘림이 없는 것을 확인했다. 개발자가 은화 5,000닢으로 시작하는 확인용 빌드에서 직접 확인을 마쳤다.
- 승인: 은화 가격, ShopData.csv의 `license` 열, StoreManager와 UserManager의 기능 추가는 개발 리드의 승인을 받았다.
- 미적용: 파일 저장이 없어 게임을 끄면 라이선스도 사라진다. 자격 전용 의뢰, 복합 의뢰, 요구 레벨 도달 알림은 없다.
