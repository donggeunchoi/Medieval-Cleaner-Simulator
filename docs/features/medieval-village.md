버들나루는 청소 거점과 첫 의뢰 현장을 잇는 강변 마을로, 이 문서는 공간 배치와 VARCO 3D 에셋 제작 기준을 제안한다.

[기능 목차](README.md) · [환경](environment.md) · [현장 실측 도면](../../features/graphics/placement.md) · [의뢰서 데이터](quest-letters.md)

## 주인공의 초가지붕 집과 의뢰 게시판

[선택한 시안](home-board-thatch.png) · [Unity 배치 화면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/player-home-unity.png>)

Unity에서 `Assets/_Project/Scenes/TestScenes/PlayerHome_Test.unity`를 연다. 집과 게시판은 각각 움직일 수 있는 외관 프리팹이다. `Assets/_Project/Art/House/ThatchHome` 아래에 두 모델의 지붕과 본체 메시, 재질, 텍스처를 보관한다. 프리팹 원점은 바닥 중심이며 단위는 m다.

| 프리팹 | 폭 × 높이 × 깊이 | VARCO 3D 원본 작업 |
|---|---|---|
| ThatchHouse | 7.4 × 6.7 × 5.7 | `c7e44d82-8fb6-47ba-b566-d55640b9fa90` |
| NoticeBoard | 2.5 × 2.64 × 0.46 | `2d12ac33-8479-4542-be5a-d30e3a6548d4` |

집은 VARCO에서 분리한 시안을 사용했다. 게시판은 첨부 이미지에서 ImageGen으로 종이를 제거한 시안을 만들고 VARCO 3D로 모델링했다. 두 모델의 색상 텍스처는 2048×2048이다. 게시판에 보이는 세 장은 기존 `Features/UI/MedievalUI/Letters`의 ST-01, HM-01, WS-01을 각각 별도 오브젝트에 적용한 것이다. Scene 뷰에서 게시판 아래의 개별 의뢰서를 껐다 켜서 교체 위치를 확인한다.

## 초가지붕 집 실내

`Assets/_Project/Scenes/TestScenes/CottageInterior_Test.unity`는 현관에서 안쪽을 보는 독립 실내 씬이다. 방은 폭 6m, 깊이 4.5m, 높이 3m다. 현관 왼쪽에 청소 도구를 두고 러그를 따라 침대와 식탁 사이로 들어간다. 오른쪽 뒤편에는 외관의 굴뚝 방향에 맞춰 화덕과 장작을 놓았다. 외관에서 실내로 전환하는 동작은 후속 작업이다.

| VARCO 3D 가구 | 폭 × 깊이 × 높이(m) | 원본 작업 |
|---|---|---|
| Bed | 1.22 × 2.04 × 1.04 | `77008dad-8922-415c-a670-6d69aaa4b8f7` |
| Hearth | 1.82 × 0.79 × 2.88 | `c13febdf-0bfc-4245-87d8-273e39b2bb72` |
| Hutch | 1.25 × 0.49 × 1.94 | `f22c4af2-9497-4b5e-8ab2-b94133d5ec06` |

가구별 원본은 삼각형 25,000개와 2048×2048 색상 텍스처를 사용한다. Blender에서 제작한 나머지 구조와 소품을 함께 배치하고 Unity의 `Assets/_Project/Prefabs/Art/House/CottageInterior/CottageInterior.prefab`에 옮겼다. Scene 뷰에서 Ceiling, Front wall, Chandelier를 숨기면 전체 배치를 볼 수 있다. 벽걸이 직물, 창가 화분, 허브 다발, 구리 팬, 식탁 음식과 촛대를 추가했다. Unity에서 바닥과 벽, 식탁 등 15개 오브젝트에는 Blender의 재질과 조명을 구운 SunAndHearth.png를 적용했다. 배치를 바꾸면 그림자를 다시 구워야 한다. 전체 구도를 위해 씬의 Front wall 렌더러는 Shadows Only로 설정했다. 실내 시점에서는 On으로 바꾼다.

