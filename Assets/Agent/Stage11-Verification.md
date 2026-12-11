# 단계 11: 길건너 보완 독립 검증

2026-12-04. 이전 대화 없이 Readme/ImplementationPlan/단계9·10 인계와 실제 소스를 읽고 Unity MCP `Well_C@9e856e9a5814417c`에서 검증했다. 제품 코드 수정은 없으며 Visuals 회귀 테스트 3개와 해당 어셈블리의 Core 참조를 추가했다.

## 자동 회귀와 정적 확인

- MCP EditMode **35/35 통과**, 실패0/스킵0. job `4e5369a44d4c4d52829cedb1f21c0d19`, 1.5598703초. 기존32개와 신규 `CrossingAdapterTests` 3개다.
- 신규 검증: 강 진입 시 visual의 높이/위치 연속성, settle 후 발 y.48와 로그 상단 y.4825 정렬, .5초 carry X+.4가 hop을 다시 시작하지 않음, 강 이탈/Reset 복원. 비활성 열차 view의 Warning→Passing→Rest→Reset→Passing 재활성. 차량/로그/열차 생성 메시 길이와 Core 길이 일치 범위.
- 최초 테스트35개 중 길이 테스트1개가 열차 끝의 .06씩 inset을 허용하지 않아 실패했다. 4객차 연결 간격을 확인하고 열차 허용값만 .13으로 고쳤다. 제품 메시를 바꾸지 않았으며 최종 전체35개가 통과했다.
- Core `noEngineReferences=true`, UnityEngine/UnityEditor 참조와 삼항식 없음. Unity 게임 소스에도 삼항식 없음. 단일 `GridPlayer.Advance`와 공유 Lanes, terminal 이후 Advance 차단, 읽기 전용 lane view, 이동 성공시에만 수집/회수, GameOver에서 RECOVER/철도 경고를 표시하지 않는 HUD 조건을 확인했다. Cinderwatch MIT LICENSE와 저작권 표시는 유지된다.

## 실제 씬과 통제된 플레이 검증

저장→reload→Play한 실제 씬에서 GameSession/GridPlayer가 같은 Lanes를 참조한다. lane view13(차/트럭6·로그6·열차1), 이전 VehicleHazard0. missing/transient mesh0, 비영속/누락 sharedMaterial0. Volume profile/하위 component는 모두 영속 참조이며 `WellC/Vertex Surface` shader messages0이었다.

아래 규칙 검증은 TimeScale0, GameSession 자동 Update 중지, cooldown 해제 후 실제 `TryMove`/adapter 또는 명시적 Update 호출을 사용했다. 자동 플레이/난이도 검증과 구분한다.

- 실제 TryMove로 (-1,1) 수집6→판매점 귀환→판매600000. 중앙 로그가 정렬된 T0에서 row0→8→0 왕복, 카메라 앞/뒤 추적 위치 차이8 확인. 기존 쿨다운을 기다리며 전체 위험구간을 완주했다는 의미는 아니다.
- row6에서 `GridPlayer.Advance(.5)` 후 X0→.4, 지지 로그도 +.4, root y1.04. 이어 dt0 세션 Update에서 X.4 유지하여 중복 carry 없음.
- row9 Warning에는 열차 비활성, 1.65초 진행시 Passing/활성. 같은 실제 세션 Update에서 보유24에 피해12 적용→보유6/drop6. 추가 .85초 진행 후 Rest/비활성. 경고등 점멸 및 HUD 경고는 Core RailPhase를 읽는 경로를 정적으로 확인했다.
- Recovery 스냅샷이 활성인 상태에서 로그 밖으로 이동하면 GameOver/`Fell into the river`. 추가 이동 거절, terminal Update의 lane 정지와 입력 clear 확인. HUD의 terminal 분기는 해당 물 탈락 이유를 표시하며 RECOVER 시간을 숨긴다.
- 보유9에서 피해3→보유3/drop1. 정지 Update2회에도 유지. 떠났다 다시 진입하면 보유6/drop0. 생성 즉시/다음 정지 frame 자동회수 회귀 없음.
- (-4,1) 장애물 이동 거절과 visual pose 불변. cooldown 중 buffer 보존→해제 후 한 칸 이동→추가 Update에서 중복이동 없음. Restart로 buffer/pose/논리위치/게임 상태 복원.

## 입력과 화면

- 실제 InputSystem 합성 Mouse 이벤트를 `QueueStateEvent`로 넣고 **자동 PlayerLoop의 InputSystem/GridInput.Update**를 통과시켜 tap=(0,1), 오른 swipe=(1,0)을 확인했다. 제품 private pointer handler 직접 호출로 대체하지 않았다.
- 비포커스 Editor의 기본 pointer 라우팅에서는 최초 합성 이벤트가 게임에 전달되지 않았다. 검증 중에만 IgnoreFocus/AllDeviceInputAlwaysGoesToGameView와 추가 합성 Mouse를 사용했다. 완료 후 원래 ResetAndDisableNonBackgroundDevices/PointersAndKeyboardsRespectGameViewFocus로 복원하고 추가 device/Editor callback을 제거했다.
- 별도 `QueueStateEvent→InputSystem.Update→GridInput.Update` 명시 호출에서는 UI press→world release와 world press→UI release가 모두 취소됨도 확인했다. 물리 마우스/터치 실기기 검증은 아니다.
- `wellc-stage10-landscape-final.png`(731×411), `wellc-stage10-portrait-final.png`(720×1280)를 직접 열어 확인했다. 화면 전체 월드, 근접 worker, 간결 HUD/작은 방향 pad, 청색 강·통나무·차종·철도와 기존 야간 조명 유지 확인. 별도 river/train 캡처를 정지 자세의 발높이 증거로 사용하지 않았다.

## 최종 상태와 제한

검증 설정을 제거하고 Stop→reload→TimeScale1 정상 Play에서 Playing/cell(0,0), session/input enabled, view13, missing/transient mesh0, shader messages0을 다시 확인했다. 마지막 Stop→reload→save 완료: playing=false, compiling=false, TimeScale1, GameView index1, scene dirty=false. 콘솔 error/warning0.

모바일 실기기/빌드/성능/장시간 균형 및 자연시간 전체 코스 완주는 미검증이다. 외부 합성 이벤트와 통제된 시뮬레이션 결과를 실제 하드웨어 플레이 결과로 주장하지 않는다.
