쓰레기 보자기는 작은 쓰레기를 왼손의 보자기에 모으고 묶어서 수레에 싣는 기능을 담당한다.

[기능 목차](README.md) · [상호작용](interaction.md)

## 조작과 구성

Player_Test에서 시작점 앞 3개와 왼쪽 10개의 Scraps를 빈손으로 조준해 하나씩 좌클릭한다. PlayerHands.cs와 BareArms.cs는 왼손에 보자기를 들고 오른손으로 넣는 자세를 적용한다. LitterBag.cs는 0.44초 동안 한 개를 담고 내용물 높이와 개수를 갱신한다. Player.prefab에서 OpenLinen과 내용물을 계속 재사용한다.

10개가 차면 TiedLinen 메시를 사용하는 TrashBundle.prefab을 한 개 만들어 바로 든다. 열린 천과 묶인 천은 Sackcloth.mat을 공유한다. 우클릭하면 [바라보는 쪽 바닥에 내려놓고](body-delivery.md#내려놓기) 다시 좌클릭으로 집는다. HandItem.cs는 수레를 좌클릭하면 보따리를 Cargo에 붙인다. 59번의 [중세 수레](body-delivery.md#중세-수레-varco)는 옆 선반이 Cargo다. 보따리는 각자 현장에 남으므로 재사용 풀에 반환하지 않는다.

## 검증

Unity 6000.4.0f1 Play 모드에서 조준과 상호작용, 담기 진행 메서드를 직접 호출했다. 1~9개 누적, 10개에서 자동 묶기, 원위치 복귀와 다시 들기, 수레 적재, 시체와 동시 적재, 11번째 쓰레기부터 새로 집계되는 것을 확인했다. 640×400 화면에서 [소매가 이어지는 모습](../troubleshooting/mop-rinse-sleeve.md)을 확인했다. 실제 마우스 연속 입력은 별도로 검사하지 않았다.

의뢰를 마치고 마을로 돌아오면 보자기와 묶은 보따리를 비운다. 쓰레기가 담기면 HandItem이 `Changed`로 [작업 사이클](work-cycle.md)에 알린다. 비둘기 깃털도 같은 Litter로 보자기에 담는다. [종탑 소품](bell-tower.md)
