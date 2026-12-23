바닥 오염에서 두 브랜치가 `EResidue`에 종류를 각각 추가하고 합칠 때 프리팹의 오염 종류가 다른 것으로 바뀌는 문제를 해결했다.

## 증상과 재현 조건

프리팹은 `FloorDirt`의 오염 종류를 이름이 아닌 번호로 저장한다. 물레방앗간 브랜치의 Flour는 56번이었고, 그사이 main은 56번에 HerbLeaves를 넣었다. 코드 충돌만 풀어 Flour를 맨 뒤(60번)로 옮기면 밀가루 프리팹 4종의 `residue: 56`은 HerbLeaves를 가리킨다. git은 프리팹 충돌을 알리지 않는다. 둘 다 빗자루로 쓸리므로 도구 검사도 통과한다.

## 원인과 수정

- main에 이미 있는 번호는 옮기지 않고 새 종류를 `FloorDirt.cs`의 `EResidue` 맨 뒤에 붙였다.
- `Prefabs/Dirt`의 FlourPrints_A·B, FlourSpill_A·B를 `residue: 60`으로 바꿨다.
- `WaterMillTests.ScenesHaveFlourAndBuilding_AndStayOutOfBuild`가 밀가루 11곳의 종류 이름이 Flour인지 확인한다.

2026-12-23 [마을 목공소](../features/village-carpentry.md)를 합칠 때 재발했다. Sawdust가 쓰던 57번은 main의 GreenFootprints였다. 그대로 두면 톱밥이 초록 발자국으로 바뀌고 대걸레로 지워진다. Sawdust를 61번으로 옮기고 톱밥 프리팹 4종을 `residue: 61`로 바꿨으며, CarpentryTests에도 종류 이름 검사를 넣었다. 합친 상태에서 EditMode 전체 240건이 통과했다.

오염 종류를 추가한 브랜치를 합칠 때는 `EResidue`의 순서와 자기 프리팹의 `residue` 값을 함께 확인한다.

## 검증 결과

Unity 6000.4.0f1, main `42ba376`과 필경소를 합친 상태에서 EditMode 전체 202건 통과. 201건은 배치 모드, 게임 화면 포커스가 필요한 상점 NPC 대화 1건은 창 모드로 실행했다.

[오류 해결 기록 목차](README.md) · [물레방앗간](../features/water-mill.md)
