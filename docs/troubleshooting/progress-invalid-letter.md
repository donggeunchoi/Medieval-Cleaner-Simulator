의뢰서 수락 처리에서 잘못된 입력으로 발생하던 예외를 해결했다.

## 증상과 재현 조건

UserProgressTests.InvalidQuestCannotEnterSave에서 의뢰 객체가 null이면 NullReferenceException이 발생했다.

## 원인과 수정

UserManager.AddQuestLetter가 ID 접근 전에 객체와 등록 여부를 검사하지 않았다. 저장 세션에 연결된 의뢰 목록으로 검증하고 실패 시 수락 목록에 넣지 않는다.

## 검증 결과

잘못된 객체와 미등록 번호를 거부하고 다음 정상 저장과 재실행까지 통과했다.

[오류 해결 기록 목차](README.md)
