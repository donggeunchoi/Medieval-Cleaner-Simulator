사용자 저장 기능의 중복 거래 행 허용 문제를 해결했다.

## 증상과 재현 조건

저장한 XML에서 장부 행을 복제한 다음 이어하기를 실행한다.

## 원인과 수정

UserProgress.ReadRow에서 양의 순번만 확인해 중복을 구분하지 못했다. 복원 시 거래 키마다 1부터 순서대로 읽히는지 검사한다.

## 검증 결과

UserProgressTests.DuplicateLedgerRowRestoresBackup 통과. 중복된 본문 대신 백업의 경험치와 장부 한 행, 완료 의뢰를 복원했다.

[오류 해결 기록 목차](README.md)
