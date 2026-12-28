상점에서 직업 라이선스를 비교·구매하고, 상점 안에서 실습해 자격을 얻는 기능을 담당한다.

- 실습 도구의 조준 거리 안에서는 작업 대상의 테두리도 보여야 한다. 일반 청소 거리는 그대로 둔다.
- 잘못된 부품을 고른 뒤에는 어디서든 좌클릭을 놓으면 다음 작업이 가능해야 한다. 누른 채 다른 부품으로 옮기면 작업하지 않는다.
- 순서가 있는 마차 실습은 진흙 9개를 닦으면 다음 단계로 넘어가며, 이어하기에서도 세척 90%를 표시한다.

[기능 목차](README.md) · [경제 · StoreManager](store.md) · [상점 NPC](shop-npc.md) · [라이선스 기획](../../features/License.md) · [상점 기획](../../features/Shop_NPC.md)

## 동작

- 상인을 조준하고 E를 누르면 대사 없이 상점 화면이 열린다. 마을 가판대에서 잠긴 상품을 조준하고 E를 누르면 필요한 라이선스가 바로 열린다. 상인이 없어도 같은 화면을 쓴다.
- `라이선스` 탭은 5종의 작업, 도구, 요구 레벨, 가격, 실습 난이도와 시간을 비교한다. 구매 전에 확인창에서 잔액과 환불 불가를 알린다.
- `자격 관리` 탭은 실습 시작, 이어하기, 재교육을 고르고 열리는 장비와 의뢰를 보여 준다.
- 구매만으로는 자격을 얻지 못한다. 실습 단계를 모두 마치면 자격을 얻는다. 단계의 순서는 자유다.
- 관리인 실습은 상점 실내 바닥에서, 조경 실습은 울타리를 친 실습 정원에서, 마차 정비사 실습은 마차 정비소에서 한다. 다른 곳에서 고르면 실습 장소로 옮긴다. 장소를 나가면 중단되고 마친 단계는 남는다. 재교육을 중단해도 자격은 유지된다.
- 처음 쓰는 조작은 실습 안내의 셋째 줄에 보여 준다. 한 번 익힌 조작은 직업이 달라도 다시 안내하지 않는다.
- 요구 레벨에 처음 도달하면 작업을 멈추지 않는 알림을 한 번 띄운다. 상점 목록의 `신규` 표시는 상세 화면을 열면 사라진다. 실습이 없는 라이선스는 알리지 않는다.
- 의뢰서에 자격이 필요하면 수락 단추가 `필요 자격`으로 바뀌고, 누르면 아직 얻지 못한 라이선스를 연다.

## 결정 사항 (2026-12-28 개발자 결정)

