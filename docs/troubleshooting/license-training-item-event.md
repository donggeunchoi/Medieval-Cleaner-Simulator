상점 관리인 실습에서 국경 요새 변경과 병합한 뒤 발생한 HandItem.Collected 컴파일 오류를 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1에서 main 029d05c를 열면 TrainingCourse.cs 41행에 CS1061: 'HandItem' does not contain a definition for 'Collected'가 발생해 Play와 테스트가 중단된다.

## 원인과 수정

#83의 실습은 Collected를 구독했다. #84가 수레 인계와 물건 배치에도 알림을 보내도록 이벤트를 Changed로 바꾸면서 병합 후 이름이 어긋났다. Assets/_Project/Features/Economy/Scripts/TrainingCourse.cs에서 실습 쓰레기의 Changed를 구독한다. 완료 개수는 기존처럼 IsCollected로 계산한다.

## 검증 결과

이벤트 구독 변경 후 Unity 배치 모드에서 LicenseShopTests, ShopScreenTests, BorderFortTests, BorderFortFieldTests, EconomyManagersTests.QuestLetters_ReadFromCsv, WorkCycleTests.BorderFortRunsFromBoardToReward 총 16건 통과. 관리인 구매·실습 재개·자격 획득과 59번 보상까지 포함한다.

플레이어 회전 수정까지 포함해 창 모드에서 위 검사와 ShopVisitTests 총 17건을 실행했다. 16건 통과, 포커스 상실로 판정하지 못한 상점 E키 검사는 게임 창에 포커스를 맞춰 단독 재실행 후 통과했다. 개별 PR에서 실패했던 갈퀴 카드와 봉랍·그을음 검사는 최종 창 모드에서 통과했다. 초기 실패의 원인은 확정하지 않았다.

[오류 해결 기록 목차](README.md)
