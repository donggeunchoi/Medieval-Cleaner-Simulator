# 오류 해결 기록 목차

새 원인을 확인하면 [해결 기록 양식](_template.md)으로 작성하고 아래 표에 등록한다. 같은 원인이 재발하면 해당 행과 연결된 문서를 갱신한다.

| 기능 | 증상 또는 오류 메시지 | 해결 기록 |
|---|---|---|
| 의뢰 귀중품 | 67·68번 의뢰의 귀중품이 청소 대상과 겹침 | [귀중품 위치 분리](quest-valuable-overlap.md) |
| 직업 라이선스 | 편집 모드 검사에서 떨어지는 물건이 제자리에 있는 것으로 보고됨 | [WaitForSeconds 대신 게임 시간 세기](editmode-wait-seconds.md) |
| 청소 | 먼 곳에서 솔이 닿기 전 오염 감소 | [도구 접촉](broom-contact.md) |
| 효과음 | 연속 쓰레기 수거음 누락 | [수거음 재시작](pickup-sound.md) |
| 의뢰 반복 | 경험치 표시 또는 게시판 기본 선택 불일치 | [정산·귀환 검사 시점](work-cycle-observation.md) |
| 성문 필경소 | 통 옆 잉크가 남음 | [걸어서 조준할 자리 선택](gate-ink-aim.md) |
| 옛 수도원 회랑 | 이동 검사에서 물고기 타일과 화단 위치를 찾지 못함 | [최상위 맵 선택](abbey-test-root.md) |
| 옛 수도원 회랑 | 약초밭 옆 물통이 분홍색으로 표시됨 | [종탑 재질과 모델 다시 불러오기](abbey-pail-materials.md) |
| 금화 계약 | 새 게임에서 이전 계약 요청이 새 계약에 적용됨 | [해결 기록](contract-run-reset.md) |
| 의뢰 수락 | 은화 의뢰 중 금화 계약 동시 수락 | [해결 기록](contract-overlap.md) |
| 판매 | 판매 대금이 잔액 상한을 넘으면 음수로 표시 | [해결 기록](sale-balance-overflow.md) |
| 현장 조명 | 보조광 그림자 해상도 자동 축소 | [점광원별 해상도 지정](field-shadow-atlas.md) |
| 플레이어 | 비활성 충돌체에 이동 요청 | [이동 중단 조건](player-inactive-controller.md) |
| 의뢰서 수락 | 잘못된 ID 입력 | [입력 검증](progress-invalid-letter.md) |
| 실습 이력 | 잘못된 ID 입력 | [입력 검증](training-invalid-id.md) |
| 보자기 검사 | 수거 검사 중 열한 번째 물건 집기 실패 | [해결 기록](litter-double-tick.md) |
| 낮 배경 | 독립 로딩 현장 중복 집계 | [해결 기록](daylight-variant-count.md) |
| 상점·계약 | 미등록 거래·적재 ID 예외 | [해결 기록](store-invalid-catalog-id.md) |
| 낮 배경 | 선택 조경과 게시판 의뢰 번호 중복으로 인한 배경 오판 | [해결 기록](daylight-shared-letter-id.md) |
| 작업 순환 | 백그라운드 전환 검사 시간 초과 | [해결 기록](work-cycle-editor-timeout.md) |
| 숙소 청소 검사 | 도구별 조준 및 수거 검사 시간 초과 | [해결 기록](hostel-cleanup-timing.md) |
| 게시판 | 초기화 전 의뢰 조회·둘째 장 조준 실패 | [색인과 활성 종이 검사](board-index-before-start.md) |
| 게시판 | 완료 내역 조회 시 NullReferenceException | [R키 검사](board-completion-access.md) |
| 사용자 저장 | 중복 거래 행 허용 | [거래별 순번 검증](progress-ledger-sequence.md) |
| 상점 | 레이아웃 변경 직후 클릭 실패 | [4K 클릭 검사](shop-layout-click.md) |
| 사용자 저장 | 임시 XML 검증 실패로 저장되지 않음 | [들여쓰기 공백 제외](progress-xml-whitespace.md) |
| 사용자 저장 | 편집 모드 재시작 검사에서 파일 잠금이 남고 경험치가 0으로 표시 | [테스트 파일 잠금 해제](user-progress-test-lock.md) |
| 사용자 레벨 | 최대 평판에서 레벨이 음수로 표시 | [해결 기록](level-overflow.md) |
| 쓰레기 보자기 | 4K에서 보자기 수량 식별 곤란 | [해결 기록](litter-count-size.md) |
| 바닥 오염 | 브랜치를 합친 뒤 프리팹의 오염 종류가 다른 것으로 바뀜 | [오염 종류 번호 맞추기](residue-number-shift.md) |
| 바닥 오염 | 벽과 가구에 붙은 오염이 보이지만 조준이 닿지 않음 | [충돌체보다 앞에 두기](dirt-behind-collider.md) |
| 바닥 오염 | 천장 구석의 거미줄이 보이지만 조준이 닿지 않음 | [손이 닿는 높이에 두기](dirt-out-of-reach.md) |
| 낮 배경 | 창밖 버드나무 단면과 2층의 이중 수면 | [연속 원화와 시차](daylight-stacked-river.md) |
| 물레방앗간 | 밀가루가 파란 물처럼 보임 | [추가 조명 반영](flour-looks-like-water.md) |
| 기사 훈련장, 양봉장 | 돌길이 만나는 바닥이 톱니처럼 자글거림 | [겹친 돌판 자르기](paving-slab-flicker.md) |
| 도구 상점 통합 | 새 HUD 제어용 Inspector 참조 누락 | [상점 HUD 연결](tool-shop-hud-references.md) |
| 4성 현장 | 로딩 도중 종료할 때 PlayerHands 참조 오류 | [종료 시 조작 복원](field-preview-exit.md) |
| 32번 의뢰 | 생선 창고 통로와 양탄자 오염 겹침 | [통로와 양탄자](ferryman-aisles-and-rug.md) |
| 32번 의뢰 | 창을 닦아도 강 건너 풍경에 청록색 막이 남음 | [유리의 푸른 막](ferryman-window-blue-tint.md) |
| 32번 의뢰 | 배 작업장 양개문 아래에 푸른 띠가 보임 | [문 아래 강변 배경](ferryman-boat-door-gap.md) |
| 시계탑 | 계단 옆에서 맵 밖으로 떨어짐 | [계단 옆 틈](clock-tower-stair-side-fall.md) |
| 현장 지도 | 위층이 낮은 현장에서 탁자 위 오염이 1층 지도에 없음 | [층 기준값](map-low-floor-debris.md) |
| 의뢰 완료 | 접시 등을 들고 떠나면 물건이 집까지 따라옴 | [옮기던 물건 정리](carried-item-after-quest.md) |
| 의뢰 완료 | Esc로 결과를 닫지 못함 | [복귀 입력](quest-result-escape.md) |
| 의뢰 정산 | 미완료 보상 지급과 새 게임 HUD 잔존 | [정산 순서와 초기화](quest-settlement-order.md) |
| Unity 검색 | 검증 사본 시작 시 SearchDatabase 인덱스 범위 예외 | [검색 인덱스 설정](editor-search-index.md) |
| 의뢰 보상 | 은화만 지급되고 경험치 0 유지 | [경험치 지급 연결](quest-reward-xp.md) |
| 첫 아침 | 침대 옆 목재가 벽걸이 천을 관통함 | [벽걸이 위치 조정](first-morning-quilt.md) |
| 첫 아침 | 실내 게시판과 창문이 겹침 | [창문과 게시판 배치](first-morning-board.md) |
| 집 게시판 | 첫 청소 전에 64번 자수방 의뢰서 노출 | [의뢰서 초기 상태](home-board-before-cleaning.md) |
| 수도원 종탑 | 최상층에서 내려올 때 계단참에서 머리가 걸림 | [계단 위 공간 확보](belfry-stair-clearance.md) |
| 첫 아침 | 화면 밖의 현관문과 게시판에 E 입력 허용 | [시야 판정](first-morning-visibility.md) |
| 씬 구성 검증 | PlayMode에서 빌드 씬 개수가 3으로 집계됨 | [Test Runner의 임시 씬 처리](playmode-build-scene-count.md) |
| 가구 배치 | 빈 평지에서 설치 거부 | [해결 기록](furniture-flat-floor.md) |
| 성벽 외곽 | 망루와 아치 접합부의 공유 모서리 오류 | [석재 접합부](rampart-joints.md) |
| 2성 현장 | 청기와 지붕의 면 사이 틈과 회벽색 얼룩 | [메시·UV 정리](two-star-mesh.md) |
| 상호작용 | 배경 전체가 파랗게 표시됨 | [해결 기록](interaction-glow-background.md) |
| 팔 모션 | 헹굼 및 보자기 동작 중 소매가 끊김 | [해결 기록](mop-rinse-sleeve.md) |
| 과거 대걸레 시제품 | 핏자국이 검게 표시됨 | [해결 기록](mop-trail-black.md) |
| 대걸레 | 걸레 머리가 잘림 | [해결 기록](mop-visibility.md) |
| 도구 휠 | 하단 UI 겹침 제보 | [휠 위치 조정](tool-wheel-offset.md) |
| 플레이어 | Play 중 스크립트 재로드 후 손·창문 참조 오류와 종료 후 렌더링 예외 | [상호작용 상태 복구](player-hands-reload.md) |
| 플레이어 | 조작 복귀 뒤 회전 시 카메라가 몸 주위를 크게 이동 | [수평 회전 중심](player-look-pivot.md) |
| 관리인 실습 | HandItem.Collected 컴파일 오류 CS1061 | [수거 이벤트 변경](license-training-item-event.md) |
| 상호작용 | 4K에서 보따리 운반 등 중앙 안내가 너무 작음 | [중앙 안내 크기](interaction-hint-scale.md) |
| 플레이어 | 높은 프레임률에서 이동이 끊김 | [해결 기록](player-high-fps.md) |
| 플레이어 | 남문 마구간 물통 모서리 착지 후 이동 불가 제보 | [예방 조정 및 검증 한계](stable-trough-corner.md) |
| 플레이어 | 낮은 천장 밑에서 점프하면 뜬 채로 이동 | [해결 기록](jump-ceiling-float.md) |
| 플레이어 | 가구에서 점프하면 천장을 뚫고 맵 밖으로 이탈 | [해결 기록](jump-through-ceiling.md) |
| 씬 통합 | Lobby의 경제·UI 및 Player_Test의 HUD·오염 추가 후 병합 충돌 | [양쪽 오브젝트 보존](lobby-economy-ui-merge.md) |
| 로비 UI | 다른 작업 환경에서 UI 누락 보고 | [프리팹·메시 동봉과 검사](lobby-ui-assets.md) |
| 오염·창문 | Play 전 편집 화면에서 흰 사각형으로 보임 | [해결 기록](dirt-white-in-editor.md) |
| 플레이어 | 벽이나 물체 앞에서 손과 도구가 뚫고 들어가 사라짐 | [해결 기록](held-item-wall-clipping.md) |
| 플레이어 | 도구를 쓰거나 창문을 닦을 때 소매의 잘린 단면이 보임 | [해결 기록](tool-sleeve-cut-end.md) |
| 라이선스 실습 | 오답 후 허공에서 버튼을 놓아도 다음 클릭 무시 | [해결 기록](practice-release.md) |
| 라이선스 실습 | 마차 진흙 일부가 조준해도 반응하지 않음 | [해결 기록](wagon-mud-aim.md) |
| 라이선스 실습 | 작업 가능한 바퀴의 빨간 테두리 누락 | [해결 기록](practice-reach.md) |
| 라이선스 실습 | 이어하기에서 세척 90%가 100%로 변경 | [해결 기록](practice-resume.md) |
| 라이선스 실습 | 조준할 때 `MessOutline.Draw`의 IndexOutOfRangeException과 화면 멈춤 | [테두리를 그릴 모습 연결](practice-target-outline.md) |
| 라이선스 실습 | 화로 앞면이나 풀무 막대를 보고 좌클릭하면 반응 없음 | [화로 조준 영역 추가](practice-forge-aim.md) |
| 현장 청소 검사 | 로딩이 끝나는 순간 조준이 풀려 오염이 남음 | [몸과 카메라 함께 옮기기](cleanup-test-aim-reset.md) |
| Unity 통합 검사 | Play 전환 후 캡처 변수 할당에서 NullReferenceException | [도메인 재로드와 람다 캡처](unity-test-domain-reload-closure.md) |
| 빵집 | 입장 후 천장에 나뭇잎이 보임 | [나무 위치 조정](bakery-ceiling-tree.md) |
| 빵집 | 둘러볼 때 통로 위 검은 빗금이 깜빡임, 천장 가장자리의 흰 줄 | [들보와 회벽의 면 분리](bakery-ceiling-flicker.md) |
| 첫 아침 | 확장 후 빈 바닥에 검은 사각형이 남음 | [해결 기록](first-morning-floor.md) |
| 첫 아침 | 게시판에서 의뢰서의 끝 문장이 잘림 | [해결 기록](first-morning-letter.md) |
| Main 상점 | 상품 16종이 진열대 밖으로 이탈 | [로컬 좌표 복원](main-shop-display-offset.md) |
| 도구 상점 | 입장 즉시 작은 솔 설명이 대걸레를 가림 | [실내 조준 범위](shop-entry-focus.md) |
| 은화 의뢰 | 현장 진입 시 미니맵과 핀 사라짐 | [현장별 도면 전환](quest-field-map.md) |
| 항구 생선 가판대 | 새 지도에서 북쪽 다리가 남쪽에 표시됨 | [도면 상하 방향](harbor-map-upside-down.md) |
| 항구 생선 가판대 | 1.2m 점프로 1m 울타리 충돌체를 넘을 수 있음 | [보이지 않는 벽](harbor-fence-jump.md) |
| 도구 상점 | 웹용 GLB에서 옮긴 상품이 흰색으로 표시됨 | [WebP를 PNG로 변환](webp-texture-white.md) |
| 단독 현장 | 외관에 오염 표시, 실내 로딩·지도 표식 누락 | [현장별 HUD 연결](field-preview-visibility.md) |
| 로딩 화면 | 의뢰를 추가하면 테스트 씬의 의뢰 번호가 겹침 | [덮어쓰기 칸 이동](loading-slot-duplicate.md) |
| 의뢰 게시판 | 18번 종이의 보상이 실제 지급액과 다름 | [종이 글자와 CSV 맞추기](quest-paper-reward-text.md) |
| 의뢰 게시판 | 다가서면 가장자리 의뢰서가 HUD에 가려짐 | [의뢰서 자리 조정](board-letter-behind-hud.md) |
| 첫 아침 | 청결도 숫자 잘림 | [청결도 표시 폭](tutorial-cleanliness-label.md) |
| 의뢰 로딩 통합 | 두 PR 추가 항목은 16개인데 검사 기대값은 15개로 자동 병합 | [로딩 항목 수 검사](loading-count-after-merge.md) |

- [현장 자원 준비 전 로딩 종료](field-loading-readiness.md)
