의뢰 게시판에서 18번 의뢰서의 보상이 실제와 다르게 표시되던 문제를 해결했다.

## 증상과 재현 조건

13번을 끝낸 뒤 집이나 마을 게시판에서 18번 항구 생선 가판대를 본다. 종이에는 은화 17닢으로 적혀 있지만 의뢰를 마치면 25닢을 받는다.

## 원인과 수정

게시판 종이의 보상은 QuestPapers.prefab에 직접 적은 글자이고, 지급액은 QuestLetters.csv에서 읽는다. 보상을 25닢으로 올릴 때 CSV만 바뀌었다. QuestPapers.prefab의 Letter 18 아래 Silver 글자를 은화 25닢으로 고쳤다.

## 검증 결과

WorkCycleTests의 BoardTargetsTwelvePapersOnEachSheet(당시 이름 BoardTargetsTwelveIndividualPapers)가 게시판의 모든 종이에 적힌 보상을 CSV와 비교하도록 했고, Main과 WorkCycle_Test에서 통과했다. 게시판을 촬영해 25닢 표시를 확인했다. 보상을 바꿀 때는 CSV와 종이의 글자를 함께 고치고 이 검사를 실행한다.

[항구 생선 가판대](../features/herring-quay.md) · [오류 해결 기록 목차](README.md)
