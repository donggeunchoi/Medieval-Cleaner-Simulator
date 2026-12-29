집·도구 상점과 낮·해질녘 의뢰 현장 15곳의 공통 360° 풍경, 창문 개구부와 거리별 이미지 배치를 담당한다.

[기능 목차](README.md) · [환경](environment.md) · [웹 미리보기와 씬별 사진](daylight/index.html)

## 세트와 현장

| 세트 | 낮 현장과 촬영본 | 해질녘 현장과 촬영본 |
|---|---|---|
| 마을 골목과 시장 | [04 대장간](daylight/04.jpg), [21 목공소](daylight/21.jpg), [66 시장 빵집](daylight/66.jpg) | [64 골목 끝 자수방](daylight/64.jpg) |
| 성벽과 왕궁 | [07 기사 훈련장](daylight/07.jpg), [12 왕궁 대광장](daylight/12.jpg), [16 성문 필경소](daylight/16.jpg), [53 왕궁 동쪽 성루](daylight/53.jpg), [59 국경 요새](daylight/59.jpg) | |
| 수도원과 들판 | [03 수도원 종탑](daylight/03.jpg), [13 남문 마구간](daylight/13.jpg), [40 수도원 양봉장](daylight/40.jpg) | |
| 내륙 강변 | [19 물레방앗간](daylight/19.jpg), [65 강변 나무통 공방](daylight/65.jpg) | |
| 바다와 항구 | [09 항구 여관](daylight/09.jpg) | |

## 연속 원화와 거리

장소마다 지면에서 하늘까지 이어지는 3:1 파노라마 한 장을 쓴다. 다섯 원화는 `Art/Environment/Daylight/*Landscape.png`에 있다. 낮과 해질녘은 같은 원화에 재질의 색 설정을 적용한다. 성밖 구릉 재질은 성벽 원화의 들판 구간을 사용한다. 야외 재질은 원화 알파 채널에 저장된 하늘 경계를 사용해 기존 씬의 하늘을 보인다.

`LandscapeParallax.shader`는 맵 로컬 좌표에서 카메라의 시선을 지면과 반경 75m의 원통에 교차시킨다. 가까운 지면과 건너편 마을이 만나는 곳에서 같은 점을 참조하므로 층을 오르거나 좌우로 걸어도 경계가 갈라지지 않는다. 배경 제작 시의 기준 높이는 지면에서 6m이며, 창 바로 앞의 지면이 과도하게 일그러지지 않게 수평 이동량은 40%로 투영한다. 높은 하늘은 시선 회전을 따르고, 원화 양 끝 2.2%를 겹쳐 한 바퀴 회전할 때 연결한다. 한 장의 원화이므로 건물 뒤에 숨은 면을 새로 드러내는 범위에는 한계가 있다.

### 공통 배경 프리팹

집과 도구 상점은 각각 실내에 배치한 `MapBackground` 하나로 세 창에 같은 마을 낮 풍경을 투영한다. 집은 `FirstMorning.prefab`의 `Home` 아래, 상점은 `ToolShopInterior.prefab` 루트 아래에 있다. 두 인스턴스 모두 원본의 `M_Village` 재질을 상속하고 Mesh Filter의 메시만 각각 `HomeWindowVista`와 `ShopWindowVista`로 지정한다. 창마다 삼각형 두 개를 창살과 불투명 유리 사이에 둔다. 집 현관의 게시판 뒤 회벽과 야외 가판대에는 배경 면이 없다.

Lobby에서 게임을 시작해 집의 동·서쪽 창과 현관 옆 창을 바라보고 좌우로 걷는다. 집 현관문 왼쪽의 도구 상점 간판을 조준하고 E로 입장한 뒤 상점의 남·동·서쪽 창에서도 같은 동작을 한다. 돌출된 창틀과 격자 사이로 마을이 보이고 가까운 지면과 먼 건물의 이동 폭이 달라야 한다. 상점 문에서 E로 집에 돌아오면 상점 실내 배경도 함께 꺼진다.

