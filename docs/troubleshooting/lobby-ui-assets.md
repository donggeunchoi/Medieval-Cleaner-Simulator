로비 UI의 벡터 메시를 프로젝트에 포함해 최초 임포트 때 생성되는 하위 에셋에 대한 화면 표시 의존성을 제거했다.

## 증상과 재현 조건

PR #19 병합 후 UI가 보이지 않는다는 보고가 있었다. main 46185b1을 별도 작업 폴더에서 Unity 6000.4.0f1로 임포트한 결과, Lobby UI는 활성 상태였고 벡터 32개와 텍스트 19개의 참조가 모두 유효했다. 보고된 환경의 누락 현상은 재현되지 않아 직접 원인은 확정할 수 없다.

## 원인과 수정

기존 ForgeVector는 .forgelayers 임포터가 생성한 하위 메시를 직접 참조했다. geometry가 누락되면 OnPopulateMesh가 도형을 그리지 않고 반환한다. 이 경로에서 생길 수 있는 누락을 방지했다.

- 기존 05-Forge 원본 4개에서 생성한 메시 9종을 Features/UI/Lobby/Meshes에 Unity 에셋으로 저장했다. LobbyUI.prefab은 이 메시와 저장소의 글꼴·음원·고지문을 직접 참조한다.
- Lobby.unity의 기존 메뉴를 연결된 프리팹 인스턴스로 교체했다. 기존 카메라·입력·경제 매니저를 유지했다. SVG 및 .forgelayers 파일도 같은 프로젝트에 보존했다.
- 로비에 사용하는 SVG 4개와 Screens_lobby.forgelayers의 임포터 설정을 기존 GUID로 기록했다.

## 검증 결과

- 원본 04d9a84와 프리팹의 하위 RectTransform 110개 경로·앵커·피벗·크기·위치·회전·스케일 비교 일치.
- LobbyIntegrationTests에서 편집 모드의 프리팹 의존성, SVG와 메시의 정점·색상·삼각형 일치, 플레이 모드의 메뉴 그래픽 정점 생성 여부를 확인한다. SVG 변경 시 해당 메시도 함께 갱신한다.
- 같은 증상 확인 시 해당 브랜치의 Assets/_Project/Scenes/Lobby.unity를 열고 Lobby UI 인스턴스와 Menu 활성 상태, Console의 첫 컴파일 오류, ForgeVector의 Geometry와 Text의 Font 참조를 함께 확인한다.

[오류 해결 기록 목차](README.md) · [경제 매니저 병합 기록](lobby-economy-ui-merge.md)
