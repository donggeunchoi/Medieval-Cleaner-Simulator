의뢰 21번(첫 손님은 아직 작아요)의 현장인 마을 목공소의 건물, 가구, 요람 톱밥과 바닥 먼지, 창문 얼룩 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Carpentry-Exterior.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Carpentry-Entry.png>) · [요람](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Carpentry-Cradle.png>) · [작업대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Carpentry-Bench.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Carpentry-Plan.png>)

## 현장

목수 야콥이 첫 손주의 요람 손잡이를 다듬다 해가 졌다. 창밖은 어둑하고 요람 바로 위에 등을 매달아 두었다. 요람 옆 걸상에는 접은 아기 이불과 나무 딸랑이가 있다.

실내는 폭 9m, 깊이 7m, 높이 3.5m다. 남쪽 문 안에서 요람을 보고 시작한다. 모든 모서리를 내려다볼 수 있게 요람 둘레를 비웠다.

| 톱밥 | 곳 | 프리팹 |
|---|---:|---|
| 요람 네 모서리 | 4 | SawdustCorner_A, B |
| 요람 바닥 | 2 | SawdustDrift_A |
| 긴 옆판 아래 | 2 | SawdustDrift_B |

톱밥 8곳은 모두 작은 솔로만 털린다.

| 추가 오염 | 곳 | 도구 | 위치 |
|---|---:|---|---|
| 공통 먼지 DryDust 2, DryDust_B, DryDust_C | 4 | 빗자루 | 목재 선반, 톱질 받침, 깎기 의자, 선반(旋盤) 옆 바닥 |
| 창문 얼룩 WindowDirt | 2 | 작은 천 | 북쪽 벽 창문 두 개 |

치울 곳은 오염 14곳과 맨손으로 줍는 잡동사니 10개다. 창문 얼룩의 유리는 창살 바로 뒤에 두고, 조준용 충돌체만 벽 충돌체 앞으로 뺐다. 동쪽 창문은 닦는 대상이 아니다. 대팻밥은 통 안에 담겨 있고 청소 대상이 아니다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- FloorDirt.cs의 EResidue 맨 뒤에 Sawdust(61)를 더했다. 처음 쓰던 57은 main의 GreenFootprints와 겹쳐 옮겼다. [오염 종류 번호 맞추기](../troubleshooting/residue-number-shift.md)를 참고한다.
- RaisedDirt 셰이더의 `_LampLight`를 톱밥 재질만 1로 켜 등불 빛을 받게 했다. [물레방앗간](water-mill.md)과 같은 설정이다.
- 요람 충돌체는 바닥과 네 옆판으로 나눴다. 상자 하나로 막으면 안쪽 톱밥을 조준할 수 없다.
- 요람과 선반(旋盤)의 발판은 움직이지 않는다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/Carpentry/CarpentryInterior | 실내 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/Carpentry/Carpentry | 목공소 외관 |
| Prefabs/Quest/CarpentryField | 실내에 톱밥과 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/Carpentry에, 원본 GLB는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| CarpenterShop | 목공소 외관 | 7.4×7.6×6.8m | 95,000 | 4096 | `00019324-a914-4dc1-a57b-1e81005ee2b3` |
| Cradle | 요람 | 1.5×0.9×1.0m | 30,000 | 2048 | `aa4ac350-bb35-4cbd-8f97-ee7c6f5b6e2f` |
| Workbench | 작업대 | 1.5×1.3×1.2m | 30,000 | 2048 | `3a642ae0-3e33-41dd-9080-4825b53e8bb6` |
| PoleLathe | 발판 선반 | 1.8×1.9×2.4m | 25,000 | 2048 | `3570a9be-fc32-4ec2-a041-bbd0d66c3ce0` |
| ToolRack | 벽걸이 공구판 | 2.0×1.4×0.2m | 25,000 | 2048 | `a6b1fe0b-936b-4c27-9b0d-769e123961c1` |
| LumberRack | 목재 선반 | 2.2×2.1×1.0m | 30,000 | 2048 | `6b368d82-b8b3-43e7-a6a0-693ebccdb54b` |
| ShaveHorse | 깎기 의자 | 1.6×1.0×0.6m | 15,000 | 2048 | `8dd13f13-61ea-4935-ab15-bcb81dedf13b` |
| ShopDoor | 작업장 문 | 2.5×2.6×0.4m | 15,000 | 2048 | `d6908033-9a0b-4554-a616-1af935513644` |

