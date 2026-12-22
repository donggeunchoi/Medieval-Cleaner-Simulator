수도원 종탑 의뢰(03 · 종은 한 번만 울릴 것)의 청소 대상인 비둘기 깃털과 굳은 똥의 모델 및 작업 방식을 담당한다.

[기능 목차](README.md) · [의뢰서 데이터](quest-letters.md) · [쓰레기 보자기](litter-bag.md) · [오염](dirt.md)

## 동작

- 깃털은 HandItem의 Litter다. 빈손으로 조준해 좌클릭하면 기존 쓰레기와 같은 보자기에 한 개로 담긴다.
- 굳은 똥은 FloorDirt의 DriedDroppings다. 작은 솔로만 지워지고 진행도는 멈춰도 남는다.
- QuestLetters.csv의 03번 도구는 아직 `빗자루+작은 솔`이다. 깃털을 줍기로 바꾼 결정에 맞춰 원문을 고칠지는 정하지 않았다.

깃털과 굳은 똥은 종탑 계단에 배치되어 [작업 사이클](work-cycle.md)의 두 번째 의뢰로 플레이한다.

## 에셋

| 프리팹 | 모델 크기(폭×길이×높이) | 삼각형 |
|---|---|---:|
| Prefabs/Interaction/PigeonFeather_A | 24×5.3×2.4cm | 908 |
| Prefabs/Interaction/PigeonFeather_B | 15×5.8×2.9cm | 908 |
| Prefabs/Dirt/DriedDroppings_A | 24×22×2cm | 1,408 |
| Prefabs/Dirt/DriedDroppings_B | 19×28×1.9cm | 1,408 |

- 모델, 재질, 깃털 텍스처는 Art/Quests/Star1/03에 있다. 원점은 바닥면이며 소품 예산 2,000삼각형 이내다.
- 단순한 형태의 치수를 직접 맞추기 위해 VARCO 3D 대신 Blender 5.2 스크립트로 제작했다.
- 굳은 똥의 윤곽과 두께는 모델이, 색은 FloorDirt.cs가 정한다. Features/Cleaning/RaisedDirt.shader가 조명을 받으면서 `_Opacity`로 흐려진다.
- 깃털과 똥은 미리 배치하며 반복 생성하지 않으므로 풀을 두지 않는다.

## 검증 방법

Player_Test에서 Play → 시작점 오른쪽 진흙 발자국 너머로 이동 → 빈손으로 깃털 네 개를 좌클릭하면 보자기 개수가 4가 된다. 작은 솔을 골라 굳은 똥을 조준하고 좌클릭을 유지하면 약 2초 뒤 사라진다. 빗자루와 대걸레로는 지워지지 않아야 한다.

## 작업 기록

Unity 6000.4.0f1 Play 모드에서 조준 방향과 입력 메서드를 직접 호출했다. 깃털 네 개의 누적, 빗자루·대걸레·작은 천 차단, 솔질 60프레임 후 부분 제거, 멈춘 30프레임 동안 진행도 유지, 재개 후 완전 제거와 나머지 두 개 유지를 확인했다. 실제 마우스 입력은 검사하지 않았다.
