의뢰 16번(한 줄짜리 왕명)의 현장인 성문 필경소의 건물, 가구, 잉크 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [잉크 오염](quest-stains.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Scriptorium-Exterior.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Scriptorium-Entry.png>) · [창가 책상](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Scriptorium-Desk.png>) · [책장 쪽](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Scriptorium-East.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Scriptorium-Plan.png>) · [로딩 화면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Scriptorium-Loading.png>)

## 현장

필경사 이보가 왕명을 베끼다 소매로 잉크병을 쳤다. 가운데 창 앞 책상에 넘어진 잉크병과 살려 낸 양피지가 있다. 성문 위층이라는 점은 쇠창살을 올리는 도르래와 바닥으로 내려가는 사슬로 보여 준다.

실내는 폭 9m, 깊이 7m, 높이 3.9m다. 남쪽 문 앞에서 북쪽 창을 보고 시작한다.

| 잉크 | 곳 | 프리팹 |
|---|---:|---|
| 창가 책상 위 | 4 | InkSpill_A, B |
| 필사 책상 위 | 2 | InkSpill_A, B |
| 바닥(창가 책상 앞, 도르래 옆, 잉크 통 옆) | 3 | InkSpill_C |
| 왼쪽 창턱 아래 벽 | 1 | InkSpill_D |

모두 작은 천으로만 닦인다. 의뢰서의 목표는 창가 책상이고 나머지 6곳은 2026-12-23 개발자 요청(잉크를 여기저기 배치)에 따라 더했다. 10곳을 모두 닦아야 완료된다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/GateScriptorium/GateScriptorium | 실내 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/GateScriptorium/ScribeGatehouse | 성문 외관. 폭 15m, 높이 14.9m, 깊이 8m |
| Prefabs/Quest/ScriptoriumField | 실내에 잉크와 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/GateScriptorium에, 원본 GLB는 Art/House/Source~에 있다.

| VARCO 3D 모델 | 크기(폭×높이×깊이 m) | 삼각형 | 텍스처 | 원본 작업 |
|---|---|---:|---|---|
| Gatehouse | 15.0×14.89×7.99 | 95,000 | 4K | `ba2d3a5b-44b2-466a-882a-e779f00d4420` |
| WritingTable | 2.05×0.8×0.95 | 19,999 | 2K | `4313109b-6a5c-449c-8b4e-f2b255a70fbd` |
| Lectern | 0.87×1.3×1.01 | 20,000 | 2K | `402d908a-240e-43ca-a607-2ab41ae17c44` |
| Bookcase | 1.36×2.3×0.51 | 30,000 | 2K | `73445dc9-a32c-43a0-9ba4-8d0408c0d0fb` |
| Chair | 0.72×1.25×0.75 | 19,999 | 2K | `7158e780-2eaa-493f-a92d-d94b7ba85567` |
| Window | 1.61×2.48×0.43 | 26,370 | 2K | `11cbcbe2-e9e2-4cc9-a23c-c5956896bed2` |
| Door | 2.24×2.6×0.41 | 20,000 | 2K | `f5771f41-c604-4ebc-a663-d9bc25b1e094` |

- 창 모델은 오른쪽 돌 테두리와 쐐기돌 없이 생성되어 Blender에서 왼쪽을 대칭 복제하고 쐐기돌을 만들어 채웠다. 책상은 다리와 모서리를 그대로 두고 가운데만 늘렸다. 문과 필사대는 약 15° 비틀린 각도를 바로잡았다.
- 돌벽, 바닥, 들보, 도르래, 잉크 통, 책상 소품, 건조 중인 양피지, 등불, 깃발과 InkSpill_C·D는 치수를 맞춰야 해서 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/GateScriptoriumInterior_Test`에서 Play한다. 정면에 창 세 개와 책상이 보이고 ‘남은 오염 20 / 20’이 표시된다.
2. 우클릭을 유지해 작은 천을 고르고 창가 책상의 잉크를 조준해 좌클릭을 유지한다. 한 곳이 약 2초 뒤 사라진다. 빗자루, 대걸레, 작은 솔로는 지워지지 않는다.
3. 필사 책상 2곳, 바닥 3곳, 왼쪽 창턱 아래 벽 1곳까지 닦고 바닥의 잡동사니 10개를 주우면 ‘오염 제거 완료’가 표시된다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 16번을 수락한다. 필경소 사진이 있는 로딩 화면을 지나 필경소에 도착하고, 왼쪽 위 지도에 도면과 남은 잉크가 나온다. 모두 닦고 E를 누르면 은화 18닢과 경험치 10을 받는다.
5. `GateScriptorium_Test`에서 성문 외관을 본다.

Test Runner의 EditMode에서 GateScriptoriumTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-23, Unity 6000.4.0f1 배치 모드. 최신 main을 합친 상태에서 검사했다.

- EditMode 전체 126건 통과, 실패·건너뜀 0건. 시간을 줄이려고 프로젝트 사본으로 세 묶음을 나눠 돌렸고 테스트 클래스 23개가 모두 포함됐다.
- GateScriptoriumTests가 입구에서 걸어서 닿는 자리만 골라 잉크 10곳을 모두 조준할 수 있는지, 작은 천으로만 닦이는지, 두 테스트 씬이 빌드 목록에 없는지 확인한다.
- WorkCycleTests가 16번의 수락, 청소, 은화 18닢 지급, 복귀, 재수락을 확인한다.
- 실내 8곳과 외관, HUD 화면을 캡처해 보았다. 의자가 바닥과 벽의 잉크를 가려 옆으로 옮겼다.
- Main과 WorkCycle_Test는 Unity가 다시 저장하며 순서만 바꾼 부분을 되돌리고 현장 연결에 필요한 블록만 남겼다.
- 사람이 마우스·키보드로 플레이한 확인은 하지 않았다. 성문 외관은 테스트 씬에만 있고 마을에는 배치하지 않았다.

### 최신 main 병합과 로딩 화면 연결

2026-12-23. 평판·경험치 HUD와 의뢰지 로딩 화면이 들어온 main(`42ba376`)을 합쳤다.

- `Main.unity`와 `WorkCycle_Test.unity`는 main의 내용에 필경소의 도면, 현장, 목록 항목만 더했다. UnityYAMLMerge의 결과와 내용이 같다.
- `QuestLoading.prefab`의 locations에 16번이 없으면 직전 현장의 사진이 남는다. 16번 문장과 `ScriptoriumA/B.jpg`를 등록했다. 새 현장을 연결할 때 이 목록에도 함께 추가한다.
- WorkCycleTests에 16번 배경의 교대와 경험치를, FirstMorningTests에 로딩 배경 4곳 검사를 반영했다.
- EditMode 전체 196건 통과. 195건은 배치 모드, 게임 화면 포커스가 필요한 상점 NPC 대화 1건은 창 모드로 실행했다.

## 단독 테스트 씬 진행률

쓰레기 등 맨손 작업은 전체 진행률과 지도에 포함하고, 별도 도구별 숫자는 Inspector에 연결된 항목만 갱신한다. GateScriptoriumInterior_Test에서 진입과 잉크 닦기 중 예외가 없어야 한다.

## 통 옆 잉크 검사

GateScriptoriumTests에서 입구와 이어진 위치에서 조준하고, 다른 도구로는 변화가 없고 천으로만 제거되는지 확인한다. Unity 편집기 검사 3건 통과. [통 옆 잉크 검사 기록](../troubleshooting/gate-ink-aim.md)