Unity 6000.4.0f1에서 씬을 다시 열어 하위 오브젝트 28개의 메시와 재질 참조를 확인했다. Blender에서 Unity로 좌표축을 바꾸면서 삼각형 순서를 반전해 표면이 보이도록 했다. 반경 0.30m 캡슐을 X=-0.96m에서 Z=-1.75m부터 1.20m까지 이동시켜 러그 통로가 비어 있음을 확인했다.

## 2단계 Unity 배치 결과

[조감도 원안](medieval-village-overview.png) · [Unity 카메라 캡처](medieval-village-blockout.png)

Unity 6000.4.0f1에서 `Assets/_Project/Scenes/TestScenes/Village_Test.unity`를 연다. Game 뷰의 Scale을 1×로 맞추고 Scene 뷰에서 건물과 길의 상위 오브젝트를 선택해 편집한다. 색상 재질은 `Assets/_Project/Art/VillageBlockout`에 있다.

아래 초안에서 조감도에 맞춰 광장 중심을 (37,31), 숙소를 (37,11), 마구간을 (12,16), 가정집을 (19,49), 북문을 (44,61)로 조정했다. 마구간은 북쪽으로 열었다. 각 건물의 좌표는 중심 기준이다. 도로 폭은 2.6~4m다.

씬 저장 후 다시 열어 반경 0.30m 캡슐로 마구간 북쪽 진입, 가정집 남쪽 진입, 숙소에서 광장 방향, 북문 통과, 나루터 진입을 검사했다. 다섯 구간 모두 충돌 없이 통과했다. 건물과 길은 기본 도형 434개로 구성했다. 실제 이동 시간과 도구 도달 검사는 플레이어 연결 후 진행한다. VARCO 3D 교체 시 각 건물의 중심과 출입구를 기준으로 삼는다.

## 첫 장면과 길 찾기

전쟁이 끝나고 장이 다시 서는 아침이다. 남쪽 숙소에서 문을 열면 햇빛을 받는 게시판이 보인다. 왼편에는 말발굽이 찍힌 흙길이 마구간으로 휘고, 오른편에는 물레바퀴가 지붕 사이로 보인다. 광장 우물은 길 한가운데서 살짝 비켜 놓아 게시판과 마차가 한 시야에 들어오게 한다.

첫 방문에는 게시판에서 마구간 의뢰를 받고 흙길을 따라간다. 안에서는 입구의 흙을 쓸어 밝은 나뭇결을 드러내고 안쪽 짚을 수레로 옮긴다. 출구에서 돌아보면 처음과 같은 각도로 깨끗해진 통로가 보인다. 정산 후 거점으로 복귀하면 다음 가정집의 파란 덧문이 게시판 너머에 보인다.

## 배치 초안

외곽 80×64m, 남서쪽을 원점으로 동쪽 +X, 북쪽 +Z. 좌표는 야외 길이 닿는 지점이다. 실내는 현장별 원점을 쓴다. 아래 도식에서 위는 북쪽이다.

```text
                  성곽 도시로 가는 고갯길
                            │
     가정집 ── 자수 골목 ── 목공소 ─── 물레방앗간 ≋
       │                    │               │    ≋
     담장길 ─── 우물 · 게시판 ── 도구점 ── 나무통 공방 ≋ 강
       │           │        │               │    ≋
    남문 마구간 ─ 마차터 ── 숙소 ── 장터 ── 나루터   ≋
       │
     남쪽 농로
```

| 장소 | 진입점 (X,Z) | 배치와 플레이 |
|---|---|---|
| 숙소와 마차터 | (40,18), (32,20) | 시작 시 북향. 짐칸은 게시판 쪽으로 열고 장비 교환 공간을 보행로 옆에 둔다. |
| 광장 | (36,32) | 18×16m. 게시판 (36,36), 우물 (31,32), 도구점 (45,32). 바닥의 밝은 판석을 거점 표식으로 쓴다. |
| 남문 마구간 | (18,18) | 낮고 긴 지붕과 편자 간판. 출입구 앞 흙길은 길 안내용이며 작업 경계는 문턱부터 보인다. |
| 가정집 | (18,44) | 빨랫줄 아래로 진입한다. 벤치 사이를 쓸고 탁자로 이동한 뒤 창틀을 선택 작업으로 발견하게 한다. |
| 자수방과 목공소 | (30,48), (46,48) | 천을 건 골목이 톱밥이 쌓인 작업 마당으로 이어진다. 같은 골조에 덧문과 차양을 달리한다. |
| 강변 | (64,48) → (64,32) → (64,16) | 상류 방앗간에서 나무통 공방을 지나 하류 나루터로 내려간다. 돌아올 때 장터 천막 사이로 마차가 보인다. |

