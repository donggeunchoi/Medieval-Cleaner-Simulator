저장 XML을 다시 읽을 때 들여쓰기 공백으로 검증에 실패한 문제를 해결했다.

## 증상과 재현 조건

Unity EditMode에서 UserProgressTests를 실행하면 첫 기록에서 InvalidDataException이 발생해 사용자 진행 테스트 7건이 실패했다. 파일 잠금 문제와 달리 임시 파일을 열 수 있었지만 검증 이후 본파일로 교체되지 않았다.

## 원인과 수정

UserProgressFile.ReadDocument의 XmlReader가 보존한 요소 사이의 공백 때문에 XNode.DeepEquals가 메모리의 스냅샷과 다른 것으로 판단했다. IgnoreWhitespace를 켜고 DTD 차단과 문서 크기 제한은 유지했다. [파일 잠금 문제](user-progress-test-lock.md)와 별도 원인이다.

## 검증 결과

동일한 Unity 6000.4.0f1 편집 모드 검사에서 44/51 → 51/51 통과. 저장 버전 1 → 2 이전, 백업 복구, 보유 한도, 완료 이력, 거래 키, 초기화 재검증 포함.

[오류 해결 기록 목차](README.md)
