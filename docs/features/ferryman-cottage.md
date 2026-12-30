의뢰 32번(두 사람 몫의 불빛)의 현장인 나루터 뱃사공 오두막의 건물, 두 층 일곱 방의 가구, 강가 밤 풍경, 창유리 그을음과 갈대 솜 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [별 2개 의뢰 오염](two-star-quests.md) · [바닥 오염](dirt.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Exterior.png>) · [부엌](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Kitchen.png>) · [생선 창고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Store.png>) · [배 작업장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Boats.png>) · [등불 방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Lantern.png>) · [닦기 전 창](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Window.png>) · [닦은 창](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-WindowClean.png>) · [침실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Bedroom.png>) · [1층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Plan1.png>) · [2층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Ferryman-Plan2.png>)

## 현장

뱃사공 로완은 강 건너에 사는 아내와 밤마다 창에 등불을 걸어 신호를 주고받는다. 창마다 갈대 솜이 쌓이고 유리 안쪽에 그을음이 끼어 불빛이 건너가지 않는다. 유리를 닦으면 강 건너 아내의 집에 켜진 등불 두 개가 보인다. 식탁과 침대, 흔들의자는 두 사람 몫으로 두었다.

폭 28m, 깊이 20m의 2층집이고 바닥은 두 층을 합쳐 1,120㎡다. 층 높이는 4.4m, 천장은 4.1m다. 오래 청소하는 현장으로 기획해 지금까지의 현장 가운데 가장 넓다.

| 층 | 방 | 크기 | 주요 가구 |
|---|---|---|---|
| 1층 | 부엌과 현관 | 17×12m | 화덕, 두 사람 몫의 식탁, 그릇장, 뱃삯 책상, 계단 |
| 1층 | 생선 창고 | 17×8m | 훈제 걸이 3, 생선 통 3, 그물 건조대 |
| 1층 | 배 작업장 | 11×20m | 받침대에 올린 나룻배 2, 노 걸이 2, 강으로 나가는 배 문 |
| 2층 | 계단 홀 | 18×11m | 책상, 그물 건조대 2, 노 걸이, 옷장 |
| 2층 | 등불 방 | 18×9m | 신호 등불 2, 강을 보는 흔들의자 2, 강 지도 책상, 창 3 |
| 2층 | 그물 다락 | 10×8m | 그물 건조대 3, 갈대 묶음, 생선 통 |
| 2층 | 침실 | 10×12m | 둘이 쓰는 침대, 옷장, 신호 등불, 창 1 |

치울 곳은 오염 80곳과 맨손으로 줍는 잡동사니 20개다. 오염은 1층에 29곳, 2층에 51곳이 있다.

| 도구 | 곳 | 대상 |
|---|---:|---|
| 빗자루 | 41 | 창턱과 바닥의 갈대 솜, 먼지, 대팻밥, 톱밥, 재, 지푸라기, 낙엽, 거미줄 |
| 대걸레 | 9 | 진흙 발자국, 강물, 엎지른 음식과 포도주 |
| 작은 솔 | 10 | 생선 비늘, 이끼, 촛농, 녹, 눌어붙은 죽 |
| 작은 천 | 5 | 기름, 타르, 등불 그을음, 손자국 |
| 작은 천(유리) | 15 | 강을 보는 창 다섯 곳, 한 곳에 세 칸 |

