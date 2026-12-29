현장 청소 자동 검사에서 로딩이 끝나는 순간 조준이 풀려 오염이 지워지지 않던 실패를 해결했다.

## 증상과 재현 조건

PR #85 병합 뒤 Unity 6000.4.0f1 배치 모드에서 전체 검사를 실행하면 46건이 실패했다. 모두 `QuestCleanupDriver`의 `CleanAll` 또는 `PullClear`를 쓰는 현장 검사다. 청소 검사는 `Expected: False But was: True`, 걷어 내기 검사는 `Expected: True But was: False`로 끝난다. 실제 플레이에서는 나타나지 않는다.

## 원인과 수정

`QuestCleanupDriver.AimAt`은 플레이어 몸을 두고 카메라만 대상 앞으로 옮겼다. 단독 현장 씬은 로딩 화면이 끝나면 `FieldPreview.Restore`가 `FirstPersonPlayer`를 다시 켠다. #85부터 이때 카메라의 로컬 X·Z를 초기 위치로 되돌리므로, 검사 도중 카메라가 몸 위치로 돌아가 대상을 놓쳤다. 되돌리는 순간의 호출 스택으로 확인했다.

`AimAt`이 카메라와 몸을 함께 옮기도록 바꿨다. 카메라가 늘 몸과 함께 있는 실제 플레이와 같다. `FirstPersonPlayer`는 바꾸지 않았다.

## 검증 결과

85번의 시점 수정만 뺀 상태에서는 같은 18건이 통과하고, 순수 main에서는 10건이 실패하는 것을 먼저 확인했다. 수정 후 실패했던 현장을 포함한 71건이 통과했다. 이어서 전체 검사를 다시 실행했다. [검증 결과](../features/license.md)

새 현장 검사에서 시점을 옮길 때는 카메라의 위치를 직접 바꾸지 말고 `QuestCleanupDriver.AimAt`을 쓴다.

[오류 해결 기록 목차](README.md) · [카메라 회전 중심 복구](player-look-pivot.md) · [충돌 보정 후 조준](gate-ink-aim.md)
