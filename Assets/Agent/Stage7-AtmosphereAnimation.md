# 단계 7: Cinderwatch 야간 분위기와 작업자 애니메이션

2026-12-04. 별도 구현 컨텍스트에서 Readme/단계4~6, 실제 원본 commit `6640b81286df8b1fd2e5a745b48211c4a9323f83`의 10-gfx/20-post/29-biome/40-fx/50-rig와 screenshot.jpg를 읽고 직접 화면 확인했다. Core/OriginalTutorial/입력/HUD/게임규칙/패키지는 변경하지 않았다. 새 삼항식 없음.

## 구현과 원본 대응

- `VertexSurface.shader`: 원본 10-gfx의 cwH/cwN 보간노이즈와 roughness 관계, 20-post의 Bayer2/4/8 수식을 실제 이식했다. 작은 derivative 표면법선 변화, 버텍스 컬러 채도 억제, 거친 확산/작은 specular, 발광, 실제 주광 그림자와 fog는 새 URP 통합이다. 원본 최종 display 28단계와 달리 표면 linear 56단계 양자화다. 원본 ShaderChunk 문자열/11종 텍스처/전체 후처리 복제 아님.
- PC_Renderer는 **Forward+**다. 첫 일반 additional loop는 조명0으로 표시돼 `_CLUSTER_LIGHT_LOOP` variant와 URP `LIGHT_LOOP_BEGIN`/InputData 화면좌표·월드좌표를 추가했다. Forward/Forward+와 기존 Vertex additional keyword를 지원한다. 글로벌 RP/Renderer 자산은 변경하지 않았다.
- `VisualEnvironment.Setup(parent,camera,surface)`: 원본 Ashen의 차가운 달빛과 amber beacon 대비를 참고했다. 지면을 흙/회색 저채도로 변경하고, 판매소·외곽 3곳에 작은 생성 brazier/발광 flame/실제 PointLight(범위5.7, intensity 약8)를 배치했다. `BrazierFlicker.Configure(light,seed)`가 .94±.105 배율로 광량과 flame scale을 작게 움직인다. 새 장식은 이동/충돌판정에 관여하지 않는다.
- `WellC Night Grade` VolumeProfile: ACES, Bloom(.35), ColorAdjustments(노출+.25/채도-8/대비12), Vignette(.24), Thin1 FilmGrain(.16). 카메라 HDR/postprocessing 활성. 원본 filmic/vignette/grain의 역할을 URP로 대체했다. 맵 전체 판독을 위해 DOF blur는 사용하지 않았고 fog/평면층/그림자로 깊이를 표현한다. 새 custom renderer feature 없음.
- `WellC Scrap glow` 재질 emission .22로 고철/드롭의 노란 식별성을 유지한다. 셰이더 emission은 실제 color에 더해진다.
- MIT 전문은 그대로 보존했고 shader 출처 주석, NOTICE와 Resources/ThirdPartyNotices 대응을 갱신했다.

## 캐릭터 책임/API

- `WorkerRigFactory.Create(parent,material)`가 body/head/arm2/leg2 생성메시와 pivots, `WorkerAnimation`을 구성한다. 분리 limb 구조는 원본50-rig를 참고했지만 형상/모션식은 월천 새 설계다. 기존 정적 `PropMeshFactory.Worker()`는 생성 factory 검증 호환용으로 유지하며 저장씬은 새 rig를 사용한다.
- `WorkerAnimation.Step(previousWorldPosition,direction)`: 논리root 이동 후 시각자식의 이전 화면위치를 받아 .14초 보간/hop/팔·다리 swing/방향 yaw. 연타시 현재 시각offset에서 재시작한다.
- `Hit()`: .32초 squash/recoil. `SetProtection(bool)`: visual scale의 작은 맥동. `ResetPose()`: offset0/rotation identity/scale1 및 모든 limb 회전 초기화. `AdvancePose(deltaTime,clock)`: LateUpdate가 호출하는 시각 전용 시간진행 API(독립 검증에도 사용 가능).
- `GridPlayer`의 Cell/격자제약/즉시 root 위치는 기존대로다. Move 성공 때만 Step, ResetPosition 때 ResetPose, ShowProtection/ShowHit는 view 호출만 한다. GameSession은 성공한 피격에 ShowHit를 호출하고 terminal early return에서 protection을 해제한다. root scale은 항상1이다.
- Editor `WellCSceneSetup.CreateGameScene`은 rig/brazier/flame 메시/재질과 VolumeProfile 및 각 VolumeComponent subasset까지 Generated에 저장한다. 메뉴 `WellC/Create Game Scene` 재생성 API 유지.