- 기존 오염 프리팹만 쓴다. 갈대 솜은 ReedFluff_A·B, 유리는 SootyGlass_A이고 판정 상자만 납 격자보다 방 쪽으로 13cm 당겼다. 새 오염 종류는 더하지 않았다.
- 갈대 솜이 놓이도록 창턱을 방 안쪽으로 65cm 냈다.
- 의뢰서의 목표를 두 개에서 다섯 개로 늘렸다. 사연, 결말, 보상(은화 28닢, 경험치 20)은 그대로다.
- 계단은 단마다 충돌 상자를 두고 난간은 기울인 상자로 막았다. 지도는 [성벽 망루](wall-watchtower.md)와 같은 층별 도면이다.
- 밤하늘은 성벽 망루의 M_MoonSky를 함께 쓴다. 강, 나루, 갈대밭, 건너편 마을은 현장 프리팹에 들어 있다.
- 강을 향한 창 다섯 곳에서는 아래의 창밖 패럴랙스가 보인다.
- 창밖으로 먼 곳이 보이므로 Main과 WorkCycle_Test에서 다른 현장과 떨어진 자리(부두에서 서쪽 1,800m)에 두었다. 1,200m 자리에는 64번 자수방이 있다.
- 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다. 방마다 메시를 나눠 화면 밖의 방은 그리지 않는다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/FerrymanCottage/FerrymanCottageInterior | 두 층의 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/FerrymanCottage/FerrymanCottage | 오두막 외관 |
| Prefabs/Quest/FerrymanCottageField | 실내에 오염, 달빛, 강 풍경, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/FerrymanCottage에, 외관 원본 GLB는 Art/House/Source~에 있다. 플로우 `5cb48016-491f-4518-bcd5-e0f6793deaa3`에서 이미지 16장(320포인트)과 모델 16개(3,200포인트)를 만들었다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| FerryHouse | 오두막 외관 | 8.3×9.5×6.7m | 95,000 | 4096 | `bafab9b0-1e20-4c96-9864-192f45fc4085` |
| RowBoat | 받침대에 올린 나룻배 | 3.7×1.9×1.8m | 35,000 | 2048 | `c5fed8bb-7217-457d-a74f-d850a9a1ec45` |
| BoxBed | 둘이 쓰는 침대 | 2.5×2.3×2.7m | 35,000 | 2048 | `34e96c86-cde4-4199-b131-abb7810c2d18` |
| CookHearth | 부엌 화덕 | 3.0×3.2×1.8m | 35,000 | 2048 | `a9e5041a-01a2-4317-8000-8b61e6c94f1c` |
| SupperTable | 두 사람 몫의 식탁 | 2.3×1.4×2.1m | 30,000 | 2048 | `bc84ba75-2d1f-4097-9626-4fcdc88ba3e4` |
| NetRack | 그물 건조대 | 2.3×2.3×1.1m | 35,000 | 2048 | `e2eaf4c9-1fab-4bcc-a785-16947bbfc169` |
| OarRack | 노 걸이 | 2.0×2.3×0.8m | 25,000 | 2048 | `1fe45be9-a2d0-4dc5-b53f-ff78b7cfe4c1` |
| FishBarrels | 생선 통과 상자 | 1.7×1.0×1.6m | 28,000 | 2048 | `5025bc6c-fc17-4ed4-abc2-d7cc28aeafb7` |
| SmokeRack | 훈제 생선 걸이 | 2.0×2.2×1.2m | 30,000 | 2048 | `03376ccc-83e5-4cb9-8946-cd6c82e4431f` |
| SignalLantern | 신호 등불 두 개를 올린 탁자 | 1.2×1.6×0.7m | 28,000 | 2048 | `b5451a76-eb4c-485b-8ff4-6ff87496d3f8` |
| FerryDesk | 뱃삯 장부 책상 | 1.5×1.3×1.0m | 30,000 | 2048 | `5cbe44b2-9f68-4d0d-b8a5-02b13a992709` |
| CrockeryCupboard | 그릇장 | 2.0×2.5×0.6m | 35,000 | 2048 | `b65a0af1-43a9-403f-afca-e628d1f7331c` |
| CloakWardrobe | 외투 옷장 | 1.2×2.2×1.6m | 28,000 | 2048 | `1783f771-1a77-4ba7-aea0-76ba7c6ebff7` |
| RopeAnchor | 밧줄과 닻 | 1.3×0.9×1.4m | 28,000 | 2048 | `21811586-943a-4bfc-b4ec-dd695567e099` |
| ReedBundles | 갈대 묶음 | 1.1×1.4×1.6m | 28,000 | 2048 | `9783f48a-3c13-4a80-8220-b415b5ffc894` |
| RockingChair | 흔들의자 | 0.9×1.2×1.0m | 25,000 | 2048 | `a6aacc91-b11b-40e0-9de4-318464df4630` |

생성 모델은 Blender에서 비틀림과 방향, 크기를 맞췄다. 침대는 생성된 이불에 구멍이 있어 조각보 이불(SM_BedQuilt)을 따로 만들어 덮었다. 벽, 바닥, 천장, 계단, 창과 납 격자, 덧문, 배 문, 등불, 매단 그물, 벽걸이, 깔개, 물통, 통발, 궤짝, 강 풍경은 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower와 성벽 망루의 재질을 함께 쓴다.

## 강을 향한 창에서 보이는 풍경

1층 생선 창고 창과 2층 등불 방의 창 세 곳, 침실 창은 같은 강 건너 집을 바라본다. `FerrymanCottageField.prefab`의 `River window parallax`는 창 다섯 곳과 1층 배 작업장 북쪽 양개문 아래 틈을 메시 하나로 그린다. 창 부분의 삼각형 10개는 기존 유리 15칸 뒤에 있고, 문 아래의 삼각형 4개는 마지막 바닥 돌과 문짝 사이로 보이는 강가를 그린다. [문 아래 배경과 확인 방법](../troubleshooting/ferryman-boat-door-gap.md)

기존 웹 시안의 강둑·버드나무, 마을·등불, 구릉·하늘 이미지 세 장을 유리창과 판자 틈이 공유한다. `WindowParallax.shader`는 오두막을 둘러싼 세 원통에 카메라 시선을 투영한다. 북쪽 가운데 창에서 각 원통까지의 거리는 20m, 50m, 250m다. 두 층의 여섯 방에 있는 셔터는 기존 벽 모델의 `ShutterGlow` 재질 슬롯에 층별 파생 재질을 할당한다. 두 재질은 `M_WindowParallax.mat`에서 텍스처를 상속하고 원점의 높이만 다르게 보정한다. 판자의 폭과 위치가 틈으로 보이는 풍경을 결정한다. 전용 카메라나 프레임별 스크립트를 사용하지 않는다.