Unity 6000.4.0f1에서 `Tutorial_Test`, `ToolShopInterior_Test`, `Main`을 미리보기로 열어 여섯 창을 렌더링했다. Main에서 창 정면 1.4m 거리의 320×240 화면을 비교했을 때 배경을 켜면 창마다 35,432~56,202픽셀이 달라졌다. 카메라 방향을 고정하고 오른쪽으로 16cm 옮겼을 때도 두 화면에서 공통으로 풍경이 보이는 부분의 색이 여섯 창 모두에서 달라졌다. 원본 벽과 창 메시를 기준으로 쏜 시선 486개 중 359개는 유리 앞 배경 면에, 나머지 127개는 원래 창틀과 격자에 닿았다.

[MapBackground.prefab](<../../Medieval Cleaner Simulator/Assets/_Project/Prefabs/Art/MapBackground.prefab>)은 메시 필터와 메시 렌더러 한 쌍으로 배경을 그린다. 낮·해질녘 15개 현장과 나루터 밤 현장은 이 프리팹을 맵 루트의 자식으로 참조한다. 현장 선택 시 `WorkCycle`이 맵을 복제하면 배경도 같은 좌표계에서 함께 이동·회전한다. 하늘, 마을, 강둑의 시차는 하나의 재질에서 실제 카메라 위치로 계산한다. 나루터 밤 재질은 기존 전용 셰이더와 원화를 쓴다.

- 새 맵은 Prefab Mode에서 맵 루트 바로 아래에 `MapBackground`를 한 번 배치한다. 기본 로컬 위치와 회전은 0, 스케일은 1이다. 기본값은 마을 낮 재질과 기존 네 면의 외곽 메시다. 이 메시의 수평 범위는 중심에서 각 축으로 ±54m다.
- 풍경을 고를 때는 자식의 Mesh Renderer → Materials → Element 0에 장소와 시간대에 맞는 **기존 공유 재질**을 지정한다. 예를 들어 공방과 물레방앗간은 같은 `M_River`를 사용한다. 공통 원화나 거리 변경은 해당 재질에서 한 번 적용한다.
- 외곽이 플레이 영역을 감싸고 창이 실제로 뚫려 있으면 기본 메시를 쓴다. 플레이 영역이 외곽을 벗어나거나, 창에 불투명한 면이 있고 그 위에 풍경을 그려야 하면 Mesh Filter의 Mesh에 맞는 외곽·창 개구부 메시를 지정한다. 배경 스케일을 바꾸면 거리 단위까지 변하므로 맵 루트는 단위 스케일로 둔다.
- 한 건물의 1층과 2층은 같은 배경 인스턴스를 본다. 기존 나루터의 창 위치, 밤 재질, 덧문 틈과 등불 방향은 그대로 사용한다. 새 맵은 창가에서 옆걸음하고 한 층 위로 올라가 같은 마을을 다른 높이에서 보는지 확인한다.

18번 [항구 생선 가판대](herring-quay.md)는 야외 작업 현장이므로 공통 배경을 제외하고 부두의 원래 수면과 노을을 사용한다.

18번을 제외하기 전 Unity 6000.4.0f1에서 낮·해질녘 현장 16곳의 중첩 프리팹과 재질을 검사했다. 나루터와 공방은 맵 루트를 옮기고 90° 회전한 사본에서도 배경의 상대 위치·회전과 메시·재질 참조가 유지됐다. 독립 검증 씬 다섯 곳도 열어 같은 프리팹과 메시·재질 참조를 확인했다.

## 확인 방법과 결과

- 18번을 제외하기 전 16개 현장 씬의 창가 또는 야외 위치에서 Unity 카메라로 촬영해 위 표의 사진을 갱신했다. 촬영에는 현장 하늘 재질을 사용했다.

