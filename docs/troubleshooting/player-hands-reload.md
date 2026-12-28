플레이어 상호작용에서 Play 중 스크립트 재로드 후 손과 창문 처리 및 종료 시 반복되던 예외를 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1에서 `EastRampart_Test`를 실행하고 Play를 유지한 채 스크립트를 다시 컴파일한다. 게임 화면에서 시선을 움직이고 포커스를 전환한 뒤 Play를 종료한다.

수정 전에는 `FirstPersonPlayer.Update`, `FirstPersonArms.LateUpdate`, `PlayerHands.UpdateInteraction`과 `OnGUI`에서 NullReferenceException이 반복됐다. 종료할 때 `PlayerHands.OnDisable`에서도 예외가 발생했고 이후 카메라 렌더링마다 `PlayerHands.DrawGlow`에서 MissingReferenceException이 발생했다.

## 원인과 수정

스크립트 재로드 후 Awake가 다시 실행되지 않아 직렬화되지 않는 BareArms와 WindowCleaning이 사라졌다. 종료 시 창문 복원에서 예외가 발생해 렌더링 구독이 남았다.

`Assets/_Project/Core/Player/Interaction/PlayerHands.cs`에서 Arms와 Window를 처음 사용할 때 생성하고 이후 재사용한다. 비활성화할 때 카메라 렌더링 구독부터 해제하고 기존 창문 상태가 있을 때만 복원한다.

비슷한 종료 오류인 [현장 미리보기 종료](field-preview-exit.md)는 씬 해제 순서가 원인이다.

## 검증 결과

Unity 6000.4.0f1의 EastRampart_Test에서 Play 도중 PlayerHands 비활성화·재활성화와 스크립트 재로드를 두 차례 반복했다. 각 재로드 뒤 90프레임 동안 실행하고 Play 종료 및 재진입을 확인했다. 임시 검사 스크립트를 삭제하고 새로 고친 뒤 다시 종료했다. 기존 NullReferenceException과 MissingReferenceException은 모두 0건이었다.

[오류 해결 기록 목차](README.md)
