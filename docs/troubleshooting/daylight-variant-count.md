낮 배경 검사에서 현장 원본과 로딩 배리언트가 두 번 집계되던 문제를 해결했다.

## 증상과 재현 조건

독립 로딩 연결 후 DaylightFieldsShareFiveProjectedLandscapes 실행 시 예상 의뢰 목록과 실제 개수가 달랐다.

## 원인과 수정

DaylightPanoramaTests에서 모든 프리팹의 재질과 셰이더, 배치 및 원본 ID를 검사하고 동일 원본은 한 번만 집계한다.

## 검증 결과

낮 배경 현장 15개, 풍경 5종 검사 통과.

[오류 해결 기록 목차](README.md)

[의뢰 번호가 겹치는 별도 현장 검사](daylight-shared-letter-id.md)
