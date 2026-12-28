최대 평판에서 사용자 레벨이 음수가 되던 문제를 해결했다.

## 증상과 재현 조건

평판을 2147483647까지 올리면 레벨이 -2147483648로 바뀌었다.

## 원인과 수정

UserManager.Level이 평판에 1을 더해 정수 범위를 넘었다. 레벨은 정수 최댓값에서 멈춘다. StoreManager.Settle에서도 평판이나 금화 보상이 한도를 넘으면 반영 전에 거부한다. 월세는 곱셈을 64비트로 계산한다.

## 검증 결과

LevelStaysPositiveAtMaximumReputation, ContractRewardOverflowKeepsRunAndLedger, RentAtMaximumBalanceUsesFullGoldAmount 검사 통과. 평판 2147483647에서 레벨 2147483647을 확인했다. 금화·평판 초과 정산 거부와 재시도, 금화 상한에서 월세 계산도 통과했다.

[오류 해결 기록 목차](README.md) · [기능 문서](../features/user.md)
