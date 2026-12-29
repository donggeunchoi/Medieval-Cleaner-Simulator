사용자 진행 복원 테스트에서 두 번째 인스턴스가 저장 파일을 열지 못해 잔액과 경험치가 0으로 보이던 문제를 해결했다.

## 증상과 재현 조건

Unity EditMode에서 경제 매니저 프리팹을 만들고 테스트 코드로 저장 파일을 연다. 경험치 12.25를 저장한 뒤 프리팹을 DestroyImmediate로 파괴하고 같은 경로를 다시 열면 경험치가 0이었다. 임시 폴더 정리 중에도 `The process cannot access the file 'user-progress.xml.lock' because it is being used by another process.`가 발생했다.

## 원인과 수정

편집 모드 테스트가 직접 연 파일의 핸들이 첫 인스턴스에 남았다. 두 번째 인스턴스는 동시 쓰기 방지 잠금을 얻지 못했다. `Tests/Editor/UserProgressTests.cs`에서 테스트 인스턴스를 교체하거나 정리하기 전에 파일을 명시적으로 Dispose한다. 실제 Play에서는 UserManager.OnDestroy가 같은 핸들을 닫는다.

## 검증 결과

Unity 6000.4.0f1에서 같은 경로로 파일을 다시 열어 손상본의 백업 경험치 12.25와 보유품·훈련·의뢰의 왕복을 확인했다. 실제 로비 Play 재시작과 첫 아침 검사를 포함한 재검 7건이 모두 통과했다.

[사용자 진행 저장](../features/user-progress.md) · [오류 해결 기록 목차](README.md)

### 로비 검사 재실행

첫 게임 검사에서 Play 전환 전에 저장한 지역 변수 경로가 전환 후 null이 되어 Path.Combine이 실패했고 종료 전 임시 폴더 정리에서 잠금 오류가 뒤따랐다. LobbyIntegrationTests.cs에서 전환 뒤 같은 SessionState 경로를 다시 읽게 했다. Game 뷰에 포커스를 둔 로비·복원·포기 8건 재실행에서 경로 및 잠금 오류 없이 통과했다.
