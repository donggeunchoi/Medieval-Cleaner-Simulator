현장 로딩 직후 비활성 CharacterController에 이동을 요청하던 오류를 해결했다.

## 증상과 재현 조건

FerrymanCottageTests.EachKindOfDirt_NeedsItsOwnTool에서 CharacterController.Move called on inactive controller 발생. FerrymanCottageInterior_Test에서 충돌체가 꺼진 채 FirstPersonPlayer.Update가 실행됐다.

## 원인과 수정

단독 현장의 FieldPreview가 로딩 후 이동 스크립트를 다시 켤 때 청소 검사용 충돌체는 비활성 상태로 남을 수 있다. FirstPersonPlayer.Move에서 충돌체가 꺼져 있으면 누적 낙하 속도를 초기화하고 해당 프레임의 이동을 생략한다. 충돌체를 강제로 켜지 않는다.

## 검증 결과

기존 청소 검사와 오두막 계단·지도, 상점 보행, 이동·일시정지·설정·복귀 검사를 다시 실행해 4건 모두 통과했다. 오류 로그 무시 설정은 사용하지 않았다.

[오류 해결 기록 목차](README.md)
