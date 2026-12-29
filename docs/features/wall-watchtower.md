의뢰 22번(달빛을 돌려주시오)의 현장인 3층 성벽 망루의 건물, 계단, 가구, 오염 배치를 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [창문 닦기](cleaning.md) · [작업 사이클](work-cycle.md) · [환경](environment.md)

[외관](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Exterior.png>) · [1층](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Guardroom.png>) · [무기고](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Armory.png>) · [계단 등잔](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-StairLamp.png>) · [2층](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Quarters.png>) · [3층](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Deck.png>) · [1층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Plan1.png>) · [2층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Plan2.png>) · [3층 평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/Watchtower-Plan3.png>)

## 현장

야경꾼 콘라트가 검댕 낀 등잔 때문에 캄캄해진 계단을 맡긴 밤이다. 보름달이 뜬 성벽 망루의 1층 문 안에서 시작해 계단 두 곳을 올라 하늘이 열린 3층 망대까지 간다.

기존 실내 현장보다 오래 청소하도록 넓혔다. 층마다 안쪽 폭 15m, 깊이 13m로 세 층을 합치면 585㎡다. 목공소 실내(9×7m, 63㎡)의 약 아홉 배다. 층 사이 높이는 4.4m, 계단 폭은 1.9m, 한 단은 높이 0.2m에 깊이 0.3m로 22단씩이다.

| 층 | 공간 | 오염 | 주요 사물 |
|---|---|---:|---|
| 1층 | 경비실, 무기고 | 18 | 난로, 식탁, 권양기, 창걸이 2, 갑옷걸이 2, 근무 책상, 장작, 선반, 술통 |
| 2층 | 병사 숙소, 식당 | 17 | 2단 침대 4, 사물함 4, 난로, 식탁, 선반, 술통, 일지 책상 |
| 3층 | 망대 | 17 | 경종, 노포, 화로 2, 화살 상자, 긴 의자, 술통 |
| 계단 | 등잔과 디딤판 | 5 | 등잔 3 |