광장과 마차터를 잇는 큰길은 폭 4m, 담장길은 2.5m로 잡는다. 마구간에서 가정집까지 담장길로 바로 갈 수 있다. 강변은 물레바퀴와 선착장이 양 끝에서 방향을 알려 준다. 북쪽 길은 성곽과 종탑을 원경에 보여 주고 초기 이동 경계는 닫힌 관문으로 표현한다.

## 제작 범위와 의뢰 연결

1. **첫 플레이 구간** — 숙소 앞, 게시판, 마차터와 마구간부터 만든다. 기존 ST-01의 흙 10단위와 짚 1개로 쓸기와 운반을 검증한다. 다음으로 HM-01 가정집을 열어 탁자 닦기와 쓰레기 2개, 선택 창틀 작업을 확인한다. 도구점은 초기에 외관과 접근 위치만 잡는다.
2. **마을 생활권** — 의뢰서 13 남문 마구간은 같은 건물에서 문간부터 안장걸이까지 진흙 발굽을 닦는 별도 의뢰로 쓴다. [64 골목 끝 자수방](embroidery-workshop.md)은 창 안쪽, [21 마을 목공소](village-carpentry.md)는 요람 모서리에 손이 닿도록 창 앞과 작업대 옆을 비운다.
3. **강변 확장** — [19 물레방앗간](water-mill.md)은 맷돌에서 문까지 마른 밀가루가 이어진다. 65 강변 나무통 공방은 대팻밥과 물기가 구분되도록 마른 목재와 젖은 돌바닥을 나눈다. [32 나루터 뱃사공 오두막](ferryman-cottage.md)은 창가의 갈대 솜과 창유리 그을음을 연달아 처리한다. [18 항구 생선 가판대](herring-quay.md)는 나루터 장터가 부두로 확장될 때 넣는다.
4. **다음 지역 예고** — [16 성문 필경소](gate-scriptorium.md)와 [22 성벽 망루](wall-watchtower.md)는 북쪽 관문 너머, 03 수도원 종탑은 언덕 위, 33 왕실 문장 공방은 성곽 도시 안에 둔다. 최초 마을에서 이들 건물의 실내 제작은 후속 단계로 둔다.

## VARCO 3D 제작 기준

마을의 건축 모듈과 입체 소품은 **VARCO 3D로 제작**한다. 한 번에 한 부품씩 만들고 Unity 프리팹으로 조립한다. 기준은 반양식화한 후기 중세 유럽 목조 건축, 밝은 회벽, 짙은 참나무, 붉은 기와, 채도가 낮은 파란 천이다. 평소 목재 얼룩은 약하게 표현하고 지울 수 있는 오염은 Unity에서 별도 표면으로 관리한다.

| 순서 | VARCO 3D 제작 대상 | 통과 기준 |
|---|---|---|
| 1 | 지붕 달린 의뢰 게시판 1점 | 종이 부착면이 평평하고 1인칭에서 기둥이 안내문을 가리지 않는다. 이 모델로 목재 색과 모서리 표현을 정한다. |
| 2 | 폭 2m 회벽 모듈, 기둥, 지붕 한쪽, 판자 바닥, 울타리 | 같은 벽 3개를 붙여 틈과 반복 무늬를 확인한다. 출입구는 기둥 사이 유효 폭 2m를 확보한다. |
| 3 | 여물통, 짚 묶음, 수거 수레, 우물, 장비 마차 | 옮길 짚과 고정 여물통을 각각 독립시킨다. 수거 수레와 장비 마차는 크기와 천막 유무로 구분한다. |
| 4 | 벤치, 탁자, 창틀, 덧문, 물레바퀴, 나무통 | 청소할 면을 평탄하게 맞춘다. 물레바퀴는 회전축 중심, 설치 소품은 바닥 중심에 피벗을 둔다. |

