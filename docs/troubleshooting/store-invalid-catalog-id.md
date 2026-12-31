상점과 금화 계약에서 잘못된 입력을 거부하도록 변경했다.

## 증상과 재현 조건

빈 문자열, null, 미등록 ID에 대해 상품 구매와 계약 해금 조회 시 ArgumentNullException 또는 KeyNotFoundException 발생. 실습 보유 조회도 null에서 예외 발생.

## 원인과 수정

StoreManager의 상품, 자격증, 계약과 장비 조회를 보호하고 누락된 장비 목록을 거부한다. UserManager의 실습 보유·단계 조회도 검사한다. 정상 입력은 기존 조건으로 처리한다.

## 검증 결과

EconomyManagersTests와 LicenseShopTests의 잘못된 입력 9건 중 수정 전 7건 실패, 수정 후 9건 통과. 거래 전후 잔액·장부, 계약 미시작 확인.

[오류 해결 기록 목차](README.md)
