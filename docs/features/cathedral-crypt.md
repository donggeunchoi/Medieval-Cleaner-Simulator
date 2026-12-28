의뢰 11번(석공이 남긴 이름)의 현장인 성당 지하 납골당의 건물, 가구, 오염 배치를 담당한다.

[기능 목차](README.md) · [작은 납골당 시험 씬](crypt.md) · [의뢰서 데이터](quest-letters.md) · [바닥 오염](dirt.md) · [쓰레기 보자기](litter-bag.md) · [화면](ui.md)

[석관 홀](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Hall.png>) · [계단](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Stairs.png>) · [수리 비계](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Scaffold.png>) · [추모 예배당](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Chapel.png>) · [가문 묘실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Family.png>) · [수도사 묘](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Monks.png>) · [유골 안치실](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Ossuary.png>) · [순교자 회랑](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Martyrs.png>) · [묘지기 방](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Keeper.png>) · [석공 작업장](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Mason.png>) · [평면](<../../Medieval Cleaner Simulator/Assets/_Project/Art/House/Previews/CathedralCrypt-Plan.png>)

## 현장

묘지기 휴고가 추모 예배를 앞두고 맡긴 성당 지하다. 성당 문 안쪽 3m 높이의 계단참에서 시작해 돌계단 열다섯 단을 내려간다. 천장을 고치던 비계와 돌무더기가 석관 홀에 남아 있다.

맵을 많이 넓혀 달라는 요청에 따라 폭 52m, 깊이 40m(2,080㎡)로 만들었다. 아홉 구역에 오염 347곳과 돌조각 10개를 둔다. 기존 `Crypt_Test`는 네 가지 조작만 확인하는 작은 시험 씬으로 남긴다.

| 구역 | 오염 | 종류 | 주요 사물 |
|---|---:|---|---|
| 계단실 | 22 | 촛농, 발자국, 낙엽, 이끼 | 성당 문, 돌계단, 성수반 2, 봉헌 촛대 2 |
| 석관 홀 | 69 | 돌가루, 발자국, 물, 촛농, 석관 먼지, 거미줄 | 석관 5, 비계, 돌무더기, 돌수레, 석상 4 |
| 추모 예배당 | 33 | 촛농, 돌가루, 포도주, 꽃잎, 발자국, 거미줄 | 색유리, 제단, 운구대, 장의자 6 |
| 유골 안치실 | 32 | 먼지, 이끼, 물, 촛농, 발자국, 거미줄 | 유골 선반 8, 성유물함 2 |
| 순교자 회랑 | 45 | 물, 이끼, 석관 먼지, 묘비 그을음, 거미줄 | 벽 묘, 석관 2, 천사 석상 |
| 창건자 가문 묘실 | 30 | 먼지, 돌가루, 이끼, 철창 녹, 촛농, 거미줄 | 묘당, 기사와 귀부인의 석관, 쇠창살 |
| 수도사 묘 | 40 | 물, 이끼, 석관 먼지, 묘비 그을음, 거미줄 | 벽 묘, 석관 2, 봉헌 촛대 |
| 묘지기 방과 관 보관실 | 37 | 흙, 짚, 등유, 죽, 촛농, 거미줄 | 장부 책상, 쌓아 둔 관 3, 묘석 |
| 석공 작업장 | 39 | 돌가루, 발자국, 녹, 석관 먼지, 거미줄 | 작업대 2, 돌수레, 만들던 천사상 |

도구별로는 빗자루 153곳, 작은 솔 102곳, 대걸레 64곳, 작은 천 28곳이다. 오염과 돌조각은 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

- 원래 의뢰서의 거미줄, 돌조각, 석관 먼지, 촛농에 넓은 현장에 맞춰 대걸레와 작은 천 작업을 더했다. 이야기와 후일담, 보상 은화 45닢은 그대로다.
- 계단의 촛농은 작은 솔로 닦는 바닥 오염(`Wax`)이다. `Crypt_Test`의 손으로 떼는 촛농(`PullAway`)은 `QuestField`의 진행률에 들어가지 않아 이 현장에서는 쓰지 않는다.
- 후일담의 석공 표식은 석관 홀 남서쪽 석관 뚜껑에 있다. 먼지를 털면 보인다.
- 돌조각은 열 개가 한 보따리로 묶인다. 여섯 개는 비계 둘레, 네 개는 석공 작업장에 있다.
- 돌가루는 밀가루 오염(`FlourSpill`, `FlourPrints`)을 쓴다. 밝은 바닥에서 보이도록 등불을 더 받는 M_StoneDust 재질을 현장에서만 입혔다.
- 조명은 벽 등잔, 샹들리에, 촛대의 점광원이며 그림자를 끈다. PC 렌더러(Forward+)를 기준으로 맞췄다. 모바일 렌더러는 물체마다 조명 수를 제한하므로 확인이 따로 필요하다.