**게시판 시안용 프롬프트**

> A single freestanding late medieval village notice board, two thick dark oak posts, a small red clay tile gable roof, broad flat empty light oak backing, simple forged iron pegs. Hand-painted stylized 3D game prop, restrained wood grain, softly bevelled edges, readable silhouette. Three-quarter front view, full object visible, even daylight, plain background. No lettering, paper, dirt, ground, people or surrounding scenery.

Generate Image로 기준 시안을 잡고 Generate 3D로 입체화한다. 뒷면과 밑면을 확인한 뒤 필요하면 Remesh와 Texture 3D로 보정한다. 우선 한 부품을 Unity에 가져와 1m 기준 큐브와 크기를 맞춘다. 원본 시안, 생성 결과, 보정한 치수, Unity 적용 화면을 부품별로 함께 기록한다. 길과 문턱에는 단순한 충돌체를 쓰고 청소 접촉면은 장식 돌출부와 분리한다.

## 검증 계획과 기록

- [현장 도면](../../features/graphics/placement.md)의 마구간 8×8m, 가정집 8×7m와 눈높이 1.6m를 적용한다. 일반 통로 1.2m 이상, 들것 경로 2.4m 이상을 실제 충돌체 사이에서 잰다.
- Village_Test 씬에 단순 모형으로 길과 입구를 먼저 놓는다. 처음 플레이하는 사람이 안내 화살표 없이 숙소에서 게시판을 찾고 수락 후 15초 안에 마구간 문턱에 도달하는지 측정한다. 초과하면 길의 굴곡과 표지 시야부터 조절한다.
- 짚을 든 채 수레로 돌아서고, 두 벤치 사이에서 바닥에 도구를 대고, 창틀 양끝을 닦는다. 입구에서 같은 조명과 카메라로 작업 전후를 촬영한다. 카메라를 돌렸다 돌아와도 오염과 진척이 유지되어야 한다.
- 건축물은 고정 프리팹을 재사용한다. 먼지 효과는 [가시성·풀링 기준](visual-effects.md)에 따라 화면 밖에서 중지하고 청소 판정은 계속 처리한다.
- 기획 단계에서 현장 도면과 계약 목표, QuestLetters.csv 의뢰 11개의 장소를 대조했다. 야외 좌표와 이동 시간은 제안값이다. 모델별 제작 및 Unity 검증 결과는 각 장소의 기록을 참고한다.

## 농부의 집 외관

[농가 시안](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/client-house-farm.png>) · [정면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/farmhouse-front.png>) · [측면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/farmhouse-side.png>) · [마을 배치](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/farmhouse-village.png>)

VARCO 3D 작업 `bc511c95-1680-4f9b-92d4-5fb676ac1d0f`에서 만든 모델을 Blender로 변환해 `Assets/_Project/Prefabs/Art/House/Farmhouse/Farmhouse.prefab`으로 저장했다. 폭 8.4m, 높이 5.4m, 깊이 6.65m이며 삼각형 181,846개와 4096×4096 색상 텍스처를 사용한다. 본채, 창고, 문 앞 돌바닥에 Box Collider를 하나씩 배치했다.

Unity 6000.4.0f1에서 `Farmhouse_Test`의 정면과 측면을 촬영했다. `Village_Test`를 다시 열고 기존 Farmhouse가 비활성화된 자리 (7, 0, 48)에서 Farmhouse - VARCO가 길 쪽을 향하는 것을 확인했다. 두 씬은 Assets/_Project/Scenes에 있다. 시안의 발자국과 짚은 모델에서 생략됐다. 실내 진입, 오염 제거, 플레이 중 충돌 검증은 이번 외관 작업에 포함하지 않았다.

## 시장 빵집 방문

