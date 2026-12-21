청소 대상의 오염 종류와 위치별 잔여 오염 상태를 담당한다.

[기능 목차](README.md) · [오염 제거 판정](../../features/systems.md#sys-02)

## 담당 범위

오염 종류, 표면 재질, 접촉 전후의 잔여량을 기록한다. 목표 진척에 반영하는 규칙은 [청소](cleaning.md)에서 다룬다.

## 검증 방법

표면 일부만 청소한 뒤 접촉한 위치와 주변 위치의 오염 상태를 비교한다.

## 작업 기록

<!-- 작업할 때 관련 파일, 결정 사항, 실제 검증 결과와 해결 기록 링크를 여기에 추가한다. -->

### 유리 얼룩

Features/Cleaning의 Scripts/WindowDirt.cs와 WindowGlass.shader, WindowGlass.mat이 창문마다 192×192 텍스처를 보관한다. 닦은 픽셀만 반투명한 유리색으로 바뀐다. 씬 재시작 시 초기화한다. Player_Test에서 가로로 닦은 후 4,184픽셀이 지워졌고 같은 경로를 되짚은 뒤에도 4,184픽셀이었다. [검증 절차](cleaning.md)

### 바닥 먼지와 진흙

FloorDirt.cs는 마른 먼지와 진흙 발자국을 묶음 단위로 관리한다. DirtSurface.cs가 텍스처를 생성하며 바닥은 한 묶음씩 흐려져 사라진다. Player_Test에서 두 종류 모두 옆 묶음이 남았다. [검증 결과](cleaning.md)

DirtSurface.cs에서 창문의 남은 오염 픽셀을 차감한다. Play 모드에서 36,864개 중 한 번 닦은 후 30,835개가 남았고 취소 후 재진입해 전부 지웠을 때 0개가 되어 자동 복귀했다.

FloorDirt.cs에 굳은 때(Crust)와 마른 핏자국(DriedBlood)을 추가했다. 굳은 때는 갈색 균열, 핏자국은 적갈색 번짐과 작은 방울로 구분했다. [작은 솔 검증](cleaning.md)에서 두 오염이 빗자루와 대걸레에 반응하지 않음을 확인했다.

FloorDirt.cs의 FreshBlood는 붉은 웅덩이와 가장자리 반사로 표현한다. DriedBlood는 갈색이 섞인 거친 얼룩으로 유지한다. [두 오염의 도구별 검증](cleaning.md)

FloorDirt.cs에서 젖은 피는 대걸레로 직접 닦으며 주변에 번지지 않는다. [검증 결과](cleaning.md)
