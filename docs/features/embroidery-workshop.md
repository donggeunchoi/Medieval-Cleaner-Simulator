의뢰 64번(한 뼘 남은 햇살)의 현장인 골목 끝 자수방의 건물, 세 방의 가구, 창과 거울 얼룩, 색실·염료 오염 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Embroidery-Exterior.png>) · [작업실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Embroidery-Hall.png>) · [클라라의 자리](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Embroidery-Window.png>) · [실 보관방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Embroidery-Store.png>) · [재봉방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Embroidery-Sewing.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Embroidery-Plan.png>)

## 현장

수놓는 장인 클라라는 서쪽의 작은 창 하나에 의지해 수를 놓는다. 맞은편 집은 지붕을 고치는 중이고, 거기서 날린 먼지가 창 안쪽과 바닥에 앉았다. 해가 옆집 지붕으로 넘어가기 직전이라 창에서 들어온 볕이 클라라의 자리에 한 뼘만 남아 있다. 결말에 나오는 검은 말과 파란 꼬리는 자수틀과 벽걸이에 수놓았다.

단층이고 폭 30m, 깊이 22m, 바닥 660㎡, 높이 4.1m다. 방 세 개가 문 세 개로 서로 이어져 한 바퀴 돌 수 있다.

| 방 | 크기 | 가구 | 치울 곳 |
|---|---|---|---:|
| 자수 작업실 | 15×22m | 자수틀 5, 실 수납장 2, 재단대, 물레 2, 난로 | 33 |
| 염색·실 보관방 | 15×11m | 염색통 3, 건조대 3, 실 수납장 2, 천 선반 2, 물레 | 22 |
| 재봉방 | 15×11m | 재단대, 마네킹 3, 베틀 2, 거울 2, 실 수납장, 천 선반 | 21 |

치울 곳은 오염 76곳과 맨손으로 줍는 천 조각 10개다.

| 도구 | 곳 | 대상 |
|---|---:|---|
| 빗자루 | 43 | 색실과 천 조각, 지붕 먼지, 재, 지푸라기, 거미줄 |
| 대걸레 | 17 | 남색·꼭두서니 염료, 물, 진흙 발자국, 포도주, 죽 |
| 작은 솔 | 8 | 촛농, 눌어붙은 풀, 이끼 |
| 작은 천 | 3 | 손자국 |
| 작은 천(유리) | 5 | 서쪽 창 세 칸, 재봉방 거울 두 개 |

- FloorDirt.cs의 EResidue 맨 뒤에 ThreadScraps(62)와 DyeSpill(63)을 더했다. 색실은 빗자루, 염료는 대걸레로만 지워진다. 색은 모델의 정점 색이 정한다. [오염 종류 번호 맞추기](../troubleshooting/residue-number-shift.md)를 참고한다.
- 거울 얼룩은 창문과 같은 WindowDirt를 쓴다.
- 의뢰서의 목표를 하나에서 네 개로 늘렸다. 사연, 결말, 보상(은화 18닢, 경험치 10)은 그대로다.
- 해와 골목은 FieldAtmosphere와 현장 안의 햇빛이 만든다. 하늘은 [항구 생선 가판대](herring-quay.md)의 GoldenHour를 함께 쓴다.
- 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/EmbroideryWorkshop/EmbroideryWorkshopInterior | 세 방의 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/EmbroideryWorkshop/EmbroideryWorkshop | 자수방 외관 |
| Prefabs/Quest/EmbroideryWorkshopField | 실내에 오염, 햇빛, 골목, 입장 위치를 더한 의뢰 현장 |
| Prefabs/Dirt/ThreadScraps_A~C, DyeSpill_A~B | 색실 부스러기와 염료 얼룩 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/EmbroideryWorkshop에, 외관 원본 GLB는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| EmbroideryHouse | 자수방 외관 | 8.8×9.0×6.3m | 95,000 | 4096 | `9f74cd70-d7b0-47e1-a422-d7548b87c36d` |
| EmbroideryFrame | 자수틀(수놓다 만 검은 말과 파란 꼬리) | 1.6×1.6×0.9m | 30,000 | 2048 | `7688c0d1-d93a-43d7-a9af-d434ff01aaf6` |
| ThreadCabinet | 실 수납장 | 2.4×2.4×0.7m | 35,000 | 2048 | `00487b75-1d44-453f-9dd3-5c73353f240d` |
| SpinningWheel | 물레 | 1.2×1.4×0.6m | 25,000 | 2048 | `74df98e8-941d-4183-9415-a027f9853d4c` |
| WeavingLoom | 베틀 | 2.2×2.1×1.9m | 35,000 | 2048 | `529d9e91-fcb8-4daa-a2bf-88161069b4f6` |
| CuttingTable | 재단대 | 2.4×1.2×1.3m | 30,000 | 2048 | `791f63da-9f1f-41ee-9775-c816ecfbf085` |
| DressForm | 드레스 마네킹 | 0.6×1.8×0.5m | 20,000 | 2048 | `7b8e4859-e5d7-4126-8dc5-3e53405d4973` |
| FabricShelf | 천 선반 | 1.7×2.4×0.6m | 35,000 | 2048 | `8e8771c9-dbc4-4943-b9d6-81e984e56cae` |
| DyeVat | 염색통 | 1.8×1.4×1.6m | 25,000 | 2048 | `4afd9b9b-9c5b-418b-be11-a23b3f0ed3ff` |
| DryingRack | 건조대 | 2.3×2.0×1.2m | 30,000 | 2048 | `f91c5434-be1b-4aa3-8b54-a4a315ea32f3` |
| YarnBaskets | 털실 바구니 | 1.1×0.7×1.4m | 25,000 | 2048 | `bdb5e857-71bd-449e-9258-9ebe3efe6346` |
| CushionChair | 방석 의자 | 0.9×1.1×0.8m | 20,000 | 2048 | `79a665b5-10c1-4497-b286-7c94a396463b` |
| LinenChest | 천 궤짝 | 1.6×1.3×0.8m | 25,000 | 2048 | `9854f697-06be-4d04-9d28-2ce39bd7ccd0` |
| ThreadTable | 자수 작업대 | 1.3×1.3×0.9m | 30,000 | 2048 | `de65eeda-f7a0-4219-b900-8ed5703d9975` |
| TiledStove | 타일 난로 | 1.3×3.0×1.6m | 30,000 | 2048 | `c98cebdc-f452-4f88-a887-7b9f330d3f73` |

