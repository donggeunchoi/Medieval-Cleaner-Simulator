상점 자동 검사에서 레이아웃 갱신 전 클릭이 누락되던 문제를 해결했다.

## 증상과 재현 조건

4K Game 뷰에서 ShopScreenTests.BuyThroughScreen_ShowsReasonThenPurchases 실행 시 EarnButton과 가구 배치 버튼의 UI 레이캐스트 실패.

## 원인과 수정

ShopScreenTests에서 캔버스 배치를 갱신한 뒤 클릭 좌표를 읽고 가구 구매·배치 직후 다음 프레임을 기다린다. ShopScreen에서 라이선스 탭을 제외한 일반 상품의 판매·배치 버튼을 유지한다.

## 검증 결과

동일한 환경에서 부족 사유, 구매, 배치와 회수까지 통과했다.

[오류 해결 기록 목차](README.md)
