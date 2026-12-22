작업 도구별 사용 조건과 접촉 범위를 담당한다.

[기능 목차](README.md) · [도구 적합성](../../features/systems.md#도구-적합성-및-작업-피드백)

## 담당 범위

도구별 허용 대상, 작업 폭과 정밀도, 도구 교체 시 바뀌는 조건을 기록한다.

## 검증 방법

같은 대상을 적합한 도구와 부적합한 도구로 각각 접촉해 판정과 피드백을 비교한다.

## 작업 기록

### 빗자루와 대걸레

Player_Test에서 화면 아래 중앙의 한 손과 도구 끝이 조준점 쪽으로 움직인다. PlayerHands.cs와 ToolWheel.cs가 Player.prefab의 BroomGrip 및 MopGrip을 재사용한다. 좌클릭을 유지하면 빗자루와 대걸레를 같은 동작으로 앞뒤로 밀고 당긴다. 놓으면 원위치로 돌아간다. 빗자루는 E로 내려놓지 않고 휠에서 빈손이나 다른 도구를 골라 넣는다.

Play 모드에서 도구를 교체하며 먼지와 진흙을 각각 지우고 반대 도구로는 지워지지 않는 것을 확인했다. [바닥 청소 검증](cleaning.md) · [기존 대걸레 화면 잘림 해결](../troubleshooting/mop-visibility.md)

### 원형 도구 선택

- Player_Test에서 마우스 오른쪽 버튼을 누른 채 방향을 가리키거나 휠을 한 칸씩 굴린 뒤 놓는다. 위는 빈손, 오른쪽 위는 빗자루, 오른쪽 아래는 대걸레, 왼쪽 아래는 작은 솔, 왼쪽 위는 창문용 작은 천이다. 빈손으로 돌아가면 기존 물건 상호작용이 가능하다. 좌클릭을 유지하면 바닥 먼지는 빗자루로, 진흙 발자국은 대걸레로, 창문 얼룩은 작은 천으로 제거한다.
- Features/Tools/Scripts/ToolWheel.cs와 UI/Wheel0~4.png, Player.prefab의 ClothGrip, MopGrip과 BrushGrip을 재사용한다. PlayerHands.cs의 Broom Item은 Player_Test.unity의 기존 Broom을 연결했다. 다른 씬에서도 이 참조를 지정한다. 휠에서 빗자루를 선택하면 거리에 관계없이 꺼내고 다른 도구로 전환하면 보관한다. E로는 내려놓지 않는다.
- Unity 6000.4.0f1 Play 모드에서 입력값을 직접 전달해 그림 네 장의 연결, 스크롤과 방향 선택, 네 가지 장착 상태, 빗자루 재사용 및 내려놓기, 운반 중 우클릭 우선순위를 확인했다. 실제 장치와 새 Input System 경로는 미검증이다.

Player_Test.unity에서 Broom은 처음부터 비활성 상태로 보관한다. Play 모드에서 시작 시 바닥에 보이지 않고 휠로 장착, 빈손 전환으로 보관, 다시 장착되는 것을 확인했다.

### 창문용 작은 천

ToolWheel.cs의 다섯 번째 도구로 추가했다. PlayerHands.cs는 포커스 해제 시 닦기를 중단한다. Player_Test에서 왼쪽 위 작은 천을 선택해 오른쪽 앞 창문을 닦는다. 대걸레와 작은 솔은 유리를 지우지 않았다. [창문 검증](cleaning.md)

기본 빗자루와 대걸레의 반복 동작 속도를 25% 낮췄다. ToolWheel의 Floor Cleaning Seconds는 준비 동작을 제외한 한 묶음 제거 시간으로 기본 1.85초다. 준비 동작을 포함하면 약 2초가 걸린다. [중단 및 재개 검증](cleaning.md)

ToolWheel.cs의 작은 천은 [창문 확대](cleaning.md) 중 사용한다. 빈손으로 유리를 클릭하면 같은 천을 임시로 꺼낸다. Play 모드에서 완료 후 빈손 및 기존 천 장착 상태 복원을 확인했다.

### 작은 솔

Player_Test에서 뒤돌아 바닥을 본다. 휠 왼쪽 아래의 작은 솔을 고르고 굳은 때나 마른 핏자국을 조준해 좌클릭을 유지한다. ToolWheel.cs가 0.15초 준비 후 약 1.85초간 15cm 폭으로 두 차례 왕복한다. 별도 세정제 없이 도구 한 개로 닦는다. [검증 결과](cleaning.md)

ToolWheel.cs와 PlayerHands.cs에서 물통 상호작용과 헹굼 상태를 제거했다. 대걸레는 바로 사용할 수 있다. [검증 결과](cleaning.md)

ToolWheel.cs의 작은 천은 창문 외에 표면의 잉크도 닦는다. [검증 결과](quest-stains.md)
