# Medieval-Cleaner-Simulator

현재 개발 중인 Medieval Cleaner Simulator는 중세 시대를 배경으로 한 청소 시뮬레이션 게임입니다.

개발에 사용하는 Unity 에디터 버전은 `6000.4.0f1`입니다.

## 개발 문서

- [개발자와 AI의 작업 원칙](docs/developer-workflow.md)
- [기능별 작업 문서 트리](docs/features/README.md)
- [오류 해결 기록 목차](docs/troubleshooting/README.md)
- [게임 기획서](features/README.md)
- [공통 개발규칙](AGENTS.md)

## Unity에서 실행하는 방법

- 전체 게임은 **로비씬**을 열고 **Play**를 누릅니다. 로비에서 로그인하고 게임을 시작하면 실제 플레이를 진행하는 **메인씬**으로 이동하는 구성입니다.
- 한 기능만 확인할 때는 해당 기능의 `<기능명>_Test` 씬을 열고 **Play**를 누릅니다. 예를 들어 청소 기능의 테스트 씬 이름은 `Cleaning_Test`입니다. 이런 테스트 씬은 빌드 씬 목록에서 제외합니다.

모두 파이팅입니다.
