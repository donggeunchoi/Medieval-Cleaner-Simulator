게시판 R키 검사에서 완료 이력 조회 시 발생하던 NullReferenceException을 수정했다.

## 증상과 재현 조건

Main에서 BoardSheetTests.PressR_TurnsTheSheetOnTheHomeBoard를 실행하면 첫 아침 완료 직후 80행에서 중단됐다.

## 원인과 수정

저장 형식 2에서 QuestManager.completed가 UserProgress를 읽는 프로퍼티로 바뀌었다. BoardSheetTests의 테스트 데이터 준비 코드에서 GetField를 GetProperty로 변경했다.

## 검증 결과

Unity Game 뷰에서 동일 검사 통과. 집 게시판에서 R로 1~4장과 첫 장 복귀, E로 상세 보기, 상세 보기 중 R 무시를 확인했다.

[오류 해결 기록 목차](README.md)
