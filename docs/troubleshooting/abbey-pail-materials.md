옛 수도원 회랑에서 약초밭 옆 나무 물통이 분홍색으로 표시되던 문제를 해결했다.

## 증상과 재현 조건

일부 폴더만 받은 작업 환경에서 MonasteryApiary의 SM_HoneyPails.fbx를 먼저 불러오면 서쪽 회랑에서 보이는 물통에 재질이 빠질 수 있다.

## 원인과 수정

모델의 Oak, Iron, Honey 재질은 Art/House/BellTower에 있다. 이 폴더를 받은 후에도 이미 가져온 모델에는 누락된 참조가 남아 있었다. 기존 종탑 재질을 포함한 상태에서 SM_HoneyPails.fbx를 다시 가져왔다. 원본 모델과 공유 재질은 수정하지 않았다.

## 검증 결과

Unity에서 물통의 재질 네 개가 Oak, Iron, M_HoneyDark, Honey로 연결되는 것을 확인했다. OldAbbey_Test를 다시 열어 물통 근접 화면과 서쪽 회랑 화면에서 분홍색이 사라진 것을 확인했다.

[오류 해결 기록 목차](README.md)