- 웹 미리보기의 장소 탭, 1·2층 시점과 좌우 이동을 사용한다. 다섯 장소에서 옆걸음과 층 변경 뒤 렌더링한 화면이 각각 달라지는 것을 확인했다.
- Unity 에디터에서 `DaylightPanoramaTests.DaylightFieldsShareFiveProjectedLandscapes`와 낮·밤 맵 복제 검사를 실행했다. 18번을 제외하기 전 낮·해질녘 16개 맵이 다섯 원화를 공유하며 재질·셰이더·프리팹 연결 검사를 통과했다.
- 강변 공방의 서쪽 창 유리를 걷어낸 에디터 촬영에서 같은 방향을 보며 오른쪽으로 38cm 옮겼다. 960×540 캡처의 공통 화상 영역에서 1층은 먼 풍경 약 1px, 가까운 풀밭 약 8px, 2층은 각각 약 1px와 3px 옮겨졌다. [1층](daylight/65.jpg) · [1층 이동 후](daylight/65-right.jpg) · [2층](daylight/65-upper.jpg) · [2층 이동 후](daylight/65-upper-right.jpg)
- [두 층의 동시 좌우 이동 영상](daylight/cooperage-floor-parallax.mp4)은 왼쪽이 1층, 오른쪽이 2층이다. 공방 씬의 플레이어 카메라를 에디터에서 각각 같은 방향으로 움직여 30fps로 촬영했다.
- 직접 플레이할 때는 강변 나무통 공방에서 서쪽 창을 닦고 A·D로 움직인다. 동쪽 계단으로 올라가 2층 서쪽 창에서 강과 맞은편 집을 비교한다. [강변 중첩 해결 기록](../troubleshooting/daylight-stacked-river.md)

<details>
<summary>이전 분할 원화의 프롬프트</summary>

각 호출에서 아래 공통 문구 뒤에 해당 장소의 문구를 붙였다.

Use case: stylized-concept. Create a wide 3:2 LANDSCAPE transparent RGBA game background ASSET SHEET for a 360 cylindrical panorama in a grounded late-medieval European 3D game. Two separate full-width horizontal environment strips with TRANSPARENT space between and above, no painted sky, no text, borders, labels or UI. Upper band: a complete tiny distant-to-mid-distance landscape skyline stretching edge-to-edge, silhouettes starting about 15% down and a continuous ground baseline at exactly 47% down; lower band: only a separate low near-ground foreground strip, at bottom of canvas, silhouettes starting below 72%, bottom edge solid. Both bands must have coherent fixed-scale horizontal scenic elevations, wrap horizontally with compatible objects and lighting at left and right. Panoramic miniature details; no aerial view, no isolated object collection, no cropped major landmarks at ends. Warm late-medieval earth pigments, believable hand-textured 3D game environment, clear readable silhouettes in oblique daylight, natural muted greens, no sepia haze. Absolutely no artificial grid or checkerboard painted into image. Theme:

- **village** Village and market lane. Upper: ochre plaster and half timber gabled houses, terracotta roofs and unlit chimney, market street, stone town wall on the far side. Lower: low stone garden boundary, a few little tufts, worn verge and patches of cobbles, no buildings.
- **castle** Fortified royal city. Upper: crenellated pale limestone curtain walls, prominent royal keep in one sector, then lower roofs, forested hills open countryside on the far side. Lower: grassy embankment with a low broken run of old stone parapet; no tall buildings.
- **abbey** Rural monastery and farmland. Upper: long low honey stone abbey with modest bell tower in one sector surrounded by orchards, golden patchwork fields, haystacks and gently wooded hills. Lower: split rail pasture fence, wild grasses and low meadow flowers with open stretches.
- **river** Inland river with flowing water. Upper: far shore with fishing village roofs, drooping mature willows and a modest working water mill, opposite direction opens to a low bend and wooded fields. A shallow band of river water at foot. Lower: broad visible flowing green-blue water along the lower entire edge, rushes pebbles and willow roots on some stretches; most viewing directions must remain open.
- **harbor** Seaport. Upper: centre of strip (north) open blue sea with a distant sailing cog, harbor mole and small medieval stone beacon; opposite direction on strip's outer quarters (south) is a bustling shore-side port town with steep wood roofs, warehouses, timber pier and moored boats. Lower: open water and low old wharf pilings, occasional mooring rope and dock boards, no building or huge ships cutting off view.

</details>

### 연속 원화 제작 지시

내장 ImageGen에 각 장소의 기존 시트를 참조로 주고, 눈높이가 일정한 3:1 파노라마, 중앙 지평선, 작은 중경 건축, 가까운 마른 지면이 한 장에 이어지도록 요청했다. 강변에는 가느다란 내륙 강 한 줄기와 먼 물레방아, 항구에는 선창과 작은 범선, 수도원에는 회랑과 과수원, 마을에는 시장과 목조 주택, 성벽에는 한쪽의 성채와 반대편 들판을 지정했다.
