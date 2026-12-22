오염과 창문에서 Play 전 편집 화면일 때 얼룩이 흰 사각형으로 보이던 증상을 해결했다.

## 증상과 재현 조건

Player_Test를 열고 Play를 누르지 않은 채 Scene 뷰에서 DryDust, FreshBlood 등을 보면 흰 판만 보였다. Play를 누르면 정상 색으로 표시됐다. 오류 메시지는 없었다.

## 원인과 수정

DirtSurface.cs가 텍스처를 실행 시의 Awake에서만 만들어, 편집 중에는 재질의 기본 흰 텍스처가 쓰였다. ExecuteAlways를 적용하고 편집 중에는 OnEnable에서 같은 그림을 만들어 표시하며 OnDisable에서 지운다. Inspector에서 오염 종류를 바꾸면 OnValidate가 다시 그린다. 텍스처는 HideFlags.DontSave라 씬에 저장되지 않는다. 실행 중의 생성과 제거 방식은 유지했다.

## 검증 결과

Unity 6000.4.0f1에서 Player_Test를 열어 오염 18곳 모두 Play 전에 텍스처가 표시됐다. 열기만 했을 때 씬이 변경 상태가 되지 않았고, 다시 저장한 씬에 텍스처가 포함되지 않았으며 줄 끝 공백 외의 내용이 같았다. 컴포넌트를 다섯 번 껐다 켜도 텍스처 수는 18개로 유지됐다. Play 모드에서 메서드를 직접 호출해 바닥·표면 오염 17곳의 도구별 제거와 창문 닦기를 확인했다.

재발 확인: DirtSurface를 상속한 새 오염을 추가하면 Play 전에 Scene 뷰에서 색이 보이는지 확인한다. Project 창의 프리팹 썸네일은 이 미리보기 대상이 아니다.

[오류 해결 기록 목차](README.md) · [오염](../features/dirt.md)
