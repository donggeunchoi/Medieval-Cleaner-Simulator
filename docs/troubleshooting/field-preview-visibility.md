단독 현장 테스트 씬에서 외관의 불필요한 오염 표시와 실내 로딩·지도 표식 누락을 수정했다.

## 증상과 재현 조건

WaterMill, Carpentry, GateScriptorium, ToolShop의 외관 _Test 씬에서 청소 대상이 없는데도 오염 0%와 가득 찬 녹색 막대가 나타났다. 앞 세 건물의 외관·실내에는 현장 로딩 연결이 없었다.

## 원인과 수정

외관은 진행 중인 의뢰가 없지만 Cleaning progress와 Remaining이 활성화돼 있었다. 씬에서 두 오브젝트를 껐다. 도구 상점 내부는 기존 VillageInteractionView가 계속 제어한다.

현장 3종은 FieldPreview와 QuestLoading 프리팹을 Forge HUD에 연결했다. 플레이어 없는 외관은 Inspector의 exteriorCamera로 첫 렌더링을 확인한다. 실내는 기존 플레이어 카메라를 사용하며 FieldHudView와 MapDebrisView가 같은 SurfaceProgressView를 참조한다.

## 검증 결과

Unity 6000.4.0f1 창 모드에서 외관 4곳과 도구 상점 내부의 오염 표시가 숨겨졌다. 실내에서 청소 함수를 호출한 결과 방앗간 11개는 100→55→0%, 목공소 8개와 필경소 10개는 100→50→0%로 바뀌었다. 지도 표식 감소와 녹색 막대 증가를 캡처로 확인했다.

관련 자동 검사 82건 통과. 배치 모드에서 81건을 통과하고 포커스가 필요한 상점 E키 구매 1건은 창 모드에서 통과했다.

재검사 시 ForgeSceneTests의 SceneHasForgeLayout과 PreviewUsesAssignedLetterAndCamera 실행 후 각 씬에서 Play를 누른다. 외관에서 오염과 잔량이 없어야 하며 실내에서는 로딩 후 조작이 가능해야 한다. 마지막 오염 제거 시 잔량 0%, 녹색 막대 가득, 지도 오염 표식 없음이 기대 결과다.

[오류 해결 기록 목차](README.md)
