은화 의뢰 현장에 들어가면 미니맵과 플레이어 핀이 사라지는 문제를 해결했다.

## 증상과 재현 조건

Main 또는 WorkCycle_Test에서 13번 의뢰를 수락하면 왼쪽 위 지도 전체가 사라졌다.

## 원인과 수정

WorkCycle의 villageOnly 배열에 MapFrame 전체가 연결돼 있었다. 두 씬에서 Village_Test-Plan만 연결하고 마구간·종탑·빵집 도면을 MapFrame 아래에 배치했다. FieldHudView가 현장 사본의 로컬 좌표로 위치를 환산해 기존 핀을 갱신한다.

## 검증 결과

Main 플레이에서 13·03·66번 수락 후 각각 해당 도면과 핀을 확인했다. 보상 후 마을 지도 복원도 확인했다. WorkCycleTests.cs에서 세 도면과 복귀 상태를 검사한다.

[오류 해결 기록 목차](README.md)
