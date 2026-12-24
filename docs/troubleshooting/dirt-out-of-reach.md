왕궁 대광장 회랑의 거미줄이 너무 높아 바닥에 서서 조준할 수 없던 문제를 해결했다.

## 증상과 재현 조건

RoyalPlazaTests의 `EverythingCanBeReachedOnFootFromTheGate`에서 양쪽 회랑의 거미줄 4곳에 조준이 닿지 않았다. 화면에는 거미줄이 보인다.

## 원인과 수정

눈높이는 1.62m, 손이 닿는 거리는 2.5m다. 거미줄을 높이 4.9m인 회랑 천장 구석에 두어 바로 아래에 서도 거리가 2.5m를 넘었다. 충돌체가 앞을 막은 [벽과 가구에 붙은 오염](dirt-behind-collider.md)과는 원인이 다르다.

거미줄을 벽 구석의 3.1m 높이로 내렸다. 배치는 Prefabs/Quest/RoyalPlazaField.prefab에 있다.

## 검증 결과

수정 후 같은 테스트에서 오염 241곳과 못 10개, 천막 6장, 꽃줄 5개에 모두 조준이 닿았다. 천장이 높은 현장에서는 오염을 천장이 아니라 벽 3m 안팎에 두고 이 테스트로 확인한다.

[왕궁 대광장](../features/royal-plaza.md) · [오류 해결 기록 목차](README.md)
