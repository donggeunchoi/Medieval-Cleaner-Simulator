라이선스 실습의 편집 모드 검사에서 `WaitForSeconds`가 기다리지 않아 떨어지는 가지가 제자리에 있는 것으로 보고되던 문제를 해결했다.

## 증상과 재현 조건

`LicenseShopTests.OvergrowthFallsToTheGroundWhenCut`에서 가지를 자르고 `yield return new WaitForSeconds(1.2f)` 다음에 높이를 검사했다. 가지가 바닥에 닿아야 하지만 `Twig 1가 바닥에 닿는다. Expected: less than 8.19999981f But was: 9.16894245f`로 실패했다.

## 원인과 수정

EditMode의 `[UnityTest]`는 `EnterPlayMode`로 플레이 상태에 들어가도 `WaitForSeconds`를 기다리지 않고 바로 다음 프레임으로 넘어간다. 실패하지 않는 검사에 쓰면 기다린 것처럼 보여 확인이 빠진다. `HallGateReturnsToWhereThePlayerCameFrom`에도 같은 대기가 있었다.

`LicenseShopTests.cs`에 `Time.time`이 지날 때까지 프레임을 넘기는 `WaitForGameTime`을 만들고 두 검사에 적용했다.

## 검증 결과

Unity 6000.4.0f1 배치 모드에서 가지 9개가 모두 바닥에 닿는 것을 확인했고 정문 검사도 통과했다. 시간이 필요한 새 검사에는 `WaitForSeconds` 대신 `WaitForGameTime`을 쓴다.

[오류 해결 기록 목차](README.md) · [직업 라이선스](../features/license.md)
