의뢰 로딩 항목을 각각 추가한 두 PR을 합칠 때 검사 기대 개수가 실제 구성보다 작게 남는 문제를 해결했다.

## 증상과 재현 조건

PR #73과 #74를 main `40a7683` 위에서 합친다. 두 PR 모두 FirstMorningTests의 기대 개수를 14에서 15로 바꾸어 Git은 같은 수정으로 자동 병합한다. 하지만 QuestLoading.prefab에는 11번 납골당과 40번 양봉장이 함께 추가되어 실제 항목은 16개다. 병합 직후 파일을 정적으로 대조해 불일치를 확인했으며, 수정 전 Unity 검사를 실패시켜 재현한 것은 아니다.

## 원인과 수정

`Assets/_Project/Tests/Editor/FirstMorningTests.cs`의 기대 개수를 16으로 맞추었다. 기존 사진·봉인 참조 검사에 의뢰 번호 중복 방지와 11·40번 동시 보존 검사도 추가했다. 게임 코드, 현장 데이터, 씬 및 프리팹의 양쪽 변경은 그대로 유지한다.

기존 Crypt_Test의 11번 덮어쓰기는 data[10]을 유지하며 40번은 마지막 data[15]다. [로딩 번호 중복 기록](loading-slot-duplicate.md)과는 기대 개수 오류라는 다른 원인이다.

## 검증 결과

정적 확인: 합친 공용 로딩 프리팹은 16개 의뢰 번호를 중복 없이 포함하고 11번과 40번을 모두 보존한다. 변경된 씬·프리팹 9개에서 중복 로컬 ID나 누락된 로컬 참조가 없었다. 각 PR에만 속하는 파일도 원본과 대조해 보존을 확인했다.

Unity 6000.4.0f1 검증: 관련 EditMode 검사 168건 중 배치 164건 통과, 창 모드 전용 4건은 별도 실행해 모두 통과했다. CathedralCryptTests, CryptTests, KnightYardTests, MonasteryApiaryTests, BoardSheetTests, WorkCycleTests, FirstMorningTests, FieldLoadingTests, ForgeSceneTests, EconomyManagersTests, ShopVisitTests, ShopkeeperTalkTests, ToolShopTests, MapBoundaryTests를 실행했다. 상인 대화 검사는 첫 창 모드 실행에서 마우스 이동으로 Inconclusive가 되어 그 한 건을 재실행했고 Passed를 확인했다. 납골당 청소·진입·도면, 훈련장·양봉장 수락·청소·보상·재수락, 양쪽 게시판 R 입력과 상점 출입·대화·구매 입력을 확인했다. 전체 수동 플레이와 프레임 성능 측정은 수행하지 않았다.

재발 확인: 여러 PR이 로딩 항목을 함께 추가하면 합친 상태에서 FirstMorningTests와 FieldLoadingTests를 실행한다. Git 자동 병합 성공만으로 검사 기대값이 맞는다고 판단하지 않는다.

[작업 사이클](../features/work-cycle.md) · [오류 해결 기록 목차](README.md)
