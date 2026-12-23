검증 프로젝트를 열 때 UnityEditor.Search.SearchDatabase에서 발생한 인덱스 범위 예외를 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1로 UI 검증 사본을 열고 Lobby에서 Play 진입 시 `Start Indexing on Editor startup` 직후 `ArgumentOutOfRangeException: Index was out of range.`가 발생했다. 호출 경로는 `SearchInit.IndexationOnStartup` → `SearchDatabase.GetDefaultSearchDatabase` → `SearchDatabase.EnumerateAll`이었다.

## 원인과 수정

원본에 있는 기본 에셋 검색 정의 `UserSettings/Search.index`가 검증 사본에 없었다. `Assets/_Project/Editor/EnsureSearchIndex.cs`가 에디터 초기화 시 파일이 없을 때만 같은 폴더의 `DefaultSearchIndex.json`을 복사한다. 기존 설정과 Library 캐시는 유지한다. UserSettings는 로컬 폴더이므로 Git에 포함하지 않는다.

## 검증 결과

기본 검색 정의 복원 후 같은 실행 경로에서 Assets 인덱싱 시작과 Library/Search 인덱스 파일 생성을 확인했다. 로비부터 의뢰 7회 정산과 마을 복귀까지 33개 화면 확인, 해당 예외 0건. 두 번째 실행에서 Unity Search로 `t:Scene Main`을 검색해 결과 1건이 `Assets/_Project/Scenes/Main.unity`와 일치함을 확인했다. 두 번 모두 검색 인덱스 범위 예외는 발생하지 않았다. 자동 복구 추가 후 기존 사본과 Library·UserSettings가 없는 신규 사본에서 각각 시작했다. 생성된 Search.index가 각 사본의 기본 템플릿과 바이트 단위로 일치했다.

[오류 해결 기록 목차](README.md)
