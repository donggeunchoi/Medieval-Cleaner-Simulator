실습 이력 처리에서 잘못된 입력으로 발생하던 예외를 해결했다.

## 증상과 재현 조건

LicenseShopTests에서 미등록 번호를 전달하면 ArgumentNullException 또는 KeyNotFoundException이 발생했다. 미구매 과정도 조작 이력이 남았다.

## 원인과 수정

UserManager에서 실습 보유와 단계 범위 검증 전에 등록 정보를 조회하고 조작을 추가했다. 보유 여부와 단계를 먼저 검사하고 유효한 학습만 저장한다.

## 검증 결과

미등록·빈 번호·null 3건과 미구매 과정 1건을 재검사해 모두 통과했다.

[오류 해결 기록 목차](README.md)