**직접 확인** — `FerrymanCottageInterior_Test`에서 1층 현관의 판자 창을 바라보고 좌우로 조금 걷는다. 틈 위로 하늘이, 아래로 강둑과 수면이 비친다. 생선 창고와 2층 등불 방의 유리는 작은 천으로 닦는다. 가까운 강둑은 먼 언덕보다 더 많이 움직이고, 2층에서는 강 건너 집의 두 등불이 보인다.

Unity에서 1층 현관 셔터를 같은 위치에서 [변경 전후로 촬영했다](ferryman-shutter-parallax.jpg). 유리 15칸은 오염 렌더러를 켜고 실제 닦기 처리를 적용했다. 로컬 X=-5.5m, Z=7.8m, 수평 시선과 세로 시야각 57°로 고정한 [1층·2층 비교](ferryman-window-floors.jpg)에서 눈높이는 각각 1.68m, 6.08m다. 유리를 완전히 닦은 뒤와 렌더러를 끈 뒤의 중앙 창 영역 RGB 차이는 채널당 평균 0.02/255, 최대 1/255였다. 여섯 방의 재질·원점과 부분적으로 닦은 유리의 무색 투명도를 검사하는 회귀 테스트 두 건을 에디터에서 실행해 통과했다. [유리의 푸른 막 해결 기록](../troubleshooting/ferryman-window-blue-tint.md)

## 게시판

32번 의뢰서는 HUD에 가려지는 맨 왼쪽 아래에 있었다. 종이를 83%로 줄여 여섯 열로 놓고 32번을 오른쪽 아래로 옮겼다. [해결 기록](../troubleshooting/board-letter-behind-hud.md)

## 검증 방법

1. `Scenes/TestScenes/FerrymanCottageInterior_Test`에서 Play한다. 현관문 안에서 부엌을 보고 시작하며 ‘남은 오염 100 / 100’이 표시된다.
2. 문 옆 진흙은 대걸레, 화덕 앞의 재는 빗자루로 지운다. 다른 도구로는 지워지지 않는다.
3. 서쪽 계단으로 2층에 오르면 왼쪽 위 지도의 층 표시가 2F로 바뀐다.
4. 등불 방에서 창턱의 갈대 솜을 빗자루로 쓴다. 작은 천으로 유리를 좌클릭하고 누른 채 문질러 닦으면 강 건너 집의 등불 두 개가 보인다.
5. 두 층의 100곳을 모두 치우면 ‘오염 제거 완료’가 표시된다.
6. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 32번을 수락한다. 오두막으로 이동하고, 모두 치운 뒤 E를 누르면 은화 28닢을 받는다.
7. `FerrymanCottage_Test`에서 외관을 본다.

Test Runner의 EditMode에서 FerrymanCottageTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다. 현관에서 걸어서 오염 80곳을 모두 조준할 수 있는지와 가구가 서로 파고들지 않는지도 확인한다.

## 작업 기록

2026-12-24 최신 main(#54까지 병합된 6d1a9f7)에서 시작했다. Unity 6000.4.0f1에서 EditMode 테스트 275건이 모두 통과했다. 273건은 배치 모드, 화면 포커스가 필요한 도구 구매와 상인 대화 2건은 창 모드로 돌렸다. 걸어서 갈 수 있는 자리 검사를 두 층 모두에 적용했고, 그 과정에서 통발에 막힌 다락 거미줄과 갈대 묶음 뒤 이끼의 자리를 정리했다. 마우스와 키보드로 처음부터 끝까지 플레이한 확인, 183곳을 모두 치우는 시간, 프레임률은 아직 재지 않았다.

같은 날 진행 중이던 64번 [골목 끝 자수방](embroidery-workshop.md) 브랜치(560dd1b)를 합쳤다. 두 현장을 Main과 WorkCycle_Test에 함께 연결해 현장은 열 곳, 게시판 의뢰서는 11장이다. 합친 버전에서 EditMode 테스트 283건이 모두 통과했다. 281건은 배치 모드, 2건은 창 모드로 돌렸다.

### 생선 창고 통로와 부엌 양탄자

`FerrymanCottageInterior.prefab`의 훈제 걸이 A와 B를 충돌체와 함께 옮겼다. `FerrymanCottageField.prefab`의 쏟은 음식은 양탄자 오른쪽 마룻바닥으로 옮겼다. `FerrymanCottageTests`에서 찬장 옆 쓰레기까지 왕복하고 두 걸이 사이를 통과한다. [통로 및 양탄자 검사](../troubleshooting/ferryman-aisles-and-rug.md)

FirstPersonPlayer.Move에서 충돌체 비활성 중 이동을 생략한다. 오두막 청소와 계단 이동, 상점 보행, 키보드 복귀 재검증 통과. [비활성 컨트롤러 오류](../troubleshooting/player-inactive-controller.md)
