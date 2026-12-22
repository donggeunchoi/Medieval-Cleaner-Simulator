Lobby 씬에서 경제 매니저와 로비 UI를 함께 추가할 때 발생한 Git 병합 충돌을 해결했다.

## 증상과 재현 조건

PR #18의 경제 매니저를 main에 반영한 뒤 PR #19의 로비 UI를 병합하면 `CONFLICT (content)`가 `Assets/_Project/Scenes/Lobby.unity`에 발생했다. main은 `042413c`, 로비 UI 커밋은 `04d9a84`였다.

## 원인과 수정

두 브랜치가 씬 파일 끝의 오브젝트 영역과 `SceneRoots`에 각각 다른 항목을 추가했다. 한쪽만 선택하면 경제 매니저 또는 UI가 누락된다.

- 양쪽 충돌 영역의 내용을 함께 보존했다. 경제 매니저 프리팹 인스턴스와 로비 UI 오브젝트, 세 개의 추가 루트 참조를 모두 유지했다.
- PR #19의 모든 기존 오브젝트 블록이 동일하고, 경제 매니저 프리팹 참조가 유지되는지 비교했다. 기존 GUID와 스크립트 동작은 변경하지 않았다.
- `Assets/_Project/Tests/Editor/LobbyIntegrationTests.cs`에 두 기능의 동시 배치, Inspector 참조, 설정·크레딧 및 게임 시작 후 경제 상태 유지 검사를 추가했다.

## 검증 결과

- 텍스트 구조 검사: 충돌 표시 없음, 중복 오브젝트 ID 없음, 씬 내부 참조 누락 없음.
- Unity 6000.4.0f1 배치 EditMode에서 `EconomyManagersTests;ShopScreenTests;LobbyIntegrationTests` 26건 모두 통과(실패·건너뜀 0), 테스트 실행 종료 코드 0.
- 신규 2건은 두 기능의 동시 배치, 스크립트 누락 및 Inspector 참조, 설정·크레딧 조작, 게임 시작 버튼의 Main 전환과 100금화·1작업일 유지까지 검사했다. 기존 시험은 Lobby 재진입 시 중복 매니저 제거와 상점 구매를 포함한다.
- 최초 임포트 중 ShaderGraph 패키지의 GUID 컴파일 오류가 있었으나 Unity API Updater 자동 변환 후 컴파일과 테스트가 완료됐다. 생성된 패키지 캐시와 임포터 설정 변경은 커밋하지 않았다.
- 버튼 이벤트와 입력을 자동으로 전달한 검사이며 실제 장치 조작과 독립 실행 빌드 종료는 제외했다.

## 재발 확인 방법

Test Runner의 EditMode에서 `LobbyIntegrationTests`, `EconomyManagersTests`, `ShopScreenTests`를 실행한다. Lobby 씬을 직접 검토할 때는 경제 매니저와 메뉴가 함께 있는지 확인하고, 설정·크레딧을 열었다 닫은 뒤 게임 시작으로 Main에 이동한다. 경제 매니저는 하나만 유지되어야 한다.

[오류 해결 기록 목차](README.md)

[후속 로비 프리팹·메시 검증](lobby-ui-assets.md)
