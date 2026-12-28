의뢰 19번(발자국이 두 줄인 까닭)의 현장인 물레방앗간의 건물, 가구, 밀가루 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/WaterMill-Exterior.png>) · [입구](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/WaterMill-Entry.png>) · [맷돌](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/WaterMill-Stones.png>) · [발자국 두 줄](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/WaterMill-Trail.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/WaterMill-Plan.png>) · [로딩 화면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/WaterMill-Loading.png>)

## 현장

방앗간지기 페터가 옮기던 포대의 밑동이 터졌다. 맷돌 옆에 터진 포대가 있고, 거기서 문간까지 갔다가 돌아온 발자국이 두 줄 이어진다. 두 줄은 발끝이 서로 반대쪽을 향한다. 문간에는 의뢰서의 맺음말대로 밀가루 묻은 장화가 놓여 있다.

실내는 폭 10m, 깊이 8m, 높이 4.2m다. 남쪽 문 앞에서 맷돌 쪽을 보고 시작한다. 창이 작고 높아 다른 현장보다 어둡다.

| 밀가루 | 곳 | 프리팹 |
|---|---:|---|
| 맷돌에서 문간으로 간 발자국 | 4 | FlourPrints_A, B |
| 문간에서 맷돌로 돌아온 발자국 | 4 | FlourPrints_A, B |
| 터진 포대 옆 무더기 | 1 | FlourSpill_A |
| 맷돌의 가루 홈통 아래, 문간 | 2 | FlourSpill_B |

발자국 프리팹 하나는 왼발과 오른발 한 걸음이다. 밀가루 11곳은 모두 빗자루로만 쓸리고, 맨손으로 줍는 잡동사니 10개가 있다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- FloorDirt.cs의 EResidue에 Flour 60을 더했다. 바탕은 흰색이고 명암은 모델의 정점 색이 정한다. RaisedDirt 셰이더에 등불 빛을 받는 _LampLight를 더하고 밀가루 재질만 1로 켰다. 하늘빛만 받으면 흰 밀가루가 파랗게 보여 물처럼 읽힌다. 다른 오염은 기본값 0이라 전과 같다.
- 의뢰서는 물을 뿌리지 말라고 부탁한다. 대걸레는 반응하지 않을 뿐이며, 젖은 밀가루가 반죽으로 굳는 동작은 넣지 않았다.
- 물레와 톱니는 움직이지 않는다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/WaterMill/WaterMillInterior | 실내 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/WaterMill/WaterMill | 물레방앗간 외관 |
| Prefabs/Quest/WaterMillField | 실내에 밀가루와 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/WaterMill에, 원본 GLB는 Art/House/Source~에 있다.

| VARCO 3D 모델 | 크기(폭×높이×깊이 m) | 삼각형 | 텍스처 | 원본 작업 |
|---|---|---:|---|---|
| Watermill | 9.65×10.50×9.85 | 95,000 | 4K | `c6db3c57-169b-4225-afcd-e56d3ad6ad35` |
| Millstones | 2.16×2.30×1.84 | 30,000 | 2K | `028e03cf-b1c9-4bc5-8dbd-11159010933b` |
| MillGears | 1.66×2.60×2.58 | 30,000 | 2K | `08c849a3-b822-472d-a921-c43b94870834` |
| SackPile | 1.34×1.00×0.73 | 19,999 | 2K | `2c797fb0-d936-4a19-87cc-d3e1c66e8715` |
| BurstSack | 1.16×0.62×0.95 | 15,000 | 2K | `bd75f479-c4a8-403b-9d69-83d93314623e` |
| MealChest | 1.37×0.95×0.75 | 14,999 | 2K | `a3e2e471-af3d-4e8e-a113-23d8ba929ed1` |
| MillerBoots | 0.37×0.30×0.37 | 7,999 | 1K | `53d284e6-7ef2-4ac0-86da-b603d7a7b2c3` |
| MillDoor | 1.83×2.55×0.42 | 19,999 | 2K | `9f5a9c6f-be75-403f-9618-fb470fbc3a0b` |

- 돌벽과 회벽, 마룻바닥, 들보, 창, 등불, 포대 도르래, 다락 사다리, 저울 작업대, 밀가루 4종은 치수를 맞춰야 해서 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/WaterMillInterior_Test`에서 Play한다. 문 앞에서 맷돌 쪽으로 이어지는 발자국 두 줄이 보이고 ‘남은 오염 21 / 21’이 표시된다.
2. 우클릭을 유지해 빗자루를 고르고 발자국을 조준해 좌클릭을 유지한다. 한 곳이 약 2초 뒤 사라진다. 대걸레, 작은 솔, 작은 천으로는 지워지지 않는다.
3. 발자국 8곳과 무더기 3곳을 모두 쓸고 잡동사니 10개를 주우면 ‘오염 제거 완료’가 표시된다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 19번을 수락한다. 방앗간 사진이 있는 로딩 화면을 지나 방앗간에 도착하고, 왼쪽 위 지도에 도면과 남은 밀가루가 나온다. 모두 쓸고 E를 누르면 은화 16닢과 경험치 10을 받는다.
5. `WaterMill_Test`에서 물레방앗간 외관을 본다.

Test Runner의 EditMode에서 WaterMillTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록과 검증 결과

- 2026-12-23 현장, 의뢰 연결, 테스트 씬 2개, 테스트를 추가했다. 외관은 `WaterMill_Test`에만 있고 마을에는 배치하지 않았다.
- Unity 6000.4.0f1에서 main ac52aa2를 합친 뒤 EditMode 전체 127건을 실행해 126건이 통과했다. 실패한 Flour_NeedsTheBroom은 시험 자세가 원인이었다. 카메라만 옮겨 입구에 남은 몸통이 발자국을 가렸고, 문간을 벽 바깥쪽에서 조준했다. 시험만 고친 뒤 WaterMillTests 4건이 모두 통과했다. 전체 127건을 다시 실행하지는 않았다.
- 걸어서 닿는 자리에서 11곳을 모두 조준할 수 있음을 자동 테스트로, 실내·외관·HUD를 화면 캡처로 확인했다.
- 2026-12-23 main `42ba376`과 [성문 필경소](gate-scriptorium.md)를 합쳤다. Main과 WorkCycle_Test에는 필경소 다음 다섯 번째 현장으로 연결했다. 로딩 화면에 19번 문장과 `WaterMillA/B.jpg`를 등록했고, 밀가루의 오염 번호를 60으로 옮겼다.
- Unity 6000.4.0f1, main `42ba376`과 필경소를 합친 상태에서 EditMode 전체 202건 통과. 201건은 배치 모드, 게임 화면 포커스가 필요한 상점 NPC 대화 1건은 창 모드로 실행했다.
- 이어서 상점 상인과 오염 잔량 HUD가 들어온 #46(`b72f442`)을 합쳤다. Main과 WorkCycle_Test는 #46의 내용에 방앗간 연결만 더했고, 테스트 씬의 진행 막대를 같은 초록색으로 맞췄다. EditMode 전체 234건 통과. 232건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다.
- 사람이 마우스와 키보드로 플레이한 확인은 하지 않았다.

해결 기록: [밀가루가 파랗게 보임](../troubleshooting/flour-looks-like-water.md) · [오염 종류 번호가 밀림](../troubleshooting/residue-number-shift.md)
