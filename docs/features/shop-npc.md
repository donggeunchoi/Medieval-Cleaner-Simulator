마을 도구 상점을 지키는 상인 NPC의 3D 모델, 대기 동작, 짧은 E 대화와 프리팹을 담당한다.

[기능 목차](README.md) · [상점 화면](store.md) · [상점 시안](ux-ui/README.md) · [캐릭터 명세](../../features/graphics/characters.md)

## 범위

Main 도구 상점과 Shopkeeper_Test에 상인을 배치한다. Main에서는 상인에게 E를 누르면 대사 없이 [상점 화면](license.md)을 연다. 상점 화면이 없는 Shopkeeper_Test에서는 아래 대사로 대답한다.

## 대화

- 2.2m 안에서 상인을 조준하면 `[E] 말 걸기`가 보이고, E를 누르면 화면 아래에 대사 한 줄이 3초간 나온다. 이동과 시점은 막지 않으며 음성은 없다.
- 첫마디는 항상 인사다. 이후에는 나머지 대사에서 무작위로 고르되 직전 대사는 제외한다. 표시 중에 다시 말을 걸면 3초를 새로 센다.
- 도구 휠, 창문 닦기, 의뢰서 읽기처럼 이동이나 손이 잠긴 동안에는 안내와 입력을 막는다.
- `NpcTalk`의 `keepsShop`이 켜져 있고 `NpcTalkView`의 `shop`이 연결된 씬에서만 상점 화면을 연다. 안내는 `[E] 거래하기`다.
- 대사 수정: `Shopkeeper.prefab`의 `NpcTalk` Inspector에서 Greeting과 Lines를 고친다. 한 줄에 20자 안팎을 권장한다.
- 다른 씬에 놓을 때: `NpcTalkUI.prefab`을 배치하고 Eyes, Movement, Hands, Wheel에 그 씬의 플레이어를 할당한다. UI 하나로 여러 NPC를 처리한다.

## 모델

- 외형: [상인 시안](ux-ui/Preview/ShopMerchant.jpg)의 인물을 따른다. 땋은 머리, 걷어 올린 리넨 소매, 초록 앞치마, 허리끈, 가죽 주머니. 캐릭터 명세의 의뢰인 merchant(적갈색 외투, 장부)와는 다른 인물이다.
- 규격: 키 1.68m, 25,000삼각형, 2048 텍스처로 [NPC 예산](../../features/technical.md) 이내다. 원점은 두 발 사이 바닥이고 정면은 +Z다. BaseColor와 Normal만 쓴다.
- 뼈대: 손가락을 포함한 53개 본, Humanoid 아바타. 대기 동작은 약 10초 반복이다.

| 파일 | 역할 |
|---|---|
| `Prefabs/Npc/Shopkeeper.prefab` | 씬에 놓는 프리팹. Animator와 CapsuleCollider 포함 |
| `Prefabs/UI/Npc/NpcTalkUI.prefab` | 말 걸기 안내와 자막 |
| `Features/Npc/Scripts/NpcTalk.cs` | 대사 보관과 다음 대사 선택 |
| `Features/Npc/Scripts/NpcTalkView.cs` | 조준 판정, E 입력, 자막 표시 |
| `Tests/Editor/ShopkeeperTalkTests.cs` | 대화 자동 검사 |
| `Art/Npc/Shopkeeper/SK_Shopkeeper.fbx` | T포즈 스킨 메시와 아바타 |
| `Art/Npc/Shopkeeper/A_Shopkeeper_Idle.fbx` | 대기 동작 |
| `Art/Npc/Shopkeeper/T_Shopkeeper_Concept.png` | 생성 기준 이미지 |
| `Scenes/TestScenes/Shopkeeper_Test.unity` | 단독 확인용 씬 |

## 제작 기록 (VARCO)

- 플로우 `8e2d4cd1-13d3-4497-9857-50dd346559a3`의 오른쪽 노드. Generate Image 2장(100포인트) → Generate 3D(T포즈, 200포인트) → Rig humanoid-fingers(0포인트) → Animate standing_idle_1_looping(10포인트). 합계 310포인트, 라이선스 PRIVATE.
- Blender 5.2 보정: 등에 생긴 갈색 얼룩과 여분의 머리 다발을 다듬고 리넨 천과 가죽 멜빵으로 다시 칠했다. 모델을 다시 생성하면 이 보정도 다시 해야 한다.
- 메시와 동작은 모두 Animate 결과에서 가져왔다. Rig 결과와 Animate 결과는 기본 자세가 최대 약 3cm 달라 섞어 쓰지 않는다.

