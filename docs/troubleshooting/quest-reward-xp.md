정식 의뢰 보상 수령 시 은화만 지급되고 경험치가 0으로 남는 문제를 해결했다.

## 증상과 재현 조건

Unity 6000.4.0f1에서 의뢰 13번을 완료하고 보상을 받으면 은화 15닢만 들어왔다. 의뢰서 12건을 한 번씩 정산한 결과 CSV 기준 170 XP 중 0 XP가 적용됐다.

## 원인과 수정

`UserManager.ApplyQuestReward`에 경험치 지급 호출이 빠져 있었다. `WorkCycleTests`에서 경험치를 직접 주입해 실제 지급 누락을 감지하지 못했다.

- `UserManager.cs`에서 정산 시 `AddEXP`로 CSV의 `RewardXp`를 더한다. 100 XP마다 평판 1을 올리고 나머지를 보존한다.
- `StoreManager.cs`에서 장부에 평판 증가량을 기록하고 성공한 정산에만 알림을 보낸다.
- `UIManager.cs`에서 UniRx 알림을 받아 평판과 경험치를 갱신한다.

## 검증 결과

- Unity EditMode 관련 60건 통과. `EconomyManagersTests.QuestRewards_ApplyCsvXpOnce_AndCarryRemainder`에서 12건과 중복 수령 시도 후 알림 12회, 평판 1, 경험치 70 확인.
- `WorkCycleTests`에서 임의 경험치 주입 제거. 13번 첫 정산 후 경험치 10, 13·03·66번 반복 완료로 누적 100 XP 도달 후 평판 1과 경험치 0 표시 확인.

[오류 해결 기록 목차](README.md) · [정산 표시 검사 시점](work-cycle-observation.md)
