게시판의 의뢰 색인과 조준 대상이 초기화 전 검사에서 잘못되던 문제를 해결했다.

## 증상과 재현 조건

EconomyManagersTests에서 의뢰 목록을 주입하면 LetterById에서 NullReferenceException이 발생했다. BoardTargetsTwelvePapersOnEachSheet에서는 두 번째 장 첫 종이를 조준했을 때 12 대신 -1을 반환했다.

## 원인과 수정

QuestManager의 색인이 Awake에서만 생성되고 VillageInteractionView가 Start 전에도 첫 장만 검사했다. 의뢰 목록 할당 시 색인을 만들고 장 정보가 준비되기 전에는 활성 종이를 검사한다.

## 검증 결과

경제 4건과 게시판 3건을 포함한 편집 모드 검사 90건 재실행 통과.

[오류 해결 기록 목차](README.md)
