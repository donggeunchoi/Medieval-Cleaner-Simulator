집 게시판에서 첫 청소 전에 64번 자수방 의뢰서가 보이던 문제를 수정했다.

## 증상과 재현 조건

Main에서 일어난 직후 바닥 발자국을 닦기 전에 집 게시판을 확인한다. 상점 이동과 자수방을 함께 적용한 버전에서 64번 한 장이 먼저 보였다.

## 원인과 수정

QuestPapers.prefab의 의뢰서가 11장으로 늘었지만 Main.unity의 Home quest papers 인스턴스에는 기존 10장만 비활성화 설정이 있었다. 같은 인스턴스의 Letter 64에도 기존과 동일한 비활성화 설정을 추가했다. 마을 게시판은 변경하지 않았다.

## 검증 결과

Unity 6000.4.0f1 통합본의 WorkCycleTests.HomeBoardRunsEachLetterAndReturnsHome에서 첫 청소 전 빈 게시판 검사가 실패했다. 수정 후 같은 검사에서 첫 청소 전 0장, 청소 후 13번 한 장, 마구간 완료 후 64번을 포함한 후속 의뢰 표시를 확인했다.

## 재발

2026-12-24 04번과 65번 의뢰서를 더하면서 같은 원인으로 두 장이 먼저 보였다. Home quest papers의 Letter 04와 Letter 65에도 비활성화 설정을 추가했고, 같은 검사가 실패에서 통과로 바뀌었다. QuestPapers.prefab에 의뢰서를 더할 때는 Main의 Home quest papers에서 새 의뢰서를 꺼 둔다.

[오류 해결 기록 목차](README.md)
