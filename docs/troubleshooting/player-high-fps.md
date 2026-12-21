플레이어가 높은 프레임률에서 거의 움직이지 않던 문제를 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1의 그래픽 없는 Play 모드에서 Player_Test를 실행하고 프레임 간격 약 0.0002초로 대각선 입력을 0.5초간 적용했다. 기대 거리 1.5m에 비해 X와 Z가 각각 약 0.06m만 증가했다.

## 원인과 수정

3m/s에서 프레임당 이동량 약 0.0006m가 CharacterController의 기본 최소 이동 거리 0.001m보다 작았다. Assets/_Project/Features/Player/Prefabs/Player.prefab의 Min Move Distance를 0으로 설정했다.

## 검증 결과

같은 고프레임 조건에서 약 0.5초 뒤 X와 Z가 각각 약 1.02m 증가했다. 바닥에 안착한 뒤 60fps로 고정한 검사에서는 0.4초간 대각선으로 약 1.2m 이동했다.
