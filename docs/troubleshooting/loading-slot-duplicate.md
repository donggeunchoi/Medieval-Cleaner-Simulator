로딩 화면에 새 의뢰를 추가할 때 기존 테스트 씬의 의뢰 번호가 겹치던 문제를 해결했다.

## 증상과 재현 조건

`QuestLoading.prefab`의 locations에 11번 칸을 추가하면 `Crypt_Test`의 locations에 11번이 두 개 생긴다. 의뢰 번호로 사진을 찾을 때 어느 칸이 쓰일지 순서에 따라 달라진다.

## 원인과 수정

`Crypt_Test`는 프리팹에 11번 칸이 없던 때 두 번째 칸(`locations.Array.data[1]`)의 번호와 사진을 11번으로 덮어썼다. 프리팹에 정식 11번 칸이 생기면서 둘이 겹쳤다.

`Crypt_Test`의 덮어쓰기 세 개를 정식 11번 칸(`data[10]`)으로 옮겼다. 이 씬에 보이는 사진은 전과 같다. main을 병합할 때는 11번 칸의 순서를 `data[10]`으로 유지하고 새로 들어온 07, 04, 65, 12번을 뒤에 두었다.

다음 테스트 씬도 `data[1]`을 덮어쓴다. 해당 의뢰를 프리팹에 추가할 때 같은 조치가 필요하다: Ballroom, BorderBridge, Cloister, ClothMarket, DyeYard, Glassworks, HerbWorkshop, MapRoom, MoonWell, PotteryYard, RoyalMews, StarPlate, ThroneRoom, WoodenWhale.

2026-12-29 70번과 71번을 프리팹에 추가하면서 PotteryYard와 HillsidePottery는 `data[39]`, ClothMarket과 SilkSquare는 `data[40]`으로 옮겼다.

## 검증 결과

`git grep "locations.Array" -- "*.unity"`로 덮어쓰는 칸 번호를 찾고, 프리팹 locations의 순서와 비교한다. `CryptTests`, `CathedralCryptTests`, `FieldLoadingTests`, `FirstMorningTests`로 다시 확인한다.

관련 기능: [성당 지하 납골당 현장](../features/cathedral-crypt.md)

[오류 해결 기록 목차](README.md)

두 PR이 서로 다른 로딩 항목을 동시에 추가할 때 검사 기대 개수가 작게 남는 경우는 [로딩 항목 수 검사](loading-count-after-merge.md)를 참고한다.
