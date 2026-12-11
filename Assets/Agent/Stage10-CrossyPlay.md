# 단계 10: 길건너 보완 Unity 연결

2026-12-04. 새 컨텍스트에서 Readme/ImplementationPlan/단계7·8·9와 실제 소스를 읽었다. 공식 배너 TEMP 참조와 기존 단계7 세로 캡처를 직접 보고, 자체 Worker/Cinderwatch 메시 구조를 유지했다. Core 규칙/테스트/경제/라이선스는 수정하지 않았다. 새 삼항식 없음.

## 책임/API와 기본값

- `GameSession`이 실행당 `LevelDefinition`/`LaneSimulation` 하나를 생성해 `GridPlayer.Configure(level,simulation)`으로 공유한다. `GridPlayer.Board`, `LogicalX`, 기존 `Cell`/`Move`/`ResetPosition` 계약 유지. standalone에는 기본 board/lanes가 있어 기존 animation fixture와 호환된다.
- `GridPlayer.Advance(seconds)`만 `BoardPlayer.Advance`를 호출한다. 강 위 root는 연속 X/정수 Row, 발 높이에 맞춰 y1.04, 육지 .65다. WorkerAnimation은 child만 움직인다. 높이 전환도 기존 moveOffset.y에 hop을 더해 보간한다.
- 프레임: Game.Tick/만료drop 동기화 → terminal 입력clear/보호표시해제 → 입력buffer 조회/쿨다운허용시 소비·Move → 물추락검사 → 살아있으면 board.Advance 정확히1회 → 물추락검사 → swept damage → 성공이동일 때만 pickup/기존drop회수/판매 → lane view sync → 보호표시. instant 이동충돌은 Move 직후 swept=false. Move 직후 terminal이면 Advance하지 않는다. 생성 당프레임 drop은 기존 count로 제외하며 정지 다음frame에도 자동회수하지 않는다.
- `ReceiveHit(int damage=3)`가 Game.Hit/rig recoil/FX/drop을 연결한다. 물은 FailRun + EndReason + 파란 Splash다. terminal HUD에는 회수스냅샷/이전 RECOVER 메시지를 숨긴다. 재시작은 game/lanes/player/input/FX/pickup/camera를 복원한다.
- `LaneObjectView`는 serialized objectIndex로 Objects를 읽기만 한다. 13개 view(자동차/트럭6, 로그6, 열차1), 이전 VehicleHazard 생성0/Advance 호출0. 기존 클래스는 소스호환용으로 남는다. 차량 길이·로그 길이/위치·방향은 Core 값이며 Train은 Passing에만 활성이다.
- `CrossingMeshFactory`가 다색 자동차/트럭, 통나무, 청색수면, 침목/철도, Tree/Bush/Rock을 코드로 생성한다. 장애물8칸은 Core와 동일. x±20/z-18..30의 낮은 주변지형/외곽초목/grass 경계석으로 월드 여백을 채운다. Warning이면 실제 붉은 emissive 램프 점멸과 amber HUD 문구를 보인다. 씬 생성기가 새 mesh/material/Volume subasset/rig 참조를 기존 경로에 저장한다.
- `QuarterViewCamera.Follow`는 full rect, pitch50/yaw-25, ortho Max(4.3,3.5/aspect), player +Z1.8 lookahead, exponential8 양방향 추적이다. player 위치에 따라 가로 강끝과 출발 판매점까지 돌아간다. ResetFollow로 restart 즉시복원. 맵 전체 고정노출/전진강제/후진탈락 없음.
- 근접화면 가독성을 위해 기존 shader micro-normal 강도 .035→.01, FilmGrain .16→.07. 원본 cwH/cwN/Bayer/roughness 구조, 밤조명/호박빛 pool/후처리 유지.
- `HudLayout`은 표시와 pointer hitrect를 공유한다. 상단116 logical px overlay, 작은 restart, 아래38px 도움말/작은 화살표pad다. `GridInput`은 Input System Mouse/Touchscreen/Keyboard 전용. world tap=forward, swipe 주축4방향, threshold28×UI scale px. UI→world/world→UI는 취소. terminal은 world를 모두막는다.
- `QueueMove`는 한 칸만 저장(새 입력으로 교체), expiry .2초. `ReadDirection`은 expire 전 유지, `ConsumeMove`는 이동시도시 소비한다. session .14초 cooldown 중 보존, 막힌칸/경계는 재시도고착하지 않고 소비. key repeat .16초. ResetInput은 buffer/gesture/repeat 전체초기화.