`Assets/_Project/Scenes/Main.unity`에 Village_Test의 마을을 배치하고 조감용 카메라를 Player 프리팹으로 교체했다. 현재 시작 위치는 [주인공의 집](first-morning.md)이다. 이전 빵집 시작 위치 (59.1, 0, 23.15)에서 Y축으로 180° 회전하면 입구 계단을 바라볼 수 있다. Main에서만 Market stall 3을 X 59에서 63으로 옮겨 입구까지 길을 비웠다. 문과 진열대에 빛이 들도록 방향광의 Y축 회전을 150°로 설정했다. Main의 Player 인스턴스에서만 BareGrip의 LeftHand와 RightHand를 비활성화했다. 공용 프리팹은 유지한다. 마을 테스트 씬과 Main의 배치는 별도로 관리된다.

### 빵집 문 열기와 첫 방문 시점

Main에서 Bakery 외관의 폭과 높이를 늘리고 뒤쪽을 연장해 Bakehouse 실내를 연결했다. 원본 프리팹과 테스트 씬은 유지한다. `Assets/_Project/Art/House/OpenBakery`의 OpenFacade와 EntryWall 메시 4개는 원본 외관과 실내 벽에서 출입구를 잘라 낸 버전이다. 계단과 문턱 높이는 0.23, 0.46, 0.68m다. 청소 대상은 BakeryInterior_Test에서 별도로 확인한다.

첫 아침 튜토리얼을 마치고 시장 빵집으로 이동한다. 닫힌 문을 향해 걸어가 2.35m 이내에서 문 중앙을 조준한다. E를 누르면 문이 안쪽으로 열리고 캐릭터가 판매대 앞까지 들어간다. 4.4초 동안 왼쪽과 오른쪽 통로를 둘러보고 정면을 바라본다. Space 또는 E를 다시 누르면 입장 후 남은 둘러보기를 생략한다. 문은 열린 상태로 유지되며 Main을 다시 로드하기 전까지 재생하지 않는다.

`Features/Environment/BakeryEntrance.cs`는 Main의 Bakery entrance에 연결된다. Door hinge 아래에 문짝과 장식을 배치했다. Shop viewpoint의 위치와 Y축 회전으로 실내 정지 위치와 정면을 조절한다. [왼쪽 천장에 보이던 나뭇잎 수정](../troubleshooting/bakery-ceiling-tree.md)

Unity 6000.6.11f1 임시 복사본에서 로비 버튼 이벤트, 시작 지점의 거리 제한, 문 앞 판정, 문 회전과 입장, 좌우 시점, 건너뛰기 상태에서의 정면 복귀와 이동 재개, 양쪽 방 및 시장 왕복을 검사했다. 에디터 SearchDatabase 예외가 있었으나 검사는 완료됐다. 지정 버전 6000.4.0f1과 실제 키 입력은 미검증이다.

OpenBakery/EntryWall0.asset에서 양쪽 통로 위 회벽을 들보보다 안쪽으로 조정했다. 입장 연출을 같은 경로로 다시 촬영해 [천장 경계의 깜빡임](../troubleshooting/bakery-ceiling-flicker.md)이 사라진 것을 확인했다. 청소 의뢰 현장이 쓰는 Bakehouse/Shell-0.asset에도 같은 조정을 적용하고, 천장 널과 들보 사이의 틈을 메웠다.

## 시장 빵집 외관

[첨부 시안](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/client-house-bakery.png>) · [정면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/bakery-front.png>) · [측면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/bakery-side.png>) · [판매대와 화덕](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/bakery-detail.png>) · [시장 배치](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/bakery-village.png>)

VARCO 3D 작업 `3113bc0c-0f9d-49ad-8d59-cd7bcba40f33`의 GLB를 Blender에서 변환하고 Unity 6000.4.0f1에서 `Assets/_Project/Prefabs/Art/House/Bakery/Bakery.prefab`으로 저장했다. 폭 8.4m, 높이 6.5m, 깊이 6.6m, 삼각형 185,152개, 4096×4096 색상 텍스처다. 본체와 화덕, 판매대 및 계단에 Box Collider 총 5개를 배치했다.

