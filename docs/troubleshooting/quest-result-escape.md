의뢰 완료 결과를 Esc로 닫을 수 없던 문제를 해결했다.

## 증상과 재현 조건

정산 후 결과창에서 Esc를 눌러도 화면이 유지됐다.

## 원인과 수정

WorkCycle.cs에서 E 입력이 없으면 즉시 반환했다. Result 단계에서 E와 Esc를 같은 CloseResult로 연결했다. WorkCycle.prefab에 두 키를 안내하고 문구가 잘리지 않도록 폭과 자동 맞춤을 조정했다.

## 검증 결과

WorkCycle_Test에서 결과창에 가상 키보드 Esc 입력 후 Board 복귀를 확인했다. 정산과 복귀를 분리해 중복 지급하지 않는다. 진행 중 Q로 여는 포기 확인창에서는 Esc가 의뢰를 유지한다.

[오류 해결 기록 목차](README.md)