- 결제: 게시판 의뢰가 은화만 지급하므로 상점 상품과 라이선스를 은화로 판다. 가격 숫자는 기획서와 같다.
- 레벨: 평판 + 1. 경험치 100마다 1 오른다.
- 실습: 관리인, 조경, 마차 정비사를 준비했다. 나머지 2종은 내용만 볼 수 있고 구매를 막는다.
- 잠금: 갈퀴, 잔디 도구, 전정가위는 조경, 말 전용 솔은 말 조련사 자격이 필요하다. 게시판 의뢰는 기본 의뢰로 두고 잠그지 않는다. 의뢰를 잠그려면 `QuestLetters.csv`의 `license` 열에 번호를 적는다. 복합 의뢰는 `LC-01+LC-02`처럼 `+`로 잇는다.
- 판매가는 구매가의 절반이며 소수점은 버린다. 장비와 세정제만 팔 수 있다. 기획서에 없는 값이라 조정할 수 있다.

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
| `Features/Economy/Scripts/TrainingCourse.cs` | 직업별 실습 단계, 완료 비율, 처음 쓰는 조작의 안내 |
| `Features/Economy/Scripts/PracticeTarget.cs`, `PracticeTools.cs` | 조준해서 작업하는 실습 대상과 대여 도구. 직업이 달라도 함께 쓴다 |
| `Features/Economy/Scripts/LicenseNotice.cs` | 요구 레벨 도달 알림 |
| `Features/Cleaning/Scripts/LitterBin.cs` | 쓰레기를 넣는 지정 수거함 |
| `Prefabs/Economy/ManagerTraining.prefab` | 관리인 실습 배치. 먼지 5, 쓰레기 5와 수거함, 얼룩 3 |
| `Prefabs/Economy/LandscapeTraining.prefab` | 조경 실습 배치. 잡초 10, 잔디 42포기(90%), 가지 9, 모종 3과 남겨 둘 라벤더 4 |
| `Prefabs/Art/Training/TrainingGarden.prefab` | 실습 정원의 땅, 울타리, 문, 나무 |
| `Art/Training/Landscaping` | Blender 5.2로 만든 식물, 삽, 물뿌리개. 낫과 전정가위는 `Art/House/ToolShop`의 모델을 쓴다 |
| `Prefabs/Economy/WheelwrightTraining.prefab` | 마차 정비사 실습 배치. 손상 부품 2, 진흙 10(90%), 예비 바퀴 3 |
| `Prefabs/Art/Training/TrainingWagonYard.prefab` | 마차 정비소의 땅, 울타리, 문, 헛간 |
| `Art/Training/Wheelwright` | Blender 5.2로 만든 분리되는 마차, 바퀴, 받침대, 정비 도구 |

### 조경 실습

| 단계 | 조작 | 완료 조건 |
|---|---|---|
| 잡초 | 맨손으로 노란 꽃 엉겅퀴를 길게 누른다 | 10포기 |
| 잔디 | 낫이 자동으로 들린다. 주변 0.55m를 함께 벤다 | 90% |
| 가지 | 전정가위로 빨간 끈이 묶인 가지만 자른다 | 관목 3그루의 가지 9개 |
| 모종 | 삽으로 심고 이어서 물을 준다 | 3포기 |

- 라벤더와 관목 몸통을 조준하면 이유를 안내하고 진행하지 않는다. 실패나 감점은 없다.
- 도구는 빈손일 때 대상에 맞춰 들린다. 도구 휠에는 넣지 않았다. Main은 맨손을 숨기므로 도구를 든 동안만 오른손을 켠다.

실습을 추가하려면 `TrainingCourse`가 붙은 배치 프리팹을 만들어 Main의 `Tool shop interior` 아래나 새 실습 장소에 꺼 두고, `LicenseTrainingHud`의 Courses에 연결한 뒤 CSV의 `ready`를 true로 바꾼다.

### 마차 정비사 실습

앞 단계를 마쳐야 다음 단계의 대상을 조준할 수 있다.

| 단계 | 조작 | 완료 조건 |
|---|---|---|
| 찾기 | 부러진 바퀴와 금 간 옆판을 살펴본다 | 2개. 멀쩡한 부품은 이상이 없다고 안내한다 |
| 세척 | 솔로 옆면과 앞뒤의 진흙을 닦는다 | 90% |
| 분리 | 받침대를 놓고 지렛대로 바퀴를 뺀다 | 받침대가 먼저다 |
| 차축 | 천으로 닦고 윤활유를 바른다 | 순서대로 |
| 장착 | 헛간의 바퀴 셋 가운데 맞는 것을 끼워 고정하고, 옆판을 바꾼 뒤 확인한다 | 작은 바퀴나 휘어진 바퀴를 고르면 이 단계만 처음부터 다시 한다 |

### 실습 대상 만들기