`Assets/_Project/Scenes/TestScenes/Bakery_Test.unity`에서 외관을 촬영했다. `Village_Test.unity`를 다시 열고 (58.5, 0, 11.25)의 Bakery - VARCO가 시장을 향하는지 확인했다. 가판대와 기존 건물 위치는 유지했다. 실내, 오염 제거 및 플레이 중 충돌 검증은 이번 외관 작업에 포함하지 않았다.

## 빵집 청소 실내

[전체 배치](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Bakery-Plan.png>) · [판매실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Bakery-Sales.png>) · [제빵실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Bakery-Ovens.png>) · [창고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Bakery-Store.png>)

Assets/_Project/Scenes/TestScenes/BakeryInterior_Test.unity에서 Play를 누른다. 10×8m 독립 실내이며 외관에서 자동으로 전환되지는 않는다. 입구에서 왼쪽은 제빵실, 오른쪽은 재료 창고이고 두 방 사이에도 통로가 있다. 우클릭을 유지하고 도구를 선택한 뒤 놓는다. 좌클릭을 유지해 빗자루로 먼지 5곳, 대걸레로 진흙 발자국 4곳, 작은 솔로 굳은 얼룩 5곳을 제거한다. 창문 4곳은 천이나 빈손으로 클릭 후 드래그하고, 쓰레기 10개는 빈손으로 클릭한다. 같은 실내와 청소 대상은 [작업 사이클](work-cycle.md)의 세 번째 의뢰로도 플레이한다. 쓰레기 인계는 별도 작업이다.

Assets/_Project/Art/House에 기존 ThatchHome, CottageInterior, Farmhouse, Bakery를 메타 파일과 함께 옮겼다. 현재 프리팹 `Assets/_Project/Prefabs/Art/House/Bakehouse/Bakehouse.prefab`은 Blender로 제작한 실내에 VARCO 3D 화덕, 진열장, 작업대를 결합한다. 모델당 30,000삼각형, 2048×2048 색상 텍스처다. Source~에 둔 GLB는 파일 탐색기에서 열며 Unity가 중복 임포트하지 않는다. Previews에 시안과 Unity 촬영 이미지를 저장한다.

Unity 6000.4.0f1 별도 검증 프로젝트의 Play 모드에서 플레이어, 빗자루 참조를 확인했다. 바닥 14곳과 창문 4곳의 중심 조준을 레이캐스트로 확인했다. 바닥 청소 메서드에 도구와 진행량을 전달해 잘못된 도구 차단, 부분 진행, 완료 후 비활성화를 확인했다. 실제 마우스 조작, 쓰레기 수거 및 전 구간 이동은 미검증이다. 촬영 때 플레이어를 숨겼고 배치도에서만 천장과 샹들리에를 숨겼다. 테스트 중 UnityEditor.Search.SearchDatabase 예외가 기록됐지만 검사는 완료됐다. 최종 프로젝트의 짧은 경로 일괄 임포트는 예외 없이 종료됐다.

## 남문 마구간 · 범인은 발굽이 넷

[마구간 전경](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Stable-Entry.png>) · [청소 전](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Stable-Hooves.png>) · [청소 후](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Stable-FloorClean.png>)

QuestLetters.csv 13번의 1단계 대걸레 의뢰를 위한 독립 테스트 공간이다. Assets/_Project/Scenes/TestScenes/SouthStable_Test.unity에서 Play 후 우클릭으로 대걸레를 선택한다. 문간에서 안장걸이까지 이어진 여섯 묶음을 2.5m 안에서 차례로 조준하고 왼쪽 버튼을 누르고 있으면 한 묶음당 약 2초에 사라진다. 짚과 말은 청소 대상이 아니다. 마을에서의 진입, 의뢰 수락과 보상 지급, 말 애니메이션은 포함하지 않았다.

