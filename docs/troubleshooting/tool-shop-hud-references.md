도구 상점 테스트 씬에 새 오염 표시 제어용 Inspector 참조가 누락된 통합 문제를 보완했다.

## 증상과 재현 조건

PR #44의 ToolShopInterior_Test에 PR #46의 VillageInteractionView를 함께 적용한 상태를 정적으로 검사했다. OnQuestChanged가 pollution과 remaining의 alpha를 직접 사용하지만, 기존 상점 씬에는 해당 필드와 CanvasGroup이 없었다. Start에서 호출되는 경로이므로 NullReferenceException을 일으킬 수 있는 구성이다. 수정 전 런타임 오류를 재현했다고 보고하지 않는다.

## 원인과 수정

PR #46은 Main·WorkCycle_Test·Village_Test에만 새 CanvasGroup을 연결했다. 나중에 main에 들어온 ToolShopInterior_Test에도 기존 Cleaning progress·Remaining 오브젝트에 CanvasGroup을 추가하고 VillageInteractionView의 두 Inspector 필드를 연결했다. 런타임 검색·생성이나 구매 코드 변경은 없다.

ForgeSceneTests.VillageInteractionHasConnectedPollutionGroups가 네 씬의 필수 참조를 검사한다. 기존 ToolShopTests는 시작·상품 조준·구매·이동과 E키 구매를 확인한다.

## 검증 결과

정적 확인: ToolShopInterior_Test 오브젝트 ID 중복 및 로컬 참조 누락 없음. Unity 6000.4.0f1에서 네 씬 참조 검사와 기존 상품 8종 조준·구매·이동 검사 통과. E키 구매도 창 모드 가상 입력으로 통과했다. 관련 통합 검사는 배치 164건과 창 모드 3건, 총 167건 통과했다.

재발 확인: 위 네 씬 참조 검사와 ToolShopTests를 실행하고 ToolShopInterior_Test에서 상품 구매 및 상점 내 오염 표시 숨김을 확인한다.

[오류 해결 기록 목차](README.md) · [도구 상점](../features/tool-shop.md) · [씬 병합 기록](lobby-economy-ui-merge.md)