## 실제 MCP 기본 검증

Unity MCP instance Well_C@9e856e9a5814417c. Editor Stop 확인 후 refresh/compile, 씬 재생성→저장→reload→Play로 확인했다.

- 회귀32/32 통과, 실패0/스킵0, 최종 논리/애니메이션 변경후 job `1dff28b1ef774709b9667144a7048862`, 1.3184251초. 이후 시각 micro-normal/grain 및 terminal 안내문만 변경했다.
- reload Play: moving view13/VehicleHazard0, missing mesh0/nonpersistent mesh0, shader `WellC/Vertex Surface` compiler messages0.
- 실제 TryMove 경로 (-1,0)→(-1,1) 수집6→(-1,0)→(0,0) 판매600000.
- 시간제어 검증: row6 강 위 .5초 Advance로 X+.4, rooty1.04. Passing 시 train active. 로그밖 옆이동은 GameOver/`Fell into the river`. Restart Playing/cell0/FX·buffer clear.
- 보유9 피격후 보유3/drop1, 정지 Update2회에도 보유3/drop1 유지. 새 drop 자동회수 회귀 없음.
- cooldown중 QueueMove up은 보존되고 cooldown해제 Update에 cell(0,1), restart 후 direction0.
- pointer handler 직접호출: world tap up/오른 swipe right, UI press→world release와 world press→UI release는 direction0. 실제 물리터치/키보드 device event 주입 검증은 단계11 범위다.
- 가로731×411/세로720×1280 game_view를 직접 캡처하고 view_image로 확인. full world/커진 worker/간결overlay/화살표pad/청색강/로그/차종/철도열차를 확인했다. 세로 worker 높이 약90px. shader 강도조절 전후 캡처에서 표면 잡음 감소 확인.

최종 캡처: `wellc-stage10-landscape-final.png`, `wellc-stage10-portrait-final.png`(최종표면/화살표), `wellc-stage10-river-train-final.png`(열차/강 carry, 표면강도조절 전). 중간 단계10 캡처도 비교증거로 남긴다.

콘솔의 제품 error/warning은 없었다. MCP `[WebSocket] Unexpected receive error: WebSocket is not initialised` 1건이 domain전환 뒤 있었고 후속 도구는 정상복구했다. 한 번 잘못된 Shader.Find 이름을 사용한 임시 probe가 ArgumentNullException을 반환했으며 실제 sharedMaterial.shader 조회로 messages0을 확인했다. 실행중 강제컴파일은 하지 않았다.

독립 단계11: 실제 device 입력/타이밍, 장시간왕복/경고·위험상호작용, 카메라 양방향 smooth와 강끝, 저장참조 전체를 추가검증한다. 모바일 실기기/빌드/성능은 이번 단계 미검증. 유한13행이고 UI 영어는 기존 게임표기를 유지한다.

최종 재컴파일/저장씬 reload→정상Play에서 Playing/cell0, missing/nonpersistent mesh0, shader messages0, console error/warning0을 다시 확인했다. TimeScale1, GameView index1(16:9) 복원 후 Stop→reload→save 완료.

열차/강 캡처는 연속Move 직후 hop 시각offset이 남은 순간이다. 추가 실제settle 검사: 강row6에서 AdvancePose(.3,clock0) 후 rootY1.04/worker 전체mesh 최저 world vertex .4799999/log renderer bounds top .4825(상단나무띠 포함)로 발이수면이아닌통나무상단과정렬됨을확인했다. 검사뒤 다시 Stop→reload→save했다.
