낮 배경 검사에서 직조 길드 검사실에 시장 빵집의 배경을 요구하던 문제를 해결했다.

## 증상과 재현 조건

bc419afa에서 DaylightFieldsShareFiveProjectedLandscapes 실행 시 WeaverInspectionRoomField의 Daylight panorama가 없어 실패했다.

## 원인과 수정

선택 조경과 게시판은 모두 66번을 사용한다. DaylightPanoramaTests에서 66번의 원본 경로가 시장 빵집인 경우에만 낮 배경을 요구한다. 직조 길드에는 해당 배경이 없어야 한다. [로딩 배리언트 집계](daylight-variant-count.md)와 별개의 문제다.

## 검증 결과

수정 전 417/418, 수정 후 418/418 통과. 배경 15곳과 풍경 5종 유지.

[오류 해결 기록 목차](README.md)