- 생성 모델은 Blender에서 비틀림(외관 4.75도, 나머지 0.25도)과 방향, 크기를 맞추고 삼각형 수를 줄였다.
- 요람은 안쪽 바닥이 1cm쯤 굴곡져 톱밥이 묻혔다. 바닥 널을 0.308m 높이로 펴고, 검은 점으로 보이던 뒤집힌 면 3개를 걷어낸 뒤 아래에 얇은 판을 깔았다.

- 벽, 마룻바닥, 들보, 창, 등불, 매단 등, 톱질 받침, 걸상과 이불, 대팻밥 통, 깔개, 톱밥 4종은 치수를 맞춰야 해서 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/CarpentryInterior_Test`에서 Play한다. 정면에 등불을 받는 요람이 보이고 ‘남은 오염 24 / 24’가 표시된다.
2. 요람으로 다가가 안을 내려다본다. 우클릭을 유지해 작은 솔을 고르고 톱밥을 조준해 좌클릭을 유지한다. 한 곳이 약 2초 뒤 사라진다. 빗자루, 대걸레, 작은 천으로는 지워지지 않는다.
3. 가까운 쪽 모서리는 옆판에 가려진다. 요람을 돌아 반대쪽에서 털면 된다. 바닥 먼지 4곳은 빗자루로 쓸고, 창문 두 개는 작은 천을 고르고 조준해 좌클릭하면 다가가며, 좌클릭을 누른 채 마우스를 움직여 닦는다. 14곳을 모두 치우면 ‘오염 제거 완료’가 표시된다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 21번을 수락한다. 목공소로 이동하고 왼쪽 위 지도에 도면이 나온다. 모두 털고 E를 누르면 은화 18닢을 받는다.
5. `Carpentry_Test`에서 목공소 외관을 본다.

Test Runner의 EditMode에서 CarpentryTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-23, Unity 6000.4.0f1 배치 모드.

- 최신 main(395b0fd)을 합쳤다. Main과 WorkCycle_Test에서 현장 도면 목록과 새 지도 먼지 표시가 겹쳐 양쪽을 모두 살렸다.
- 합친 버전의 전체 EditMode 129건 통과, 실패·건너뜀 0건. 21번 톱밥이 새 지도에 나타나고 청소 뒤 사라지는 검사를 더한 다음 WorkCycleTests를 다시 실행해 모두 통과했다.
- CarpentryTests는 8곳을 걸어서 조준할 수 있는지, 솔로만 지워지는지, 모두 요람 안에 있는지 검사한다.
- 입구, 요람, 모서리, 작업대, 평면, HUD 화면을 캡처해 확인했다. 실제 마우스·키보드 조작은 아직 확인하지 않았다.
- 이어서 필경소, 상점 상인, 오염 잔량 HUD가 들어온 main(`5317885`)과 [물레방앗간](water-mill.md)(`9211db7`)을 합쳤다. Main과 WorkCycle_Test에는 여섯 번째 현장으로 연결했다. 로딩 화면에 21번 문장과 `CarpentryA/B.jpg`를 등록하고 화면 캡처로 확인했다.
- 합친 버전의 EditMode 전체 240건 통과. 238건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다.
- 창문 2개와 공통 먼지 4곳을 추가하고 의뢰서 목표에 빗자루와 작은 천을 더했다. 보상은 그대로다. CarpentryTests와 WorkCycleTests로 도구별 제거, 걸어서 조준, 14곳 완료를 확인했다. 직접 플레이는 하지 않았다.
- 외관은 Carpentry_Test에만 있고 마을에는 배치하지 않았다.