- `PracticeTarget`의 Works에 작업과 걸리는 시간, 작업 전후에 끄고 켤 모습을 순서대로 넣는다.
- `needs`와 `needReason`은 먼저 끝내야 할 대상과 안내다. `keepReason`이 있으면 작업 없이 안내만 한다. `mistake`가 있으면 고르는 순간 단계를 되돌린다.
- 조준 영역과 모습이 다른 오브젝트면 `shapes`에 모습을 연결한다. [연결하지 않아 생긴 오류](../troubleshooting/practice-target-outline.md)
- `TrainingCourse`의 `ordered`를 켜면 단계 순서를 지킨다. 같은 자리를 여러 단계에서 쓸 수 있다. `targets`는 나중에 하는 작업부터 넣어야 되돌릴 때 모습이 맞다.
- 새 실습 장소는 `HomeEntrance`의 `grounds`에 장소, 이름, 도착 지점, 나가는 문을 더한다.

## 검증 방법

1. Main에서 Play하고 첫 아침 청소를 마친 뒤 의뢰로 300은화를 모은다.
2. 집의 상점 간판에서 E → 상인을 조준하고 E → 대사 없이 상점 화면이 열린다.
3. 갈퀴를 고르고 `필요 자격 보기` → 조경 라이선스가 열리고 레벨 5부터 구매할 수 있다고 표시된다.
4. 관리인을 구매한다 → 은화가 300 줄고 자격 관리 탭으로 바뀐다. `실습 시작` → 상점 바닥에 먼지, 쓰레기, 얼룩이 생기고 위쪽에 진행도와 안내가 나온다. 쓰레기는 주운 뒤 문 옆 나무통에 넣어야 센다.
5. 먼지만 쓸고 상점을 나갔다가 돌아온다 → `이어하기`로 표시되고 먼지는 5/5다. 나머지를 치우면 자격을 얻는다.
6. 평판 4(레벨 5)가 되면 화면 위쪽에 알림이 한 번 나오고, 라이선스 탭의 조경에 `신규`가 붙는다.
7. 조경을 사고 `실습 시작` → 실습 정원으로 이동한다. 네 단계를 마치면 자격을 얻고 갈퀴, 잔디 도구, 전정가위를 살 수 있다. 정원 문에서 E를 누르면 상점으로 돌아온다.
8. 평판 9(레벨 10)에서 마차 정비사를 사고 `실습 시작` → 마차 정비소로 이동한다. 받침대를 놓기 전에 바퀴를 조준하면 받침대 안내가 나온다. 장착 단계에서 작은 바퀴를 고르면 장착만 0/4로 돌아간다.

자동 검사는 `LicenseShopTests`다.

TrainingCourse.cs는 실습 쓰레기의 Changed를 구독하고 IsCollected로 수거 수를 센다. [병합 후 컴파일 오류와 16건 검증](../troubleshooting/license-training-item-event.md)

## 작업 기록

### 2026-12-28 · 라이선스와 상점 메뉴 연결

- 추가: 위 표의 새 파일과 `LicenseTrainingHud.prefab`, `Tests/Editor/LicenseShopTests.cs`, 금화 검산용 `Tests/Data/GoldShopData.csv`.
- 변경: Main에 `ShopScreen`, `Shop visit`, `LicenseTrainingHud`와 실습 배치를 놓았다. `Shopkeeper.prefab`의 `keepsShop`을 켰다. `LitterBag.Clear`는 담는 중이던 쓰레기도 놓는다. 실습 중 상점을 나가면 지워진 쓰레기를 옮기려 할 수 있었다.
- 검증: Unity 6000.4.0f1 배치 모드의 EditMode 394건 중 390건 통과, 실패 0건, 건너뜀 4건. 건너뛴 검사는 게임 창 포커스가 필요한 E와 R 입력이며 상인에게 E를 눌러 화면을 여는 검사도 포함한다. 화면 7장과 실습 바닥을 캡처해 겹침과 글자 잘림이 없는 것을 확인했다. 개발자가 은화 5,000닢으로 시작하는 확인용 빌드에서 직접 확인을 마쳤다.
- 승인: 은화 가격, ShopData.csv의 `license` 열, StoreManager와 UserManager의 기능 추가는 개발 리드의 승인을 받았다.
- 미적용: 파일 저장이 없어 게임을 끄면 라이선스도 사라진다.