## 검증 방법

Shopkeeper_Test에서 Play → 상인이 정면을 보고 서서 숨 쉬듯 움직인다. 발이 바닥에 붙어 있고 동작이 반복될 때 튀지 않아야 한다.

이어서 상인을 조준하고 E → 인사가 나온다. E를 여러 번 → 같은 말이 연달아 나오지 않는다. 3초 기다림 → 자막이 사라진다. 뒤돌거나 멀어짐 → 안내가 사라지고 E에 반응하지 않는다.

자동 검사 ShopkeeperTalkTests는 게임 화면 포커스와 커서 잠금이 필요해 `-batchmode` 없이 실행한다. 배치 모드에서는 이유를 표시하고 건너뛴다. 실행 중에는 마우스와 키보드를 건드리지 않는다. 시선이나 포커스가 바뀌면 판정 불가로 끝난다.

## 작업 기록

### 2026-12-23 · 모델과 프리팹 추가

- 결정: 양면 렌더링(Render Face Both)을 켜 머리카락과 치마 안쪽이 뚫려 보이지 않게 했다. A_Shopkeeper_Idle.fbx는 Preserve Hierarchy를 켜야 한다. 끄면 최상위 본이 합쳐져 아바타 복사가 실패하고 클립이 사라진다.
- 검증: Unity 6000.4.0f1 배치 모드의 편집 상태에서 Animator를 0.5초, 5초, 9.8초로 진행해 렌더했다. 아바타 유효, 25,000삼각형, 53개 본, 반복 클립 10.17초, 발과 원점 위치 유지를 확인했다. 정면·얼굴 근접·뒷면 화면에서 재질 누락이 없었다. Blender에서 동작의 처음과 끝 자세 차이는 1mm 미만이었다.
- 미확인: 실제 Play 화면과 Main 상점에서의 크기, 조명.
- 알려진 한계: 머리카락 끝이 각져 있고 얼굴 표정과 입은 움직이지 않는다.

### 2026-12-23 · 짧은 E 대화 추가

- 결정: 기존 PlayerHands는 바꾸지 않고 BakeryEntrance처럼 별도 컴포넌트가 E 입력을 처리한다. 안내와 자막은 대장간 UI의 ActionPrompt 틀과 기존 글꼴을 재사용한다.
- 변경: 위 표의 대화 파일 추가, Shopkeeper.prefab에 NpcTalk 추가, Shopkeeper_Test에 Player와 NpcTalkUI 배치.
- 검증: ShopkeeperTalkTests를 창이 있는 에디터의 Play 상태에서 실행해 안내 표시, 첫인사, 대사 6종, 연속 반복 없음, 틀 안 글자 폭, 3초 뒤 숨김과 재시작, 뒤돌기·거리 조건을 확인했다.
- 검증: 최신 main(dcaf3e8) 반영 후 배치 모드 전체 EditMode 126건 중 125건 통과, 실패 0건, 건너뜀 1건(창이 필요한 ShopkeeperTalkTests).
- 미확인: 개발자의 직접 플레이, Main 상점 배치와 진열 상품의 E 구매와 겹치는 상황.

## Main 도구 상점

`Main.unity`에서 Tool shop 아래 Shopkeeper, 씬에 NpcTalkUI를 배치했다. `NpcTalkView.cs`와 `VillageInteractionView.cs`는 같은 플레이어 시선을 사용한다. 2.2m 이내 상인 충돌체 조준 시 진열 상품 선택을 차단한다. 상인과 상품을 각각 조준해 대화와 가격 안내가 겹치지 않는지 확인한다.

자동 플레이에서 상인 조준 시 구매 대상 없음, 대화 첫 줄과 첫 번째 상품 가격 표시를 확인했다. Main에서 Game 뷰에 포커스를 둔 뒤 Input System으로 E 입력을 전송해 말 걸기 안내, 첫인사, 구매 대상 차단을 재확인했다.

## 상점 내부

2026-12-24 Main의 `Tool shop interior/Shopkeeper`에 같은 프리팹을 배치했다. 계산대 뒤에서 손님 쪽을 바라보며, 대화 UI는 씬의 NpcTalkUI 하나를 마을 상인과 함께 쓴다. [집에서 방문](tool-shop.md#집에서-방문)

검증: Unity 6000.4.0f1 배치 모드에서 계산대 앞 1.8m 거리의 조준 판정과 구매 차단을 확인했다. ShopVisitTests의 창 모드 실행에서 E 입력으로 대사가 표시되는 것도 확인했다.
