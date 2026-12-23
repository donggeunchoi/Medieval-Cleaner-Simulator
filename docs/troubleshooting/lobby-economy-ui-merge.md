Unity 씬에 서로 다른 기능이 오브젝트와 루트 참조를 추가할 때 발생한 Git 병합 충돌을 양쪽 기능을 유지하여 해결했다.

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

## Player_Test에서 같은 원인 재발 · PR #25와 #26

### 재현 조건과 원인

`2109f68`의 HUD와 `74fe53b`의 의뢰 오염을 함께 병합하면 `Assets/_Project/Scenes/TestScenes/Player_Test.unity`의 `SceneRoots` 한 곳에서 내용 충돌이 발생한다. #25는 HUD와 경제 매니저 루트 2개, #26은 오염·창문·천장 관련 루트 13개를 같은 목록 끝에 추가했다. 한쪽을 선택하면 상대 기능이 씬에서 빠진다.

씬 루트만 합쳐도 #25의 HUD에는 기존 오염 61개만 연결된다. #26의 새 바닥 오염·거미줄 9개와 창문 2개도 집계하려면 `FieldHudView`와 `SurfaceProgressView`의 Inspector 목록을 함께 보완해야 한다.

### 수정과 확인 절차

- 양쪽 루트와 모든 기존 오브젝트 블록을 보존했다. 자동 병합된 `FloorDirt.cs`는 #25의 진행률 이벤트와 #26의 새 오염 종류·도구 판정을 함께 유지한다.
- Unity 에디터에서 두 HUD의 `surfaces`에 새 오염 11개를 직접 연결해 각각 72개로 저장했다. 저장 전후를 비교해 기존 두 HUD 블록만 바뀌고 새 오염 참조용 블록 11개만 추가된 것을 확인했다. 런타임 검색이나 자동 참조 생성은 추가하지 않았다.
- `ForgeSceneTests`에 오염 69개·창문 3개, 벽 관통 방지 컴포넌트와 팔 참조 보존, 오도구 차단 및 HUD의 0→1→95→100% 진행 검사를 추가했다. 기존 13개 씬의 참조 검사도 유지한다.
- 정적 검사: 두 PR에서 변경한 직렬화 파일 64개의 로컬 ID 중복·누락 및 참조 GUID 누락 없음. 새 GUID 중복 없음. Main 씬, Unity 버전, Packages와 ProjectSettings 변경 없음.
- Unity 6000.4.0f1 배치 EditMode에서 EconomyManagersTests·ShopScreenTests·LobbyIntegrationTests·ForgeSceneTests 총 47건 통과, 실패·건너뜀 0건, 종료 코드 0. 기존 45건과 신규 통합 2건을 포함한다. 최초 신규 검사 코드의 도메인 재로드 문제는 [별도 기록](unity-test-domain-reload-closure.md)처럼 수정 후 전체를 다시 실행했다.
- 실제 마우스·키보드 조작, 소매 외형의 모든 화면 비율, 독립 실행 빌드는 이번 통합 검사에 포함하지 않는다.

재발 확인: EditMode에서 `ForgeSceneTests`, `EconomyManagersTests`, `ShopScreenTests`, `LobbyIntegrationTests`를 실행한다. 새 청소 대상을 씬에 배치하면 두 HUD의 surfaces 목록에도 연결한다. Player_Test에서 새 오염을 지정 도구로 청소하고 HUD 잔여 수가 감소하는지 확인한다.

## Main·WorkCycle_Test에서 같은 원인 재발 · PR #45와 #46

- 재현: `a1b8ec9`의 필경소 현장·지도와 `2ebaecb`의 상인·HUD를 최신 main `e47ce9b`에 함께 병합하면 두 씬의 파일 끝 오브젝트와 SceneRoots가 충돌한다.
- 해결: YAML 오브젝트 ID별로 공통 조상과 양쪽 변경을 대조했다. 필경소 현장·Plan 16, Main 상인·대화 UI, HUD CanvasGroup과 두 쪽 루트를 모두 유지했다. 기존 GUID와 객체 ID를 바꾸지 않았다. 작업 사이클 문서도 두 변경을 보존했다.
- 정적 확인: Main 2,519개, WorkCycle_Test 777개 오브젝트 블록의 중복 ID·누락된 로컬 참조 없음. 필경소 연결 뒤 추가된 Main 218줄·WorkCycle_Test 29줄은 #46 원본의 추가량과 같다.
- 재발 확인: GateScriptoriumTests, WorkCycleTests, ForgeSceneTests와 기존 상점·로비 검사를 실행한다. 필경소 10곳 청소·보상·재수락과 마을의 상인 대화 및 오염 표시 숨김을 함께 확인한다.
- 검증: Unity 6000.4.0f1 배치 164건 통과, 화면 포커스가 필요한 2건과 별도 Main 통합 검사 1건은 창 모드에서 통과. 합계 167건, 실패 0건. 두 실행 모두 종료 코드 0.
