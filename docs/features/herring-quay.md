의뢰 18번(청어 세 마리의 행방)의 현장인 항구 생선 가판대의 부두, 가판대, 상판의 비늘과 노을 하늘을 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [의뢰 오염](quest-stains.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[전경](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Market.png>) · [정면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Front.png>) · [부두](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-East.png>) · [상판](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Top.png>) · [고양이](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Cats.png>) · [천막 아래](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Window.png>)

## 현장

노을이 지는 부두 위에 생선 장수 넬의 가판대가 있다. 상판 아래에는 청어를 먹은 고양이 세 마리가 잔다. 부두는 폭 12m, 깊이 9.6m이며 밧줄 울타리 안에서만 걷는다. 남쪽에서 가판대를 보고 시작한다.

상판의 생선 비늘 3곳(`FishScales_A` 2곳, `FishScales_B` 1곳)을 작은 솔로 닦는다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다. 고양이와 청어, 배와 마을은 움직이지 않는 배경이다.

- [패럴랙스 예제](https://lee-bh.github.io/18-10-parallax-1/)의 창문 구도를 참고해 말뚝과 밧줄, 가판대, 범선, 석조 탑과 마을을 거리별로 배치했다. 걸어 다니면 가까운 것일수록 크게 움직여 보인다.
- 하늘, 안개, 환경광은 씬 설정이라 현장 프리팹만 옮기면 사라진다. `FieldAtmosphere.cs`가 입장한 동안만 노을을 적용하고, 떠날 때 마을의 설정과 햇빛을 되돌린다. 색과 안개 거리는 `HerringQuayField.prefab`에서 조정한다.
- 야외 현장이라 Main과 WorkCycle_Test에서는 마을에서 1.5km 떨어진 곳에 둔다. 카메라가 그리는 거리(1km)보다 멀어 서로 보이지 않는다.

## 에셋

| 위치 | 용도 |
|---|---|
| Prefabs/Art/House/HerringQuay/HerringQuay | 부두, 가판대, 배경, 충돌체 |
| Prefabs/Quest/HerringQuayField | 입장 위치, 노을 햇빛과 하늘을 더한 의뢰 현장 |
| Art/House/HerringQuay | 부두와 배경의 메시, 재질, 하늘 셰이더 |
| Art/House/FishStall | 판매대(Counter), 청어(Catch), 고양이(Tabby)의 메시와 텍스처 |

판매대, 청어, 고양이는 VARCO 3D로 생성했다. 고양이 세 마리는 메시를 공유하고 색과 방향을 달리했다. 박공지붕, 천막, 황동 저울, 그물, 바구니, 부두, 배와 마을은 Blender로 제작했다. 원본 GLB와 Blender 파일은 Art/House/Source~에 있다.

## 검증 방법

1. `Scenes/TestScenes/HerringQuay_Test`에서 Play한다. 노을 진 항구와 가판대가 보이고 ‘남은 오염 3 / 3’이 표시된다.
2. 판매대로 다가가 우클릭을 유지해 작은 솔을 고르고, 상판의 비늘을 조준해 좌클릭을 유지한다. 다른 도구로는 지워지지 않는다.
3. 3곳을 모두 닦으면 ‘오염 제거 완료’가 표시된다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 18번을 수락한다. 노을 진 부두로 이동하고 왼쪽 위 지도에 도면이 나온다. 모두 닦고 E를 누르면 은화 17닢을 받고, 마을의 하늘과 햇빛이 원래대로 돌아온다.

Test Runner의 EditMode에서 HerringQuayTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-23, Unity 6000.4.0f1.

- 먼저 만든 맑은 낮 버전(FishStall_Test) 대신 노을 버전을 의뢰 현장으로 채택했다. 낮 버전의 씬과 전용 메시는 포함하지 않았다.
- Main과 WorkCycle_Test에 일곱 번째 현장으로 연결하고, 로딩 화면에 18번 문장과 `FishQuayA/B.jpg`를 등록했다.
- HUD의 장소 이름이 ‘항구 생선’까지만 보였다. `Location.prefab`의 이름 글자를 칸을 넘칠 때만 34에서 24까지 줄이도록 바꿨다. 짧은 이름의 크기는 그대로다.
- EditMode 전체 246건 통과. 244건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다.
- HerringQuayTests는 3곳을 걸어서 조준할 수 있는지, 작은 솔로만 지워지는지, 장소 이름이 잘리지 않는지, 마을에서 보이지 않는 거리인지 검사한다.
- 입구, HUD, 로딩 화면과 마을 복귀 화면을 캡처해 확인했다. 사람이 마우스와 키보드로 플레이한 확인은 하지 않았다.