Blender로 8×8m 규모의 목조 말 칸, 여물통, 건초 더미, 안장 보관실을 제작했다. VARCO 3D 망아지(ba9f5ef8-7bd5-47e8-85c3-52a38b70a392)와 안장걸이(1ecd9f00-4e74-436b-bd2e-cc0de8f7b475)는 각각 삼각형 45,000개, 2K 색상 텍스처를 쓴다. Assets/_Project/Prefabs/Art/House/Stable/SouthStable.prefab이 실내 프리팹이다. Source~ 폴더에 원본 GLB, Previews에 Unity 촬영본을 저장했다.

Unity 6000.4.0f1 별도 검증 프로젝트의 Play 모드에서 기존 ToolWheel.CleanFloor를 호출해 조준과 제거를 검사했다. 빗자루와 솔은 지우지 못했고 대걸레로 중간 진행 후 재개하여 6/6을 지웠다. 수동 입력은 미검증이다. 검증 중 UnityEditor.Search.SearchDatabase 예외가 기록됐으나 최종 프로젝트의 일괄 임포트는 예외 없이 종료됐다.

## 수도원 종탑 · 종은 한 번만 울릴 것

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BellTower-Exterior.png>) · [1층](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BellTower-Hall.png>) · [계단](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BellTower-Landing.png>) · [종루](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BellTower-Belfry.png>) · [둥지](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/BellTower-Nest.png>)

QuestLetters.csv 03번의 건축 및 가구 시안이다. Assets/_Project/Scenes에서 BellTower_Test는 외관, BellTowerInterior_Test는 플레이어가 있는 실내다. 두 씬 간 자동 이동은 없다. 1층 입구 왼쪽에서 올라가며 단높이 0.17m, 깊이 0.4m, 폭 1.8m인 목재 계단을 12단씩 여섯 구간으로 배치했다. 최상층 바닥은 12.24m에 있다. 동쪽 창턱에 둥지와 알 두 개를 두었다. 오염과 청소 판정은 별도 팀 작업이며 종과 밧줄은 정적인 소품이다.

Assets/_Project/Prefabs/Art/House/BellTower에 AbbeyTower 및 Belfry 프리팹을 저장했다. VARCO 3D 원본은 Abbey.glb(499133bf-b998-4198-be92-2687b0327721, 95,000삼각형, 4K), Bell.glb(117fcc0e-9b35-4582-aa79-44cc9bd38ac4, 35,000삼각형, 2K)다.

Unity 6000.4.0f1 별도 검증 프로젝트에서 Play 모드로 CharacterController.Move를 호출해 1층에서 최상층까지 왕복하고 FloorDirt가 0개임을 확인했다. 수동 입력은 미검증이다. UnityEditor.Search.SearchDatabase 예외가 검증 중 기록됐으나 왕복 및 캡처를 완료했고 최종 프로젝트 임포트는 정상 종료했다.

## 통합 검증

기준 커밋 `042413c`의 플레이어 프리팹과 함께 Unity 6000.4.0f1에서 테스트 씬 9개를 열었다. 빌드 목록 제외 여부와 프리팹, 스크립트, 메시 및 재질 참조를 확인했다. 빵집 바닥 14곳과 마구간 6곳의 도구 불일치 차단, 부분 진행 및 제거를 확인했다. 종탑은 Play 모드에서 CharacterController로 72단 왕복을 확인했다. 제작 중 기록된 검색 인덱스 예외는 이번 통합 검사에서 재현되지 않았다. 수동 입력과 씬 간 자동 전환은 검증 범위에 포함하지 않았다.

`Assets/_Project/Art/House/Source~`에는 GLB 원본을 보관한다. 로컬 사용자 경로가 담긴 Blender 작업 파일은 공개 저장소에서 제외했다.

## 종탑 계단 통행

테스트 씬과 03번 의뢰 현장이 공유하는 Belfry 프리팹의 최상층 바닥과 난간을 조정했다. 플레이어 설정과 오염 배치는 유지했다. Unity Play 모드에서 실제 의뢰 프리팹과 테스트 씬을 합해 108회 왕복했고 머리 충돌 없이 1층에 도착했다. [재현 조건과 검증 절차](../troubleshooting/belfry-stair-clearance.md)