도구별로는 빗자루 22곳, 대걸레 14곳, 작은 솔 14곳, 작은 천 4곳에 등잔 유리 3곳이고, 맨손으로 줍는 잡동사니 10개가 있다. 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 원래 의뢰서의 할 일은 등잔 3개뿐이었다. 플레이 시간을 늘려 달라는 요청에 따라 할 일 2~5번을 더했다. 이야기, 보상 은화 20닢, 경험치 10은 그대로다.
- 등잔 유리는 `SootyGlass_A`에 WindowDirt의 새 얼룩 종류 ThickSoot을 써서 유리 전체를 가렸다. EStain 맨 뒤에 더해 기존 번호가 밀리지 않는다.
- 지도는 플레이어가 있는 층만 보여 준다. 왼쪽 위에 1F, 2F, 3F가 표시된다. 구현은 [현장 지도](ui.md#현장-지도의-오염과-쓰레기)에 정리했다.
- 3층에서 바깥이 보이므로 `FieldAtmosphere`로 달밤 하늘, 안개, 달빛을 켠다. 카메라가 볼 수 있는 거리보다 마을에서 멀리 두었다.
- 계단 충돌체는 단마다 상자로 나눴다. 비탈 하나로 막으면 디딤판의 촛농을 조준할 수 없다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/Watchtower/WatchtowerInterior | 세 층의 건물, 가구, 조명, 충돌체 |
| Prefabs/Art/House/Watchtower/Watchtower | 망루 외관 |
| Prefabs/Quest/WatchtowerField | 실내에 오염, 바깥 풍경, 달빛, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/Watchtower에, 원본 GLB는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| WallTower | 성벽 망루 외관 | 16.9×20.0×9.1m | 95,000 | 4096 | `dbb22ef3-d4d1-440e-a6d7-259ec077acba` |
| GuardBunk | 2단 침대 | 2.1×2.3×1.2m | 20,000 | 2048 | `331d239a-26a2-4e1d-803d-58dbec11ad5f` |
| WeaponRack | 창걸이 | 2.6×2.2×0.7m | 22,000 | 2048 | `f551e254-6050-492d-b2f4-5582a739c469` |
| ArmorStand | 갑옷걸이 | 1.1×1.9×0.8m | 14,000 | 2048 | `7435e622-4577-44cb-b861-6491e7b661d5` |
| StoneHearth | 돌난로 | 2.6×3.3×1.4m | 22,000 | 2048 | `f6ffffb2-4587-425a-9f20-dcba6b6adedf` |
| GuardTable | 긴 식탁과 걸상 | 3.2×1.2×2.0m | 20,000 | 2048 | `1380cc6e-37b3-4e2c-806a-aaaf5974afdc` |
| AlarmBell | 경종 | 1.9×2.8×1.6m | 20,000 | 2048 | `f38c8e3f-7736-4492-8a20-63d761d72d3c` |
| SignalBrazier | 봉화 화로 | 0.9×1.8×1.0m | 14,000 | 2048 | `eeca6c0d-29ab-4009-b0c8-537b9a3c5f9b` |
| BarrelStack | 술통과 자루 | 1.8×1.9×1.6m | 20,000 | 2048 | `71e9fb12-f79b-4b3b-8746-838c2aebbeb8` |
| SupplyShelf | 보급품 선반 | 1.7×2.3×0.7m | 24,000 | 2048 | `42417f8f-0553-4506-b703-42f806bbf2bb` |
| PortcullisWinch | 성문 쇠창살 권양기 | 2.4×1.5×1.2m | 24,000 | 2048 | `109a8e70-2e94-46bc-bcf1-34a2291e6092` |

- 생성 모델은 Blender에서 비틀림과 방향, 크기를 맞추고 가구의 삼각형 수를 줄였다.
- 노포(Ballista)는 VARCO에서 그림 생성이 두 번 실패해 Blender로 만들었다.
- 층마다 벽, 바닥, 천장, 계단, 난간, 지붕, 성가퀴와 등잔, 책상, 사물함, 장작, 화살 상자, 긴 의자, 깃발, 바깥 마을은 치수를 맞춰야 해서 Blender 스크립트로 제작했다. 재질은 [종탑](bell-tower.md)의 Art/House/BellTower 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/WatchtowerInterior_Test`에서 Play한다. 1층 문 안에서 시작하고 ‘남은 오염 67 / 67’과 1F 도면이 표시된다.
2. 동쪽 벽 계단으로 2층에 오른다. 도면이 2F로 바뀌고 1층 오염은 지도에서 사라진다. 서쪽 벽 계단으로 3층에 오르면 달과 마을이 보인다.
3. 등잔 유리를 클릭해 작은 천으로 문지르면 검댕이 걷힌다. 나머지 오염은 우클릭을 유지해 맞는 도구를 고르고 좌클릭을 유지한다.
4. `WorkCycle_Test`에서 13번을 끝낸 뒤 게시판의 22번을 수락한다. 망루로 이동하고, 모두 닦은 뒤 E를 누르면 은화 20닢을 받는다. 마을로 돌아오면 하늘과 햇빛이 원래대로다.
5. `Watchtower_Test`에서 망루 외관을 본다.

Test Runner의 EditMode에서 WatchtowerTests와 WorkCycleTests를 실행하면 같은 항목을 자동으로 검사한다.

## 작업 기록

2026-12-23, Unity 6000.4.0f1.

- WatchtowerTests는 1층 문에서 걸어서 57곳 모두에 조준이 닿는지, 이동 컨트롤러로 세 층을 오르내릴 수 있는지, 층마다 도면이 바뀌는지, 종류별로 맞는 도구에만 닦이는지 검사한다.
- 첫 검사에서 2층 침대 위 모서리의 거미줄 2곳에 손이 닿지 않아 숙소의 열린 모서리로 옮겼다.
- 외관은 Watchtower_Test에만 있고 마을에는 배치하지 않았다.
- EditMode 전체 259건 통과. 257건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다. 마지막 전체 실행에서 WorkCycleTests의 현장 수 기대값(7→8) 1건이 실패해 고치고, 그 테스트가 든 묶음 53건을 다시 실행했다.
- 2026-12-24 집에서 시작하는 작업 사이클이 들어온 main(`c389380`)을 합쳤다. 집 게시판에서도 22번을 맡을 수 있고 끝나면 집으로 돌아온다. 의뢰서는 [HUD에 가려지지 않게](../troubleshooting/board-letter-behind-hud.md) 오른쪽 위로 옮겼다. 합친 버전의 EditMode 전체 264건 통과. 262건은 배치 모드, 게임 화면 포커스가 필요한 2건은 창 모드로 실행했다.
- 층마다 화면과 평면, HUD를 캡처해 확인했다. 실제 마우스·키보드 플레이, 클리어까지 걸리는 시간, 화면 프레임은 아직 확인하지 않았다.

## 외부 경비 마당

기존 외관 시연과 실내 의뢰는 그대로 사용한다. 별도 `WatchtowerExterior_Test`에서 Play 후 W로 중앙 계단 8단을 올라 닫힌 성문 앞까지 이동한다. 뒤로 돌아 계단을 내려오고 좌우 경비 물품 주변을 확인한다. 마당과 상부 통로만 이동 구역이다. 성문 너머와 탑 내부는 연결하지 않는다.

[외부 배치 및 검증](two-star-maps.md#외곽-모델-명세) · [성벽과 망루 조감도](TwoStar/WatchtowerExteriorAerial.jpg)