생성 모델은 Blender에서 비틀림과 방향, 크기를 맞췄다. 벽, 바닥, 천장, 창과 납 격자, 덧문, 등불, 매단 실타래, 벽걸이 자수, 깔개, 전신 거울, 걸상, 골목, 오염 5종은 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.

## 게시판

64번은 게시판에 없던 의뢰서라 한 장을 더해 11장이 되었다. HUD에 가려지지 않는 자리가 모자라 종이를 83%로 줄이고 여섯 열로 다시 놓았다. 기존 열 장은 모두 남아 있다. 맨 왼쪽 열에는 04번과 65번을 연결했고, 오른쪽 위는 22번 자리다. 32번은 [뱃사공 오두막](ferryman-cottage.md)을 연결하면서 오른쪽 아래로 옮겼다. [해결 기록](../troubleshooting/board-letter-behind-hud.md)

## 검증 방법

1. `Scenes/TestScenes/EmbroideryWorkshopInterior_Test`에서 Play한다. 문 안에서 작업실을 보고 시작하며 ‘남은 오염 86 / 86’이 표시된다.
2. 왼쪽 창으로 가서 작은 천을 고르고 유리를 좌클릭한다. 다가가면 좌클릭을 누른 채 문질러 닦는다. 재봉방의 거울 두 개도 같은 방법으로 닦는다.
3. 색실은 빗자루로 쓸리고 대걸레로는 지워지지 않는다. 보관방의 남색·붉은 염료는 대걸레로 지워지고 빗자루로는 지워지지 않는다.
4. 세 방을 돌아 76곳을 모두 치우면 ‘오염 제거 완료’가 표시된다.
5. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 64번을 수락한다. 자수방으로 이동하고 왼쪽 위 지도에 방 세 개가 나온다. 모두 치우고 E를 누르면 은화 18닢을 받는다.
6. `EmbroideryWorkshop_Test`에서 외관을 본다.

Test Runner의 EditMode에서 EmbroideryWorkshopTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다. 입구에서 걸어서 76곳을 모두 조준할 수 있는지도 확인한다.

## 작업 기록

2026-12-24 성벽 망루가 들어간 최신 main을 합친 뒤 Unity 6000.4.0f1에서 EditMode 테스트 272건이 모두 통과했다. 270건은 배치 모드, 화면 포커스가 필요한 도구 구매와 상인 대화 2건은 창 모드로 돌렸다. 망루 3층에서 바깥이 보이므로 Main과 WorkCycle_Test에서 자수방은 망루와 600m 떨어진 자리에 두었다. 마우스와 키보드로 처음부터 끝까지 플레이한 확인, 청소에 걸리는 시간, 프레임률은 아직 재지 않았다.

2026-12-24 의뢰 18번 [항구 부두 확장](herring-quay.md) 브랜치를 합쳤다. 항구의 새 지도 범위와 자수방 현장을 함께 두고, 전체 할 일 수는 31개, 집 게시판을 차례로 도는 검사의 은화 합계는 항구 보상 25닢에 맞췄다. EditMode 전체 275건이 통과했다. 273건은 배치 모드, 2건은 창 모드로 돌렸다.
