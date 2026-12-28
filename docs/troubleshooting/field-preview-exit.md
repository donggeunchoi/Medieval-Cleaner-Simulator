4성 현장 로딩 중 종료할 때 파괴된 플레이어 컴포넌트를 다시 활성화하던 오류를 해결했다.

## 증상과 재현 조건

WoodenWhale_Test에서 로딩 화면이 열린 상태로 에디터를 종료하거나 Crypt_Test와 WoodenWhale_Test에서 이동 검사 직후 Play를 끝내면 MissingReferenceException과 FieldPreview.Restore 호출 기록이 남았다.

## 원인과 수정

씬 해제 순서에 따라 PlayerHands가 FieldPreview보다 일찍 파괴됐다. FieldPreview.cs의 OnDisable과 Restore에서 구독을 해제하고 로딩 화면과 플레이어 컴포넌트가 남아 있는지 확인한 뒤 접근한다.

## 검증 결과

WoodenWhale_Test 플레이에서 로딩을 다시 시작하고 카메라 콜백을 차단한 뒤 조작 복원과 종료를 확인했다. FieldLoadingTests.DisableDuringEntryRestoresControls로 로딩 도중 컴포넌트 비활성화와 조작 복원을 재확인한다.

수정 후 Player_CanWalkDownIntoTheCrypt와 Player_CanWalkIntoTheBelly를 다시 실행해 두 건 모두 통과했다.

DrawGlow에서 종료 후 예외가 반복되면 [스크립트 재로드 후 손 상태 복구](player-hands-reload.md)를 확인한다.

[오류 해결 기록 목차](README.md)