## 실제 MCP 검증

`http://127.0.0.1:8080/mcp`, `Well_C@9e856e9a5814417c`에 TEMP Python MCP client로 실행했다.

- 씬 재생성→저장→재로드→Play: Playing/cell(0,0), persistent MeshFilter48/missing0, profile persistent=True/components5, shader compiler messages0. 새 rig 실제 사용 확인.
- 최종 EditMode job `f1042581e6fa4bf199ba74ca38b9c8e3`: **19/19 통과, 실패0/스킵0, 1.1386455초**. Core16+기존 생성3. 새 애니메이션 테스트는 단계8 독립검증에서 추가 가능.
- 실제 idle time5.824→7.386: 시각y -.01177→-.00201, head x358.412→1.609, logicalroot (0,.65,0) 불변.
- TryMove up 즉시 cell(0,1)/root(0,.65,1). TimeScale0 상태에서 AdvancePose(.055,clock): visual(0,.1793,-.6583), 팔33.04°/다리-33.04°. .2초 추가 후 xz0/다리0 복원. `move-a/b` 두 PNG를 직접 열어 hop/착지와 위치변화를 확인했다.
- 실제 GameSession.ReceiveHit 경로를 MCP reflection으로 호출: visual recoil z-.0636/scale(1.10,.88,1.10)/tilt-9.55°, rootScale1. protection 해제 후 .5초 진행/clock0에서 offset0/scale1/rot0.
- GridPlayer 연속5회 right→경계 right 거부False/offset불변, 충분히 진행하면 root(5,.65,0)/visualoffset0. Restart는 cell(0,0)/offset0/scale1/rot0 확인.
- Play중 강제 script compile 요청을 한 차례 보내 도메인리로드에서 GameSession runtime 필드가 소실되는 NullReference와 missing behaviour 경고가 발생했다. Stop→저장씬 reload→Play로 복구했다. 최종 안정 Play 및 이후 콘솔 error/warning0. 실행중 코드수정 hot reload 지원을 추가하지 않았다.

## 최종 캡처/상태

다음 파일을 실제 game_view로 촬영하고 view_image로 모두 직접 열었다.

- `Assets/Agent/wellc-stage7-landscape-final.png` 731×411.
- `Assets/Agent/wellc-stage7-portrait-final.png` 720×1280.
- `Assets/Agent/wellc-stage7-move-a.png`, `wellc-stage7-move-b.png`: 시간제어한 이동 자세 증거. TimeScale0에서 일부 IMGUI가 캡처되지 않아 HUD 최종검증용은 위 final 두 파일이다.

최종은 청회색 바닥/그늘과 주황색 빛 웅덩이3곳, bloom/flame, 거친 미니어처 표면을 보여준다. 고철/차량/worker/SELL/HUD와 전체맵이 판독된다. 작은 가로화면의 개별 물체는 작다. 원본의 산/숲/성/전투/카메라 이동은 요청범위에 포함하지 않았다.

TimeScale1 복원→Play중지→씬재로드로 임시 상태 제거했다. 다시 Play에서 초기상태/저장참조/ShaderMessages0/콘솔0 및 최종캡처 확인 후 **Play중지→씬재로드→저장, playing=False/timeScale1**, GameView index1(16:9) 복원 완료.

미검증: 모바일 실기기/빌드/성능, 사람의 물리키보드·터치, 원본과의 픽셀동일성, 장시간 수동 플레이. DOF/원본 fullscreen AO·mist pass는 이식하지 않았다.
