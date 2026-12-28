Unity 개발 환경의 에디터 버전, 공통 패키지, 씬 구성과 빌드 시작 순서를 관리한다.

[기능 목차](README.md)

## 프로젝트 열기

Unity Hub에서 저장소 안의 `Medieval Cleaner Simulator` 폴더를 추가하고 Unity `6000.4.0f1`로 연다. Universal 3D 템플릿의 렌더 설정과 입력 설정을 사용한다. 기능별 에셋은 `Assets/_Project` 아래에 둔다.

## 프리팹 관리

프로젝트의 프리팹은 `Assets/_Project/Prefabs/` 아래 기능별 폴더에 둔다. `Managers`, `Economy`, `Player`, `Interaction`, `Dirt`, `UI/Lobby`, `Art/Corpse`, `Art/CommonDust`, `Art/House`로 구분하고, 건물은 `Art/House` 아래에서 종류별로 나눈다. 메시·재질·텍스처와 스크립트는 기존 기능 폴더에 둔다. 이동 시 프리팹과 `.meta`를 함께 옮겨 GUID를 보존하고 경로를 직접 지정하는 코드도 갱신한다.

- 변경: 프로젝트의 프리팹 84개와 각 `.meta`를 새 폴더로 옮기고, 로비 UI 통합 검사의 프리팹 경로를 갱신했다. `AGENTS.md`에 새 프리팹 배치와 이동 기준을 추가했다.
- 검증: 84개 프리팹과 메타 파일 내용을 이동 전과 비교하고 GUID 중복이 없음을 확인했다. 새 작업 공간의 Unity 6000.4.0f1 EditMode에서 `LobbyIntegrationTests`, `EconomyManagersTests`, `ShopScreenTests` 27건이 통과했다. 최초 임포트 중 기존 ShaderGraph 패키지 컴파일 오류는 API Updater 처리 후 해소됐다.

## 씬 구성

| 씬 | 용도 | 빌드 순서 |
|---|---|---|
| `Assets/_Project/Scenes/Lobby.unity` | 로비 개발 시작점 | 0 |
| `Assets/_Project/Scenes/Main.unity` | 게임 플레이 개발 시작점 | 1 |
| `Assets/_Project/Scenes/TestScenes/Cleaning_Test.unity` | 청소 기능 단독 검증용 | 제외 |

기존 작업에서 테스트 씬 13개를 `Assets/_Project/Scenes/TestScenes/`로 이동했다. 새 기능을 확인할 때는 기존 게임 씬·공용 검증 씬·프리팹·자동 테스트를 재사용하며, 검증용 씬을 자동 생성하거나 복제하지 않는다. 새 테스트 씬은 사용자가 생성을 명시적으로 요청한 경우에만 이 폴더에 만든다. Build Profiles의 Scene List에는 Lobby와 Main만 있는지 확인한다. 기존 테스트 씬은 유지하며, 통합·삭제가 필요하면 [파일 정리 가이드](../file-organization.md)를 따른다.

Lobby의 게임 시작 버튼을 누르면 Main으로 이동한다. Main은 [주인공 집](first-morning.md)에서 Player 프리팹의 1인칭 카메라로 시작한다.

## 패키지와 검증

- `Packages/manifest.json`과 `Packages/packages-lock.json`은 공식 UniRx 7.1.0 패키지를 Git 커밋 `6baeccf6c544c155497164327cca72f28163a578`에 고정한다. 처음 복원할 때는 Git과 GitHub 연결이 필요하다.
- Package Manager의 프로젝트 패키지 목록에서 UniRx를 확인한다. Build Profiles의 Scene List에서 Lobby와 Main의 순서를 확인한다. Cleaning_Test는 Project 창에서 직접 열어 Play 한다.
- Unity 배치 검증에서 세 씬을 각각 열어 활성 카메라를 확인했다. 빌드 씬 순서, 테스트 씬 제외, UniRx의 값 발행과 구독 수신도 확인했다.
- PlayMode 검증에서 Lobby와 Main을 차례로 로드하고 활성 씬 이름과 카메라를 확인했다. [Test Runner 임시 씬 검증 기록](../troubleshooting/playmode-build-scene-count.md)

## 검증 환경 재사용 규칙

- 변경 파일: `AGENTS.md`, `docs/developer-workflow.md`, `docs/file-organization.md`, 이 문서.
- 결정: 기능별 새 Test 씬 생성 의무를 제거하고 기존 환경 재사용을 기본으로 한다. 새 테스트 씬은 사용자 명시 요청이 있을 때만 만든다. PR #78의 기존 승인된 탐색 씬은 유지하며, 기존 씬이나 테스트를 삭제하지 않았다.
- 검증: 문서 간 규칙 일치, 로컬 Markdown 링크 대상과 `git diff --check`를 확인했다. 이번 규칙 변경에는 Unity 코드·에셋 변경이 없어 Unity 검사는 추가로 실행하지 않았다.
