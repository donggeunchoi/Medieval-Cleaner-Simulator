의뢰 18번(청어 세 마리의 행방)의 현장인 항구 생선 가판대의 부두, 가판대, 상판의 비늘과 노을 하늘을 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [의뢰 오염](quest-stains.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[전체 모습](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Overview.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Entry.png>) · [장터](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Market.png>) · [다리](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Bridge.png>) · [마을 문](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-VillageGate.png>) · [조개 가판대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-ShellStall.png>) · [게 가판대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-CrabStall.png>) · [건어물 가판대](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-DriedFishStall.png>) · [하역장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-LandingYard.png>) · [상판](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Top.png>) · [고양이](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/HerringQuay-Cats.png>) · [플레이 영상](media/harbor-walkthrough.mp4)

## 현장

노을이 지는 부두 위에 가판대 네 개가 있다. 가운데가 생선 장수 넬의 청어 가판대이고, 상판 아래에는 청어를 먹은 고양이 세 마리가 잔다. 부두는 폭 23.5m, 깊이 17.4m이며 밧줄 울타리 안에서만 걷는다. 남쪽에서 넬의 가판대를 보고 시작한다. 북동쪽의 나무다리는 마을 석축까지 약 16m 이어진다.

| 구역 | 오염과 도구 | 수 |
|---|---|---:|
| 넬의 청어 가판대 | 비늘 3곳은 작은 솔 | 3 |
| 조개 가판대(북서) | 소금기 2곳은 작은 천, 비늘은 작은 솔, 물기는 대걸레 | 4 |
| 게 가판대(동) | 비늘 2곳은 작은 솔, 소금기는 작은 천, 물기는 대걸레 | 4 |
| 건어물 가판대(서) | 소금기 2곳은 작은 천, 비늘은 작은 솔, 진흙 발자국은 대걸레 | 4 |
| 하역장(남동) | 물기 2곳과 흙탕물은 대걸레, 비늘 3곳과 이끼는 작은 솔 | 7 |
| 다리 | 진흙 발자국 2곳은 대걸레, 이끼 2곳과 새똥 3곳은 작은 솔 | 7 |

오염 29곳과 맨손으로 줍는 깨진 그릇 10개가 있다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다. 고양이와 청어, 배와 마을은 움직이지 않는 배경이다.

- 마을 문 앞 약 4m에 보이지 않는 벽(`Invisible walls/Village barrier`)이 있다. 다리 위를 11m쯤 걸으며 마을을 볼 수 있지만 들어갈 수는 없다.
- 울타리와 다리 난간에도 높이 6m의 보이지 않는 벽을 세웠다. 이전 충돌체는 1m라 1.2m 점프로 넘을 수 있었다. [해결 기록](../troubleshooting/harbor-fence-jump.md)
- 다리는 가운데가 솟은 모양이고 부두(높이 0)에서 마을 석축(0.94m)으로 올라간다. 보행면은 `Bridge walk` 메시 충돌체다.
- [패럴랙스 예제](https://lee-bh.github.io/18-10-parallax-1/)의 창문 구도를 참고해 말뚝과 밧줄, 가판대, 범선, 석조 탑과 마을을 거리별로 배치했다. 걸어 다니면 가까운 것일수록 크게 움직여 보인다.
- 하늘, 안개, 환경광은 씬 설정이라 현장 프리팹만 옮기면 사라진다. `FieldAtmosphere.cs`가 입장한 동안만 노을을 적용하고, 떠날 때 마을의 설정과 햇빛을 되돌린다. 색과 안개 거리는 `HerringQuayField.prefab`에서 조정한다.
- 야외 현장이라 Main과 WorkCycle_Test에서는 버들나루 마을에서 1.5km 떨어진 곳에 둔다. 카메라가 그리는 거리(1km)보다 멀어 서로 보이지 않는다. 다리가 닿는 곳은 이 현장 안의 배경 마을이다.

## 에셋

| 위치 | 용도 |
|---|---|
| Prefabs/Art/House/HerringQuay/HerringQuay | 부두, 가판대, 배경, 충돌체 |
| Prefabs/Quest/HerringQuayField | 입장 위치, 노을 햇빛과 하늘을 더한 의뢰 현장 |
| Art/House/HerringQuay | 부두와 배경의 메시, 재질, 하늘 셰이더 |
| Art/House/FishStall | 판매대(Counter), 청어(Catch), 고양이(Tabby)의 메시와 텍스처 |

새 가판대 세 개는 넬의 가판대와 기둥, 천막, 판매대 메시를 공유하고 재질, 간판, 진열품을 달리했다.

판매대, 청어, 고양이는 VARCO 3D로 생성했다. 고양이 세 마리는 메시를 공유하고 색과 방향을 달리했다. 박공지붕, 천막, 황동 저울, 그물, 바구니, 부두, 다리, 마을 문, 하역장, 진열품, 배와 마을은 Blender로 제작했다. 원본 GLB와 Blender 파일은 Art/House/Source~에 있다.

18번은 야외 작업 현장이므로 공통 패럴랙스 배경을 배치하지 않는다. 부두 수면은 원본 프리팹의 바다 재질을 사용한다. 배경 연결을 해제한 뒤 의뢰 프리팹이 공통 배경 추가 전 버전과 일치하는지 확인했다.

## 검증 방법

1. `Scenes/TestScenes/HerringQuay_Test`에서 Play한다. 노을 진 항구와 가판대 네 개가 보이고 ‘남은 오염 39 / 39’가 표시된다. 왼쪽 위 지도에서 다리가 오른쪽 위에 있다.
2. 우클릭을 유지해 도구를 고르고 오염을 조준해 좌클릭을 유지한다. 비늘·이끼·새똥은 작은 솔, 상판의 소금기는 작은 천, 물기와 진흙은 대걸레로만 지워진다.
3. 부두 북동쪽 등불 사이로 다리에 올라 마을 쪽으로 계속 걷는다. 마을 문 약 4m 앞에서 멈추고, 점프해도 넘어가거나 난간 밖으로 나갈 수 없다.
4. 29곳을 모두 닦고 깨진 그릇 10개를 주우면 ‘오염 제거 완료’가 표시된다.
5. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 18번을 수락한다. 노을 진 부두로 이동하고 왼쪽 위 지도에 도면이 나온다. 모두 닦고 E를 누르면 은화 25닢을 받고, 마을의 하늘과 햇빛이 원래대로 돌아온다.

Test Runner의 EditMode에서 HerringQuayTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-23, Unity 6000.4.0f1.

- 먼저 만든 맑은 낮 버전(FishStall_Test) 대신 노을 버전을 의뢰 현장으로 채택했다. 낮 버전의 씬과 전용 메시는 포함하지 않았다.
- Main과 WorkCycle_Test에 일곱 번째 현장으로 연결하고, 로딩 화면에 18번 문장과 `FishQuayA/B.jpg`를 등록했다.
- HUD의 장소 이름이 ‘항구 생선’까지만 보였다. `Location.prefab`의 이름 글자를 칸을 넘칠 때만 34에서 24까지 줄이도록 바꿨다. 짧은 이름의 크기는 그대로다.
- EditMode 전체 246건 통과. 244건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다.
- HerringQuayTests는 3곳을 걸어서 조준할 수 있는지, 작은 솔로만 지워지는지, 장소 이름이 잘리지 않는지, 마을에서 보이지 않는 거리인지 검사한다.
- 입구, HUD, 로딩 화면과 마을 복귀 화면을 캡처해 확인했다. 사람이 마우스와 키보드로 플레이한 확인은 하지 않았다.

### 부두 확장과 마을 다리

2026-12-24, Unity 6000.4.0f1과 Blender 5.1.

- 개발자 요청으로 부두를 12×9.6m에서 23.5×17.4m로 넓히고 조개·게·건어물 가판대를 실제로 세웠다. 청소 대상은 3곳에서 29곳으로 늘었다.
- 섬처럼 떨어져 있던 부두를 마을과 다리로 잇고, 마을 문 앞에 보이지 않는 벽을 두었다. 다리와 겹치는 배 두 척은 옆으로 옮기고, 석축 끝의 말뚝 두 개와 옛 울타리에 묶였던 밧줄을 치웠다.
- 의뢰서 본문이 ‘비늘만’ 닦으라고 해서 새 구역에 맞게 본문과 목표를 고쳤다. 개발자 요청으로 보상도 은화 17닢에서 25닢으로 올렸다. 별 1개 의뢰의 최고액(22닢)과 별 2개의 최저액(26닢) 사이로 정했다. 난이도(별 1개)와 10 XP는 그대로다.
- 지도 도면 메시는 아래쪽이 +y다. 처음에 좌표를 그대로 넣어 다리가 남쪽에 그려졌다. HerringQuayTests에 방향 검사를 추가했다. [해결 기록](../troubleshooting/harbor-map-upside-down.md)
- 로딩 화면의 `FishQuayA.jpg`를 넓어진 장터 모습으로 바꿨다. 고양이와 상판을 담은 `FishQuayB.jpg`는 그대로다.
- 예전 미리보기 중 Front, East, Pier, Window는 확장 전 모습이다.
- EditMode 전체 267건 통과. 265건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다. 의뢰서 목표 수가 늘어 `EconomyManagersTests`의 기대값을 26에서 28로 고쳤다.
- 플레이 영상은 테스트 코드로 이동과 청소를 재생해 찍었다. 플레이어를 마을 쪽으로 계속 밀었을 때 투명 벽 앞(z 15.65)에서 멈췄다. 사람이 마우스와 키보드로 플레이한 확인은 하지 않았다.
