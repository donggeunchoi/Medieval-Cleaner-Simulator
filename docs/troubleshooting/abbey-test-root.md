옛 수도원 회랑 이동 검사에서 건축 모델과 맵의 이름이 같아 타일과 약초를 찾지 못하는 문제를 해결했다.

## 증상과 재현 조건

OldAbbey_Test에서 OldAbbeyTests를 실행하면 WestGallery 검색에서 NullReferenceException이, Quest46Anchors 목록 검사에서 ArgumentNullException이 발생했다.

## 원인과 수정

최상위 프리팹과 그 아래 건축 모델 이름이 모두 OldAbbey였다. 이름으로 씬 전체를 검색하면 하위 모델이 선택될 수 있었다. 프리팹의 모델 인스턴스를 AbbeyArchitecture로 구분하고 OldAbbeyTests에서 열린 씬의 최상위 오브젝트 중 이름이 OldAbbey인 항목만 선택했다.

## 검증 결과

Unity 6000.4.0f1에서 OldAbbeyTests 네 건을 다시 실행했다. 물고기 타일 7장과 식재 위치 8곳를 찾고 이동과 충돌, 재질 검사까지 모두 통과했다.

[오류 해결 기록 목차](README.md)
