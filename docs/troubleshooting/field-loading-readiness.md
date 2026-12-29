현장 로딩에서 자원 준비가 끝나기 전에 진행률이 오르거나 화면이 닫히는 경로를 제거했다.

## 재현 및 원인

기존 QuestLoadingView는 단계마다 고정 비율을 적용하고 렌더 대기 15초 후 조작을 풀었다. 실제 텍스처나 메시 준비 여부는 검사하지 않았다.

## 수정 및 확인

WorkCycle과 FirstMorning, FieldPreview가 활성화한 현장을 FieldAssets에 전달한다. QuestLoadingView.Begin에서 수집기를 만들어 Unity 직렬화 시 MaterialPropertyBlock 생성 오류도 방지한다. WorkCycle_Test에서 19개 현장을 각각 수락해 0%에서 첫 렌더 후 100% 및 조작 복구, 포기 후 복귀를 확인했다. 재검사 시 Game 창에서 대상 카메라가 렌더되기 전에 100%가 표시되지 않아야 한다.
