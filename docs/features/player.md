플레이어의 이동과 시점 입력을 담당한다.

[기능 목차](README.md) · [입력표](../../features/systems.md#입력표)

## 담당 범위

이동·시점 입력을 기록한다. 대상을 선택한 뒤의 사용 동작은 [상호작용](interaction.md)에 기록한다.

FirstPersonPlayer.cs는 커서를 다시 잠글 때 카메라의 수평 위치를 처음 설정한 위치로 복구한다. 앉은 눈높이를 유지하며 마우스 입력이 없는 프레임에는 회전값을 덮어쓰지 않는다. [회전 중심 재현 및 검증](../troubleshooting/player-look-pivot.md)

## 검증 방법

1. Unity 6000.4.0f1에서 Assets/_Project/Scenes/TestScenes/Player_Test.unity를 열고 Play를 누른다. 이 씬은 빌드에서 제외한다.
2. WASD로 전후좌우 이동하고 W+D로 대각선 속도를 확인한다. 정면 장애물과 외곽 벽을 통과하지 않아야 한다.
3. 마우스를 돌린 뒤 W를 누르면 바라보는 수평 방향으로 걷는다. 위아래로 돌려도 카메라가 뒤집히지 않는다.
4. Esc 또는 포커스 상실 시 조작이 멈춘다. Game 화면을 클릭하고 이동 키를 놓았다 다시 누르면 이동한다.

## 작업 기록

- Assets/_Project/Features/Player 아래 Scripts/FirstPersonPlayer.cs를 추가하고, Player.prefab은 Assets/_Project/Prefabs/Player에 둔다. 눈높이 1.6m, 수직 시야각 65°, 상하 ±80°, 보행 3m/s다. Inspector에서 Sensitivity를 조절한다.
- 별도 Unity 프로젝트의 기본 입력 설정으로 컴파일했다. Play 모드에서 이동과 회전 메서드에 값을 직접 넣어 접지 후 60fps에서 대각선 0.4초에 약 1.2m, 장애물 앞 Z 3.15m 정지, 좌우 90° 회전과 상하 제한을 확인했다. 에디터 SearchDatabase 예외가 별도로 기록됐다. 실제 장치 입력과 새 Input System 경로, 메뉴 연동은 미검증이다.
- [고프레임에서 이동이 끊기는 문제](../troubleshooting/player-high-fps.md)
- [낮은 천장 밑에서 점프하면 뜬 채로 이동하는 문제](../troubleshooting/jump-ceiling-float.md)
- [가구에서 점프하면 천장을 뚫고 맵 밖으로 나가는 문제](../troubleshooting/jump-through-ceiling.md)

## 달리기, 앉기

- FirstPersonPlayer.cs에서 CharacterController.Move로 수평 이동과 중력을 함께 처리한다. Inspector의 Run Speed, Crouch Speed, Crouch Height로 조절한다.
- Player_Test에서 WASD와 좌우 Shift 중 하나를 함께 누르면 5.5m/s로 달리고 놓으면 걷는다. 점프는 2026-12-29에 삭제해 Space를 눌러도 움직이지 않는다. 아래 점프 기록은 삭제 전 결과다.
- C를 한 번 누르면 키를 놓아도 높이 1.1m, 눈높이 0.9m로 앉는다. Shift를 함께 눌러도 1.5m/s로 이동한다. C를 다시 누르면 머리 위 공간이 확보되는 즉시 일어난다. 앉고 설 때 눈높이는 0.3초에 걸쳐 부드럽게 바뀌며 Inspector의 Crouch Seconds로 조절한다. 앉을 때는 충돌 크기도 눈높이를 따라 줄고, 일어설 때는 머리 위 공간을 확인한 뒤 바로 커진다.
- 작은 솔로 바닥 오염을 닦는 동안에는 자동으로 앉고 버튼을 놓으면 일어선다. C로 이미 앉아 있었다면 계속 앉아 있다. [조건과 검증](cleaning.md) 조경 실습에서 낫으로 풀을 베거나 잡초를 뽑거나 모종을 심을 때도 같은 방법으로 앉는다. [조경 실습](license.md#조경-실습)
- 임시 프로젝트에서 60fps Play 모드로 이동 메서드에 입력값을 전달했다. 대각선 달리기 0.5초에 약 2.74m 이동했고 공중 재입력에도 약 1.2m 상승 후 착지했다. 앉은 상태에서 점프가 차단됐고 임시 천장 아래에서 C를 놓아도 높이가 유지됐다. 천장을 제거하자 키 1.8m와 눈높이 1.6m로 복귀했다. 실제 키보드 및 새 Input System 입력은 미검증이다.

## 임시 손 모델

- Player.prefab의 Main Camera 아래 HandRoot에 CrateGrip과 BroomGrip을 두었다. 가죽 장갑과 소매는 기본 도형과 Features/Player/Materials의 재질로 만들었다. 자세별 손 모델은 각 Grip의 자식으로 교체한다. PlayerHands.cs가 자세를 전환하며 Player.prefab의 BareGrip과 양손을 Inspector에서 연결해 재사용한다.
- Player_Test에서 아래를 보고 앞쪽 쓰레기를 좌클릭하면 [왼손의 보자기](litter-bag.md)에 오른손으로 담는다. 왼쪽 상자를 E로 집거나 휠에서 빗자루를 선택하면 해당 자세가 보인다. 상자는 빈 바닥을 조준해 E로 놓고, 빗자루는 휠에서 빈손을 고르면 맨손 자세로 돌아온다.
- Unity 6000.4.0f1 임시 프로젝트 Play 모드에서 상호작용 메서드를 직접 호출해 손 표시 전환과 도구 부착을 확인했다. 실제 입력과 화면상 손 모양은 수동 검증 전이다. [대상 판정](interaction.md) · [쓸기 동작](tools.md)

### 상자 운반 자세 변경

PlayerHands.cs에서 CrateGrip은 양손 표시만 담당한다. 상자는 화면 중앙 조준점을 따라 월드에서 이동한다. Player_Test에서 상자를 집고 [배치 또는 취소](interaction.md)하면 운반 자세가 끝나는 것을 Play 모드에서 확인했다.

### 도구 선택 입력

FirstPersonPlayer.cs는 우클릭 중 이동과 시점 입력을 멈추고 중력은 유지한다. PlayerHands.cs가 메뉴를 닫은 후 새 입력부터 도구 사용을 받는다. 운반 중 취소와 장착 검증은 [도구](tools.md)에 기록했다.

FirstPersonPlayer.cs의 C 입력을 토글로 변경했다. Player_Test Play 모드에서 입력값을 전달해 키 해제 및 도구 교체 후 앉기 유지, 재입력으로 일어서기, 천장 아래 일어서기 보류와 복귀를 확인했다.

FirstPersonPlayer.cs와 PlayerHands.cs는 창문 확대 중 이동과 시점 회전, 도구 전환을 막고 마우스 이동을 천에 전달한다. [창문 복귀 검사](cleaning.md)에서 원래 위치, 각도, 장착 상태가 복원됐다.

라이선스 실습에서 문지르거나 담그는 동안(`PlayerHands.HoldsView`)에도 이동과 시점 회전을 멈추고 마우스 이동을 손에 든 도구에 전달한다. [대장장이 실습](license.md#대장장이-실습)

## 맨손 양팔 모션

PlayerHands.cs는 카메라 아래 BareGrip을 사용하고 운반, 도구 사용, 창문 확대 중에는 숨긴다. FirstPersonPlayer.cs에서 이동 후 실제 속도와 접지 상태를 BareArms.cs에 전달한다. 정지 상태에는 작은 호흡 동작을 적용하고 이동 시 양팔을 교대로 흔든다. 달리면 보폭과 흔들림이 커지고 앉으면 손이 내려간다. 점프 시 양팔을 들고 낙하 속도에 따라 착지 반동을 준다.

Player_Test에서 빈손으로 WASD, Shift, C를 사용한다. Unity 6000.4.0f1 Play 모드에서 이동 메서드에 60fps로 입력을 전달해 정지, 걷기, 달리기, 점프, 착지, 앉기를 렌더링했다. 대걸레와 시체 운반 중 맨손 숨김 및 해제 후 복귀를 확인했다. 실제 키보드 입력은 별도로 확인하지 않았다.

## 공용 Unity 프로젝트에 통합

저장소 안의 Medieval Cleaner Simulator 프로젝트에서 Assets/_Project/Core/Player/Movement에 FirstPersonPlayer.cs와 BareArms.cs를 두고 [상호작용 코드](interaction.md)는 옆의 Interaction 폴더에 두었다. 재질은 Features/Player 아래에 유지하고 프리팹은 Prefabs/Player에 둔다. Player.prefab에서 BareGrip과 양손 및 URP 카메라 참조를 확인한다.

Unity 6000.4.0f1에서 Player_Test를 Play하여 9개 테스트 그룹의 자동 검사 107개를 통과했다. 6개 스크립트 GUID가 이전과 동일하며 씬에 누락된 스크립트가 없었다. 테스트 중 에디터 SearchDatabase에서 인덱스 예외가 한 번 기록됐다. Lobby와 Main의 빌드 순서를 유지했다.

PR 검증 시 main 6aa2a77을 반영하고 Unity 6000.4.0f1에서 위 9개 그룹 107개 검사를 다시 통과했다. 스크립트 누락과 검색 인덱스 예외는 기록되지 않았다.

### 2026-12-21 · 현장 1인칭 조작 (Unity, 저장소 밖 단독 프로젝트)

- `FieldController`: CharacterController 이동(WASD, 3m/s·운반 2.4m/s), 마우스 시선(±80°, 커서 고정), 1~3 도구, Enter 정산, Esc·포커스 상실 시 멈춤(접촉점 해제, 운반물 유지). 현장 동안 메인 카메라를 플레이어 머리로 옮긴다.
- 검증: PlayMode 현장 시험 통과(위치·시선은 검사용 함수로 정함). 실제 마우스·키보드 조작은 개발자 Play로 확인한다.

### 2026-12-21 · 현장 이동·시점 시안 (웹)

- 웹 시안 `web/economy/field.js`(현장 1인칭, three.js 0.160)와 `mockup.js`(계약 상세·현장 연결), 대상 ST-01 마구간 통로·WS-01 목공방.
- WASD 보행 3m/s(운반 2.4m/s), 입력 벡터 길이 최대 1, 장애물은 반지름 0.3m 원과 직사각형 밀어내기. 마우스 시선(포인터 잠금), 수직 시야각 65°, 상하 ±80°. 1~3 휴대 칸(빈 칸 무시), Enter 정산(필수 미달이면 남은 항목 안내), Esc → 잠시 멈춤(계속 / 의뢰 포기 → 확인). 포인터 잠금이 풀리면 이동·작업을 멈추고 직전 접촉점을 해제한다.
- 손에 든 도구는 VARCO 빗자루 GLB를 쓴다(판정은 화면 중앙 조준점 기준이 먼저).
- 검증(브라우저): 두 현장 진입·정산·포기 흐름, 콘솔 오류 없음. 포인터 잠금 실제 조작은 개발자 확인 필요.
## 1인칭 팔 모델 (VARCO)

임시 도형 손을 대체할 양팔 스태틱 메시를 VARCO로 생성해 Art/Player/FirstPersonArms에 추가했다. 컨셉 이미지(T_FPArms_Concept_A)를 Generate3D(삼각형 30,000, PBR 2048)로 변환했다. 리넨 소매가 상완 중간까지 이어지고 손목 가죽 끈과 갈색 가죽 장갑을 낀 중립 그립 자세다.

- 파일: SM_FPArms_Worker.fbx(메시 1개에 양팔, 스킨 없음, 텍스처 내장), T_FPArms_Worker_BaseColor/Normal/ORM.png(2048, ORM은 glTF 배치 R=AO, G=Roughness, B=Metallic), 컨셉 A·B.
- 결정: VARCO Rig(humanoid-fingers)는 몸통 없는 팔 메시에서 가중치가 척추·다리 본에 배정돼 SM_ 메시에는 적용하지 않았다. 손가락 리깅 버전은 아래 [손가락 리깅 팔](#손가락-리깅-팔)로 따로 만들었다.
- 결정: Player.prefab과 PlayerHands.cs, BareArms.cs의 연결은 바꾸지 않았다. 모델 교체는 임포트 설정 확인 후 별도 작업으로 진행한다.
- 원본 축척은 팔 길이 약 0.98m로 크며, 손이 glTF +Z 방향으로 앞을 향한다. 기존 Sleeve.mat(청록색)과 색이 다르다.

### 검증 방법

1. Unity 6000.4.0f1에서 Art/Player/FirstPersonArms 폴더를 임포트해 .meta를 생성한다.
2. SM_FPArms_Worker.fbx의 Model 탭에서 Scale Factor를 약 0.6으로 맞추고, Rig는 None 또는 Generic으로 둔다.
3. URP Lit 머티리얼에 BaseColor(sRGB), Normal(Normal map)을 연결한다. ORM은 sRGB를 끄고 R 채널만 Occlusion으로 쓰며 Metallic 0, Smoothness 약 0.2로 둔다.
4. Player_Test에서 Main Camera 아래에 임시로 놓고 소매 절단면이 화면 밖으로 나가는지 확인한다.

### 검증 결과

GLB 파싱으로 삼각형 30,000, 정점 20,605, 머티리얼 1개, 바운딩 X ±0.382 · Y ±0.332 · Z ±0.492를 확인했다. 셰이딩 미리보기에서 손가락 다섯 개가 분리되고 좌우 대칭이 맞았다. 소매 주름이 다소 울퉁불퉁하고 AI 언랩 아틀라스라 소매·장갑 경계에 번짐이 생길 수 있다. Unity 임포트(축, 스케일, 머티리얼)는 아직 에디터에서 확인하지 않았다.

### 손가락 리깅 팔

SK_FPArms_Worker.fbx는 손가락까지 리깅된 양팔이다. 같은 팔 디자인을 레퍼런스로 손가락을 벌린 전신 T포즈 캐릭터를 생성하고, VARCO Rig(humanoid-fingers)로 리깅한 뒤 Blender 5.2.5에서 상완 중간 바깥의 양팔만 남겼다.

- 메시: 정점 11,982, 삼각형 16,839. 텍스처는 FBX에 내장하지 않고 T_FPArms_Worker_Rigged_BaseColor/Normal/ORM.png(2048)를 함께 둔다. 리깅용 컨셉은 T_FPArms_Concept_TPose.png다.
- 본: 53개(몸통·다리 22, 손가락 손당 5×3마디, Root)를 Humanoid 아바타용으로 모두 남겼다. 다리·몸통 본에는 메시가 없다.
- 자세와 축척: T포즈이며 키 1.75m 기준(양손 끝 너비 1.748m)이다. 1인칭 자세는 Unity에서 본 회전이나 애니메이션으로 잡는다. 손가락은 로컬 Z축으로 굽히고 엄지(Finger0)는 X축 쪽으로 모은다.
- 주의: 상완 절단면이 열려 있어 URP Lit의 Render Face를 Both로 둔다. 손등에 밝은 사각형 텍스처 자국이 있어 주먹 자세에서 보인다. 소매 주름이 울퉁불퉁하다.

검증 결과: Blender에서 팔 영역 정점 11,982개의 주 가중치가 모두 같은 쪽 팔·손·손가락 본이었고(Spine·Leg 계열 0), 가중치 없는 정점은 0개였다. 손가락 본을 Z축 45° 굽힌 렌더에서 주먹이 깨지지 않았고 전완 60° 굽힘에서도 찢어짐이 보이지 않았다. FBX를 Blender로 다시 불러와 본 53, 정점 11,982, Armature 모디파이어를 확인했다. Unity 임포트(축 변환, 스킨 표시, Avatar 생성)는 아직 에디터에서 확인하지 않았다.

### 쥔 손 리깅 팔

SK_FPArms_Worker_Grip.fbx는 SK_FPArms_Worker.fbx와 같은 메시·본·가중치에서 양손이 지름 약 3.4cm 막대를 쥔 자세를 기본 자세(바인드 포즈)로 굳힌 버전이다. VARCO 웹 애니메이션 스튜디오의 손 포즈(쥐기)는 FBX 내보내기에 포함되지 않아 Blender 5.2.5에서 직접 잡았다.

- 손가락 1~4는 로컬 Z축으로 마디별 85°/85°/50°(약지 88°, 새끼 90° 첫 마디)를 준다. 오른손은 부호가 반대다. 각도는 검지·중지 관절이 반지름 2.7cm 원에 맞도록 계산했다.
- 엄지는 왼손 X 65°·Z −70°, 오른손 X 70°·Z 45°(부호 반영)와 끝 두 마디 45°로, 끝이 검지 둘째 마디 위로 감기도록 찾았다.
- 메시를 자세대로 변형한 뒤 그 자세를 본의 기본 자세로 적용하고 Armature를 다시 연결했다. Unity에서 애니메이션 없이 쥔 손으로 보이며 손가락 본을 돌려 더 쥐거나 펼 수 있다. 텍스처는 SK_FPArms_Worker와 같은 T_FPArms_Worker_Rigged_*.png를 참조한다.

검증 결과: Blender 재임포트에서 본 53, 정점 11,982, 삼각형 16,839, 가중치 없는 정점 0, 포즈 회전 0을 확인했다. 원본 대비 위치가 바뀐 본은 양손 손가락 20개뿐이다. 지름 3.4cm 원기둥을 넣은 렌더에서 네 손가락과 엄지가 막대를 감싸고 관통이 보이지 않았다. Unity 임포트는 아직 에디터에서 확인하지 않았다.

### 빗자루 쥔 팔을 Player.prefab에 적용

Player.prefab의 BroomGrip 아래에 SK_FPArms_Worker_Grip 인스턴스 FPArms를 두고 기존 한 손 표시를 유지했다. 도형 손 LeftHand와 RightHand는 삭제하지 않고 비활성화했다. 다른 스크립트가 참조하지 않는 것을 확인했다.

- 머티리얼은 M_FPArms_Worker_Rigged.mat(URP Lit, BaseColor·Normal, Metallic 0, Smoothness 0.2, Render Face Both)다. FBX는 Rig Generic, 애니메이션·머티리얼 가져오기 없음으로 임포트한다. ORM은 URP Lit 채널 배치와 달라 연결하지 않았다.
- 왼손 쥔 원의 중심이 기존 LeftHand 자리(BroomGrip 로컬 Y −0.21)의 자루 축에 오고, 검지 쪽이 빗자루 머리를 향하게 맞췄다. 어깨는 손이 닿도록 몸보다 앞(BroomGrip 기준)으로 당기고 2본 IK로 위팔·아래팔을 회전했으며 손목 비틀림의 60%를 아래팔에 나눴다. 오른팔은 RightArm 본을 0.001배로 줄여 숨겼다. 이 값들은 프리팹 인스턴스의 Transform 오버라이드로 저장되어 Prefab Mode에서 조정할 수 있다.
- 결정: 두 손 버전도 비교했지만 기존 오른손 자리가 1인칭 화면 밖이라 차이가 보이지 않아 한 손으로 정했다.
- 주의: 팔이 BroomGrip을 따르므로 쓸기 동작에서 어깨까지 함께 움직인다. 쓸기 중 화면 왼쪽 아래 끝에 소매 절단면이 조금 보일 수 있다. 자루 지름(4.5cm)이 쥔 손 기준(3.4cm)보다 굵어 가까이에서 약간 겹친다.

검증 결과: Unity 6000.4.0f1 배치 모드에서 Player_Test를 열어 BroomGrip과 빗자루를 활성화하고, 저장된 프리팹 기준으로 대기·쓸기(stroke 1, push 0.5) 1인칭 화면과 측면 화면을 렌더했다. 왼손이 자루를 쥐고 손 위치 오차가 0.001mm 미만이었다. 같은 프로젝트의 PlayMode 테스트 실행에서 컴파일 오류는 없었고, 저장소에 등록된 테스트는 0개였다. 실제 입력으로 플레이하며 확인하지는 않았다.

### 도형 손을 새 팔로 대체

모든 그립(BareGrip, CrateGrip, BroomGrip, MopGrip, BrushGrip, ClothGrip)의 LeftHand/RightHand 아래 도형 80개(소매·장갑·손가락)를 지웠다. LeftHand/RightHand Transform은 손 위치 표식으로 남겨 PlayerHands, BareArms, ToolWheel의 기존 움직임을 그대로 받는다. Main Camera 아래 FirstPersonArms(SK_FPArms_Worker_Grip 인스턴스)에 Core/Player/Movement/FirstPersonArms.cs를 붙였다.

- FirstPersonArms는 LateUpdate(실행 순서 100)에서 팔마다 Inspector에 지정한 표식 목록 중 켜진 첫 표식을 찾는다. 쥔 손의 막대 축을 표식의 위쪽(Y)에, 아래팔을 어깨 쪽에 맞추고 2본 IK로 위팔·아래팔을 돌린다. 켜진 표식이 없으면 그 팔을 숨긴다. 닿지 않는 거리면 화면 밖의 어깨를 손 쪽으로 민다(Reach Ratio). 손목 비틀림은 Twist Share만큼 아래팔로 나눈다.
- 빗자루는 참고 영상 구도에 맞춰 BroomGrip을 바꿨다. 오른손(RightHand, 자루 위 0.7m)이 화면 오른쪽 아래에서 자루 윗부분을 쥐고 빗자루 머리가 앞쪽 아래로 뻗는다. 왼손 표식은 껐다. 대걸레(MopGrip)는 기존 자세 그대로다.
- 손 모델은 쥔 손 하나뿐이라 맨손·상자 운반에도 주먹으로 보인다. 위치와 각도는 각 그립의 LeftHand/RightHand Transform으로 조정한다.

검증 결과: Unity 6000.4.0f1 배치 모드에서 Player_Test를 열어 맨손, 상자, 빗자루(대기·쓸기), 대걸레, 솔, 천 상태별로 LateUpdate를 직접 호출해 1인칭 화면을 렌더했다. 빗자루는 카메라를 35° 숙인 화면으로 확인했다. 실제 입력으로 플레이하며 확인하지는 않았다.
- 빗자루 쓸기 동작(ToolWheel.Sweep)을 바꿨다. 예전에는 그립을 위로 들고 카메라 앞축으로 기울였다. 이제는 쥔 오른손(BroomGrip 기준 자루 위 0.7m)을 축으로 빗자루 머리가 바닥 위에서 좌우 24°로 쓸린다. 손은 반대쪽으로 5cm 끌린다. 좌·중·우 자세를 렌더로 확인했다. 대걸레 동작은 그대로다.
- (갱신) 빗자루는 대걸레와 똑같이 맞췄다. 쓸기 동작은 ToolWheel.Sweep의 대걸레 동작을 같이 쓰고, BroomGrip의 위치·각도·손 배치는 MopGrip 값을 복사했다. 앞에 적은 영상 구도 자세와 좌우 회전 동작은 쓰지 않는다. (2026-12-28 갱신) 빗자루는 자루를 세워 쥐고 [옆으로 쓰는 동작](tools.md#빗자루-쓸기-동작)으로 대걸레와 나눴다.

### 전신 그림자

1인칭 화면에는 팔만 보이고, 바닥과 벽의 그림자에는 머리·몸통·다리까지 나온다. Player.prefab의 BodyShadow(Art/Player/SK_PlayerBody_Shadow.fbx, 삼각형 15,000)를 Shadows Only로 두고 Core/Player/Movement/PlayerBodyShadow.cs가 자세를 맞춘다.

- 팔: FirstPersonArms가 계산한 팔꿈치·손 위치를 그대로 따르고 어깨만 몸통에 둔다. 도구를 들지 않은 쪽 팔은 몸 옆으로 내린다. 그림자가 겹치지 않도록 화면의 팔은 그림자를 만들지 않는다.
- 다리: 이동 속도에 맞춰 걷고, 앉으면 무릎을 굽힌 뒤 모자란 높이만큼 상체를 숙인다.
- 모델은 팔과 같은 VARCO 전신 리깅 캐릭터에서 만들었다. 그림자 전용이라 UV와 텍스처가 없다.
- E로 든 빗자루를 내려놓던 동작을 PlayerHands.cs에서 없앴다. 상자와 가구를 E로 놓는 동작은 그대로다.

검증 방법: Player_Test에서 해를 등지고 바닥을 본다. 걷기, C로 앉기, 휠로 빗자루 들기에서 그림자를 확인하고, 빗자루를 든 채 E를 눌러 손에 남는지 확인한다.

검증 결과: Unity 6000.4.0f1 배치 Play 모드에서 이동·장착·상호작용 메서드를 직접 호출해 맨손, 걷기, 빗자루, 앉기 화면을 캡처했다. 전신 그림자가 보였고 E 입력 뒤에도 빗자루를 들고 있었다. 실제 키 입력으로는 확인하지 않았다.

PR 검증 시 main 37d2097 기준으로 Unity 6000.4.0f1 배치 Play 모드에서 다시 확인했다. 맨손과 도구 4종, 상자 운반에서 팔과 전신 그림자가 보였고, E 입력 뒤 빗자루 유지, 빈손 선택 시 보관, 상자 배치가 동작했다. 빗자루와 대걸레의 쓸기 궤적은 같았고 시점 0°·30°·60°에서 소매 절단면이 보이지 않았다. 스크립트에서 메서드를 호출한 검사이며 실제 키 입력은 포함하지 않는다.

### 맨손의 편 손

맨손일 때 주먹 대신 힘을 뺀 편 손이 보인다. 모델은 바꾸지 않고 FirstPersonArms.cs가 쥔 손 모델의 손가락 관절 15개씩을 편 자세로 돌린다.

- 편 자세는 Player.prefab의 FirstPersonArms에 있는 Open Fingers 값이다. SK_FPArms_Worker.fbx(T포즈)의 손가락을 중지 쪽으로 모으고 새끼 쪽으로 갈수록 조금 더 굽혔다.
- 손은 엄지가 위로, 손바닥이 안쪽으로 오도록 세운다(BareArms.cs의 Pose). 25°, 45°, 65°, 85°로 돌린 화면을 비교해 손등이 조금 보이는 55°로 정했다. 65° 이상에서는 손이 얇게 보이거나 손바닥이 위로 뒤집힌다.
- 걸을 때는 팔을 약 10cm 내리고 앞뒤로 번갈아 흔든다. 앞으로 온 손만 화면에 올라오고 뒤로 간 손은 화면 아래로 빠진다. 달리면 더 크게 흔든다. 이전에는 두 손을 앞으로 뻗은 채 위아래로만 움직여 어색했다. 걷기·달리기·점프를 연속 촬영해 앞으로 온 손의 손목이 팔뚝과 곧게 이어지는 것을 확인했다.
- 보자기를 들거나 쓰레기를 담을 때, 물건을 당길 때는 BareArms.cs의 LeftGrips와 RightGrips가 켜져 손을 쥔다. 도구와 상자를 들 때의 손은 그대로다.
- 전신 그림자의 손가락도 화면의 손을 따른다(PlayerBodyShadow.cs). 편 손은 쥔 손보다 길어 HeldItemClearance.cs의 벽 확인 거리를 0.12m에서 0.22m로 늘렸다. 쥔 손의 거리는 그대로다.

검증 방법: Player_Test에서 빈손으로 걷고 벽에 붙어 선다. 쓰레기를 좌클릭해 담는 동안 손을 쥐는지, 휠로 도구를 골랐다가 빈손으로 돌아오면 다시 펴지는지 확인한다.

검증 결과: Unity 6000.4.0f1 배치 Play 모드에서 메서드를 직접 호출해 정지, 걷기, 보자기, 당기기, 빗자루, 천, 벽 앞 화면을 캡처했다. 맨손에서만 손이 펴졌고 벽 앞에서 정지·걷기·달리기 200프레임을 위, 정면, 아래 시점으로 확인해 벽 뒤로 나간 손가락 관절은 0개였다. main 91d9a70 기준 EditMode 테스트 121개를 모두 통과했다. 실제 키 입력으로는 확인하지 않았다.

### 남문 마구간 충돌 검사

- `SouthStable.prefab`의 말은 몸통 상자 밖으로 나온 부분까지 정적 메시로 막는다. `HeldItemClearance.cs`는 도구 부품의 각 구간을 감싸는 구로 검사한다. [말과 도구 관통 검사](../troubleshooting/held-item-wall-clipping.md)
- 물통의 바닥부터 테두리까지 하나의 상자로 덮고 벽 쪽 틈을 닫았다. `SouthStable_Test`에서 건초 옆 물통 모서리에 떨어진 뒤 뒤로 걸어서 벗어나는지 확인한다. [착지 검사와 재현 한계](../troubleshooting/stable-trough-corner.md)
- `HeldItemClearanceTests.cs`에서 빈 공간, 얇은 장애물, 말 뒤쪽, 물통 착지 후 후진을 검사한다. Unity 6000.4.0f1 EditMode에서 HeldItemClearanceTests와 FieldMixTests 21건 모두 통과했다.

### 벽 앞의 손과 도구

벽에 붙어 서도 손과 도구가 벽을 뚫지 않게 Main Camera에 HeldItemClearance.cs를 붙였다. [원인과 검증 결과](../troubleshooting/held-item-wall-clipping.md)

도구를 뻗을 때 소매 끝이 보이지 않도록 SK_FPArms_Worker_Grip.fbx의 상완을 연장했다. [원인과 검증 결과](../troubleshooting/tool-sleeve-cut-end.md)

## 빵집 입장 시점

[빵집 첫 방문](medieval-village.md#빵집-문-열기와-첫-방문-시점) 중에는 BakeryEntrance가 CharacterController.Move로 계단을 오르고 카메라의 수직 이동을 완화한다. FirstPersonPlayer.cs는 조작 재개 시 카메라의 현재 상하 각도를 읽는다. Main에서 연출이 끝난 뒤 마우스를 움직여 시작 전의 상하 각도로 돌아가지 않는지 확인한다.

### Main 일시 정지

FirstPersonPlayer.cs는 조작 중 ESC를 [일시 정지 메뉴](pause-menu.md)에 전달한다. 다른 창을 닫아 조작이 복구된 프레임에는 같은 ESC 입력을 다시 처리하지 않는다. 구독자가 없는 단독 씬에서는 기존 잠금 해제를 유지한다.

FirstPersonPlayer.Move에서 충돌체 비활성 중 이동을 생략한다. 오두막 청소와 계단 이동, 상점 보행, 키보드 복귀 재검증 통과. [비활성 컨트롤러 오류](../troubleshooting/player-inactive-controller.md)

## 걷기와 달리기 발소리

FirstPersonPlayer.cs와 Player.prefab에서 접지한 동안 실제 이동 거리로 [발소리](sound.md#걷기와-달리기-발소리)를 재생한다. 조작 방식은 유지했다. 게임과 에디터 컴파일 및 세 가지 프레임 속도의 모의 이동 검사를 통과했다. Player_Test에서 이동·정지·벽 충돌·앉은 이동 시 음량과 간격을 확인한다.
