게시판 의뢰서의 원문과 목표별 청소 도구를 Unity 프로젝트의 CSV 에셋으로 관리한다.

[기능 목차](README.md) · [의뢰서 11개 원본](https://medieval-cleaner-letters.foxywasp3.chatgpt.site/basic.html)

## 데이터

`Assets/_Project/Data/QuestLetters.csv`는 빗자루, 대걸레, 작은 솔, 작은 천으로 수행할 수 있다고 분류한 의뢰 11개의 자료다. [첫 아침 튜토리얼](first-morning.md)에서는 QuestLetterReader로 13번을 읽어 마을 게시판에 표시한다.

- UTF-8 BOM, 쉼표 구분, 첫 행은 열 이름이다. 인용부호 안의 쉼표를 보존하는 CSV 파서를 사용한다.
- `id`는 앞자리 0을 보존하는 두 자리 원본 번호다. `level`은 별 개수, `rewardSilver`는 은화 수량이다.
- `title`, `place`, `client`, `story`, `warning`, `ending`은 제목, 장소, 의뢰인, 이야기, 주의사항, 후일담이다. 이야기의 문자 `\n`은 표시할 때 줄바꿈으로 변환한다.
- `objective1`부터 `objective5`까지 각 목표에는 같은 번호의 `tool` 열이 대응한다. 미사용 칸은 비운다. 03번처럼 도구 두 가지가 필요하면 `+`로 구분한다. 도구 배정은 기획 기준이며 게임 판정 검증은 별도다.

## 검증

CSV를 다시 읽어 19열, 의뢰 11개, 목표 15개를 확인했다. 번호, 제목, 난이도, 장소, 의뢰인, 이야기, 목표, 주의사항, 보상, 후일담을 선별본과 대조했다. Unity의 Project 창에서 `QuestLetters`를 검색하고 Inspector에서 한글 원문과 헤더를 확인할 수 있다.
`6000.4.0f1`에서 Unity가 생성한 `QuestLetters.csv.meta`를 포함한다. 임시 에디터 검사로 TextAsset의 6,649바이트가 CSV와 일치하고 헤더, 데이터 11행, 첫 행과 마지막 행의 한글 제목이 정상임을 확인했다.

33번은 개발자 요청으로 원본과 다르다. 간판의 붉은 칠을 쇠장식의 녹물로 바꿔 이야기와 두 번째 목표를 고쳤다. [33번 오염](three-star-quests.md)

게임에서 수락하고 완료하는 과정은 [작업 사이클](work-cycle.md)을 따른다.

66번 ‘첫 빵은 해 뜨기 전에’는 빵집 맵에 맞춰 2026-12-22에 새로 쓴 의뢰서로, 원본 11장에 없다. 추가 후 CSV는 의뢰 12개, 목표 20개다. 66은 임시 번호이므로 원본에 같은 번호가 있으면 바꾼다.