## 넓은 현장을 위한 공통 수정

- DirtSurface.cs는 오염 종류와 모양 번호가 같으면 한 번 계산한 그림을 나눠 쓴다. 닦은 자국은 전처럼 오염마다 따로 남는다.
- MapDebrisView.cs는 도면 배율이 1m에 6px보다 작으면 오염 한 곳을 한 칸으로 그린다. UI 메시의 정점 한도 65,000개를 넘지 않게 한다.
- 의뢰 07번 기사 훈련장 PR에도 같은 수정이 있다. WindowDirt.cs는 main에서 바뀐 등불 그을음 종류까지 구분하도록 이 브랜치에서 따로 맞췄다.

## 에셋

| 프리팹 | 용도 |
|---|---|
| Prefabs/Art/House/CathedralCrypt/CathedralCrypt | 건물, 가구, 조명, 충돌체 |
| Prefabs/Quest/CathedralCryptField | 납골당에 오염, 돌조각, 입장 위치를 더한 의뢰 현장 |

VARCO 3D 모델과 재질, 텍스처는 Art/House/CathedralCrypt에, 원본 GLB와 CathedralCrypt.blend는 Art/House/Source~에 있다.

| 모델 | 용도 | 크기(폭×높이×깊이) | 삼각형 | 텍스처 | VARCO 작업 ID |
|---|---|---|---:|---:|---|
| KnightTomb | 기사의 석관 | 2.5×1.6×1.1m | 26,000 | 2048 | `e84e70f5-ebca-488b-a5c2-d38deae7dcb1` |
| LadyTomb | 귀부인의 석관 | 2.5×1.5×1.3m | 26,000 | 2048 | `31c5c815-b998-45df-947e-f54bc0c87b66` |
| PlainSarcophagus | 먼지를 터는 석관 | 2.4×1.0×0.9m | 14,000 | 2048 | `85761658-1ba5-4586-b890-596f4ab3fa62` |
| FounderShrine | 창건자의 묘당 | 2.5×4.3×1.4m | 41,999 | 4096 | `4d5b5e2b-dbcc-4d37-8d3f-16bdbf456334` |
| CryptAltar | 추모 제단 | 3.0×2.6×1.3m | 25,999 | 2048 | `e7a92e71-ce28-4cb4-9465-138a30e0313b` |
| AngelStatue | 천사 석상 | 1.5×2.6×0.7m | 24,000 | 2048 | `ecb3d623-2e24-48df-a055-51a4b1c6b910` |
| SaintStatue | 주교 석상 | 1.0×2.5×1.0m | 23,999 | 2048 | `2b27184e-ffcb-460b-9f26-c42800f762de` |
| FloorCandelabra | 바닥 촛대 | 0.9×1.9×1.0m | 15,999 | 2048 | `174f3705-7a2d-42a4-9a39-8a5df744af04` |
| VotiveRack | 봉헌 촛대 | 1.7×1.6×0.9m | 21,999 | 2048 | `200b4ca3-4438-4970-86f9-f725d4e28827` |
| BoneShelf | 유골 선반 | 2.6×2.4×0.4m | 25,999 | 2048 | `335daa50-3397-45ac-b0de-71fc4a644f9c` |
| MasonBench | 석공 작업대 | 2.3×1.9×1.5m | 26,000 | 2048 | `79f55cb4-a0a6-4f87-bc03-b44cbfc53130` |
| StoneCart | 돌수레 | 2.3×1.5×1.7m | 24,000 | 2048 | `b64fe053-f0b1-4f5a-83dc-aa9116197430` |
| VaultScaffold | 천장 수리 비계 | 2.9×4.6×1.7m | 28,000 | 4096 | `19f3be25-5d6c-465a-88ad-51cf8ead8375` |
| FuneralBier | 운구대 | 2.4×0.9×1.0m | 20,000 | 2048 | `67ebb6b2-d1fc-4685-a695-fc677a2f7f02` |
| CoffinStack | 쌓아 둔 관 | 2.4×1.7×1.3m | 17,999 | 2048 | `4cff05a4-41e5-41ea-a210-23fdb203e1d3` |
| KneelerPew | 무릎 받침 장의자 | 2.4×1.8×0.9m | 16,000 | 2048 | `c5bd35f0-b0b8-4f78-a386-10db742f943f` |
| HolyFont | 성수반 | 0.7×1.2×0.6m | 16,000 | 2048 | `1ec3cd17-7bea-49c1-bcd8-b65d2cb684b9` |
| KeeperDesk | 묘지기 책상 | 2.0×2.1×1.6m | 26,000 | 2048 | `bc6fb5dc-9e43-4b28-9e77-4743f6a19639` |
| TombSlabs | 묘석 거치대 | 1.3×1.6×1.9m | 20,000 | 2048 | `9152f7ab-8f16-432e-b147-7cba54525407` |

