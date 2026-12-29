성문 필경소 자동 검사에서 통 옆 잉크 대신 바닥을 조준하던 문제를 수정했다.

## 증상과 재현 조건

GateScriptoriumInterior_Test의 Ink_NeedsTheCloth에서 Ink - by the casks가 청소 후에도 활성 상태로 남았다.

## 원인과 수정

목표 중심의 X 좌표는 2.90이지만 고정 방향에서 조준한 뒤 플레이어가 X 2.54로 밀려 광선이 Floor collider에 닿았다. GateScriptoriumTests에서 조작이 복원된 뒤 입구에서 도달할 수 있고 대상이 보이는 지점 중 기존 조준 위치에 가장 가까운 곳을 선택한다. QuestCleanupDriver.CleanAll은 선택적 조준 콜백을 받아 기존 도구 판정·제한 시간·완료 조건을 그대로 검사한다. [로딩 직후의 카메라 위치 문제](cleanup-test-aim-reset.md)와 달리 충돌 보정으로 몸까지 이동한 사례다.

## 검증 결과

Unity 6000.4.0f1 편집기에서 GateScriptoriumTests 3건 통과. 수정 후 X 2.50 위치에서 통 옆 잉크에 직접 명중했고 잉크 10개가 모두 제거됐다.

[오류 해결 기록 목차](README.md)
