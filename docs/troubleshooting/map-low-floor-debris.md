37번 탈의막에서 손질대 위의 짚과 진흙이 1층 지도에 보이지 않던 문제를 해결했다.

## 증상과 재현 조건

37번 현장의 1층에서 다른 오염을 모두 치우고 목가리개의 짚과 무릎받이의 진흙만 남기면 지도에 아무것도 표시되지 않는다. WorkCycleTests의 `PavilionAndKitchenRunFromBoardToReward`가 `남은 천막과 꽃줄을 지도에 그린다`에서 실패했다.

## 원인과 수정

`FieldHudView.ShowFloor`는 위층의 `height`보다 1m 낮은 곳부터 위층으로 본다. 37번의 위층은 높이 1.4m인 심판석이라 경계가 0.4m가 되었고, 높이 1.07~1.17m인 짚과 진흙이 위층 것으로 분류되었다.

`Main.unity`와 `WorkCycle_Test.unity`에서 37번 도면의 위층 `height`를 1.4에서 2.3으로 바꿨다. 경계는 1.3m다. 손질대는 1층에, 심판석과 그 위의 낙엽(1.404m)은 위층에 표시된다. 코드는 바꾸지 않았다. 위층이 낮은 현장은 바닥 높이 대신 `1층 물건의 가장 높은 곳과 위층 바닥 사이 + 1`을 넣는다.

`TournamentPavilion_Test`의 `previewFloors`는 1.4 그대로여서 단독 테스트 씬에는 같은 증상이 남아 있다.

## 검증 결과

Unity 6000.4.0f1에서 같은 테스트가 통과했다. 짚과 진흙 여덟 곳을 하나씩 뗄 때마다 지도에 남은 것이 표시되는지 확인한다.

관련 기능: [작업 사이클](../features/work-cycle.md) · [마상 시합장 탈의막](../features/tournament-pavilion.md)

[오류 해결 기록 목차](README.md)