- 생성 모델은 Blender에서 비틀림과 방향, 크기를 맞추고 삼각형 수를 줄였다.
- 성유물함은 VARCO 3D 변환이 두 번 실패해, 생성한 시안 이미지를 본떠 Blender로 제작했다.
- 바닥, 벽, 기둥, 리브 볼트 천장, 계단, 색유리, 쇠창살, 벽 묘, 등잔, 샹들리에, 석관 글자, 돌무더기는 치수를 맞춰야 해서 Blender 스크립트로 제작했다.
- 선반, 술통, 벤치, 상자는 [성벽 망루](wall-watchtower.md)의 모델을, 돌과 나무 재질은 [종탑](bell-tower.md)의 재질을 함께 쓴다.

## 검증 방법

1. `Scenes/TestScenes/CathedralCrypt_Test`에서 Play한다. 계단 위에서 시작하고 ‘남은 오염 357 / 357’과 납골당 도면이 표시된다.
2. 계단을 내려가며 작은 솔로 굳은 촛농을 닦는다. 우클릭을 유지해 도구를 고르고 좌클릭을 유지한다.
3. 석관 홀의 비계 둘레에서 돌조각을 맨손으로 줍고, 빗자루로 돌가루와 아치 밑 거미줄을 쓴다.
4. 남서쪽 석관 뚜껑의 먼지를 작은 솔로 턴다. 석공의 표식이 드러난다.
5. 아홉 구역을 모두 걸어서 드나든다. 아치와 가구에 몸이 걸리지 않는다.

Test Runner의 EditMode에서 CathedralCryptTests를 실행하면 배치, 도달 가능 여부, 도구별 제거, 돌조각 줍기, 진행률을 자동으로 검사한다.

## 작업 기록

2026-12-24, Unity 6000.4.0f1.

- CathedralCryptTests는 계단 위 성당 문에서 걸어서 오염 347곳과 돌조각 10개 모두에 조준이 닿는지, 바깥벽 밖으로 나갈 수 없는지 검사한다.
- 첫 검사에서 석공 작업장의 거미줄 한 곳이 술통에 가려 닿지 않았다. 술통을 옮겼다.
- `Crypt_Test`는 공용 로딩 프리팹의 두 번째 칸을 11번으로 덮어쓰고 있었다. 프리팹에 11번 칸이 생겨 번호가 겹치므로 덮어쓰기를 새 칸으로 옮겼다([해결 기록](../troubleshooting/loading-slot-duplicate.md)).
- 배치 모드 에디터에서 오염 그림을 처음부터 계산하는 조건으로 현장 사본 생성에 1.59초, 지도 한 번 그리기에 1.21ms가 걸렸다. 오염 347곳이 42가지 그림을 쓴다.
- 최신 main(40a7683)을 병합한 뒤 관련 EditMode 검사 175건이 모두 통과했다. 직전 병합본의 전체 365건에서는 361건 통과, 1건 실패, 3건 건너뜀이었다. 실패는 HUD 문구가 예전 표기였던 것으로 ‘청결도’로 고쳤다. 건너뛴 3건은 게임 화면 포커스가 필요한 상점 검사다.
- Main과 WorkCycle_Test의 게시판과 작업 사이클에 연결했다. 은화 45닢을 받는다. [연결 기록](work-cycle.md#11번-성당-지하-납골당-연결)
- 구역별 화면, 평면, HUD는 편집 화면에서 렌더링해 확인했다. 개발자가 직접 Play한 확인, 클리어까지 걸리는 시간, 화면 프레임 측정은 하지 않았다.