### 2026-12-28 · 공통 기능과 조경 실습

- 추가: 조경 실습 정원과 네 단계, 요구 레벨 알림, `신규` 표시, 지정 수거함, 의뢰서의 자격 잠금, 처음 쓰는 조작 안내.
- 변경: `QuestLetters.csv`에 `license` 열을 더했다. 지금 있는 의뢰는 모두 비어 있어 기존과 같이 열린다. `HomeEntrance`에 실습 정원을 연결하고 `EPlace.Garden`을 더했다. `BareArms`에 도구를 쥐는 자세를 더했다.
- 검증: main bc09c41 기준 Unity 6000.4.0f1 배치 모드의 EditMode 401건 중 397건 통과, 실패 0건, 건너뜀 4건. 건너뛴 검사는 게임 창 포커스가 필요한 E와 R 입력이다. 실습 대상 전부를 선 자세에서 조준할 수 있는지 검사했다. 개발자가 은화 5,000닢과 레벨 5로 시작하는 확인용 빌드에서 직접 확인을 마쳤다. [현장 검사의 조준 실패 해결](../troubleshooting/cleanup-test-aim-reset.md)
- 승인: `QuestLetters.csv`의 `license` 열과 공통 코드 변경은 개발 리드의 승인을 받았다.
- 미적용: 파일 저장, 자격 전용 의뢰와 복합 의뢰의 내용, 씨앗과 묘목 판매(쓸 곳이 없어 보류), 마차 정비사·대장장이·말 조련사 실습.

### 2026-12-28 · 마차 정비사 실습

- 추가: 마차 정비소와 다섯 단계, 단계 순서와 선행 작업, 잘못된 부품을 고르면 단계를 되돌리는 기능.
- 변경: 정원에서만 쓰던 `GardenTarget`, `GardenTools`, `EGardenWork`를 `PracticeTarget`, `PracticeTools`, `EPracticeWork`로 바꿨다. 파일의 GUID는 유지했다. `HomeEntrance`의 정원 연결은 실습 장소 목록 `grounds`로 바꿨다.
- 검증: Unity 6000.4.0f1 배치 모드의 EditMode 402건 중 398건 통과, 실패 0건, 건너뜀 4건. 건너뛴 검사는 게임 창 포커스가 필요한 E와 R 입력이다. 개발자가 은화 5,000닢과 레벨 10으로 시작하는 확인용 빌드에서 다섯 단계를 직접 확인했다. 확인 도중 찾은 [조준 테두리 오류](../troubleshooting/practice-target-outline.md)를 고친 빌드다.
- 승인: `HomeEntrance`의 실습 장소 목록과 `EPlace` 추가는 개발 리드의 승인을 받았다.
- 미적용: 교체 부품 판매와 마차 전용 의뢰.

## 마차 실습 회귀 검사

[오답 후 허공에서 버튼을 놓아도 다음 클릭 무시](../troubleshooting/practice-release.md) · [작업 가능한 바퀴의 빨간 테두리 누락](../troubleshooting/practice-reach.md) · [이어하기에서 세척 90%가 100%로 변경](../troubleshooting/practice-resume.md)

- 변경 파일은 PlayerHands.cs, PracticeTools.cs, TrainingCourse.cs, LicenseShopTests.cs다. 마차 실습 검사에서 2m 밖 조준, 오답 직후 버튼 유지와 해제, 세척 후 이어하기를 확인한다.
- 최초 실행에서 상점 카드와 구매 버튼의 클릭 대상이 간헐적으로 비었다. 검사에서 대상이 없을 때만 최대 1초 기다린다. 다른 UI가 가린 경우 즉시 실패한다.
- Unity 6000.4.0f1에서 라이선스 8건, 상점 화면 2건, 임시 예외 상황 검사 1건 통과. Main 플레이 모드에서 마우스 입력 시뮬레이션으로 오답 후 허공에서 버튼을 놓고 다시 누른 채 정상 부품을 조준해 작업 완료를 확인했다.
