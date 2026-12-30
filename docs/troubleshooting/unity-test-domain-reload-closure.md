Unity EditMode 통합 검사에서 Play 모드 진입 후 캡처된 지역 변수를 사용할 때 발생한 NullReferenceException을 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1에서 `ForgeSceneTests.PlayerHudIncludesNewDirtAndReachesComplete` 실행 중 `yield return new EnterPlayMode()` 이후 거미줄 변수 할당에서 NullReferenceException이 발생했다. 오염 69개, 창문 3개와 HUD의 초기 잔여 수 검사는 먼저 통과했다.

## 원인과 수정

뒤쪽의 `floors.Where(_floor => _floor != cobweb)`가 지역 변수 `cobweb`를 캡처했다. 컴파일러가 만든 캡처 객체는 Play 진입 전 만들어지며 도메인 재로드 후 테스트 열거자 재개 시 유지되지 않았다. 이름을 오염 종류로 바꾸어 선택해도 동일한 변수 할당에서 실패했다.

`Assets/_Project/Tests/Editor/ForgeSceneTests.cs`에서 캡처 람다 대신 `foreach`와 `if (floor == cobweb)`를 사용했다. 게임 코드와 오염 데이터는 바꾸지 않았다. UnityTest의 Play 전환을 가로지르는 지역 변수는 캡처 람다에 보관하지 않는다.

## 검증 결과

수정 후 같은 Unity 버전의 EditMode에서 기존 45건과 신규 통합 2건, 총 47건 모두 통과했다. 실패·건너뜀 0건이고 종료 코드는 0이었다. 해당 검사는 오도구 차단과 HUD의 0→1→95→100%를 끝까지 확인했다.

재발 확인: 도메인 재로드를 켠 상태에서 위 UnityTest를 실행한다. Play 전환을 추가하는 검사에서는 이후 실행할 람다가 지역 변수를 캡처하는지 확인한다.

[오류 해결 기록 목차](README.md) · [씬 병합 통합 검사](lobby-economy-ui-merge.md)

WorkCycleTests.HomeBoardRunsEachLetterAndReturnsHome의 기상 대기 변경 시 플레이어 할당에서 같은 오류가 발생했다. 캡처를 Play 진입 후 호출되는 WaitForMovement로 옮겼다. 해당 검사와 작업 순환 5건 재검사 통과.
