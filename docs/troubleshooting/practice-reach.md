마차 실습에서 작업 거리 안의 바퀴에 테두리가 표시되지 않던 문제를 해결했다.

## 증상과 재현 조건

마차 정비소에서 부러진 바퀴를 2.15m 거리에서 조준하면 작업은 진행되지만 테두리가 사라졌다. 화면 멈춤이나 예외는 없었다.

## 원인과 수정

PlayerHands.FindMess가 일반 거리 2m를 적용했다. PracticeTools가 실습 시작 시 작업 거리 2.4m를 전달하고 종료 시 해제한다. PracticeTarget에만 적용한다. [렌더러 누락 문제](practice-target-outline.md)와 구분한다.

## 검증 결과

Unity Main의 같은 바퀴를 1.27m와 2.15m에서 조준해 두 거리 모두 테두리 표시와 작업 진행을 확인했다.

[오류 해결 기록 목차](README.md) · [라이선스 실습](../features/license.md)
