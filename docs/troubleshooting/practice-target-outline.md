마차 정비사 실습에서 부러진 바퀴를 조준하면 화면이 그려지지 않던 오류를 해결했다.

## 증상과 재현 조건

Windows 빌드에서 마차 정비소의 `Find wheel`처럼 조준 영역만 있는 대상을 바라보면 화면이 멈추거나 비고, 조준하는 동안 매 프레임 `IndexOutOfRangeException: Index was outside the bounds of the array.`가 `MessOutline.Draw`에서 기록된다. 배치 모드 자동 검사에서는 나타나지 않았다.

## 원인과 수정

`MessOutline.Draw`는 조준한 대상의 첫 렌더러 위치로 테두리 굵기를 정한다. 마차 부품은 여러 단계가 같은 자리를 쓰도록 조준 영역과 모습을 다른 오브젝트로 나눴고, 조준 영역 아래에는 렌더러가 없었다. `beginCameraRendering`에서 난 예외라 그 프레임의 카메라 그리기도 중단됐다.

- `PracticeTarget.cs`에 테두리를 그릴 모습 `shapes`를 더하고, `WheelwrightTraining.prefab`의 대상 11개에 연결했다.
- 그릴 모습이 없으면 테두리를 표시하지 않는다.

## 검증 결과

테두리는 게임 창에 포커스가 있을 때만 그려서 배치 검사가 놓쳤다. `LicenseShopTests`가 실습 대상마다 테두리를 직접 그려 보도록 했다. 연결을 비운 프리팹에서는 이 검사가 실패하고, 수정한 프리팹에서는 8건 모두 통과하는 것을 확인했다.

조준 영역과 모습을 나눈 대상을 새로 만들 때는 `shapes`를 연결한다.

[오류 해결 기록 목차](README.md) · [직업 라이선스와 실습](../features/license.md)
