씬 구성 검증에서 Unity Test Runner의 임시 씬 때문에 PlayMode 테스트가 실패하던 문제를 해결했다.

## 증상과 재현 조건

Lobby와 Main을 등록한 뒤 PlayMode 테스트에서 `SceneManager.sceneCountInBuildSettings`가 2인지 확인하면 실제 값은 3이었다.

## 원인과 수정

Unity Test Runner가 실행 중 생성한 `Assets/InitTestScene*.unity`가 집계에 포함됐다. 에디터 검증에서는 활성 빌드 목록의 경로와 순서를 대조하고, PlayMode 검증에서는 Cleaning_Test의 빌드 인덱스가 -1인지 확인한 뒤 Lobby와 Main을 이름으로 로드했다.

## 검증 결과

Unity 6000.4.0f1에서 에디터의 빌드 목록은 Lobby, Main 순서였다. 수정한 PlayMode 검증을 다시 실행해 테스트 씬 제외, 두 씬의 활성화와 카메라를 확인했다. 1건 통과했다.

[오류 해결 기록 목차](README.md)
