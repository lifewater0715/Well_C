# 단계 3: 독립 검증 결과

2026-12-04, 이전 대화 없이 구현 계획·1/2단계 인계·실제 소스를 읽은 별도 컨텍스트에서 검증했다. Unity MCP `http://127.0.0.1:8080/mcp`, `Well_C@9e856e9a5814417c` 에디터를 실제 호출했다.

## 판정과 수정

MVP 코어 규칙과 Unity 플레이 연결을 확인했다. 요구 범위 내 UI 결함 2건을 수정했다.

1. **Input System Only에서 화면 버튼 입력이 전달되지 않음.** 프로젝트 `activeInputHandler: 1`인데 기존 `GameHud`가 런타임 `GUI.Button` 입력에 의존했다. 설치된 Input System 공식 문서 `Library/PackageCache/com.unity.inputsystem@7a4e1a2a8194/Documentation~/use-imgui-alongside-input-system.md`도 이 설정에서 런타임 OnGUI 입력 이벤트가 전달되지 않는다고 명시한다. `GridInput`이 `Mouse`/`Touchscreen.primaryTouch`의 누름과 뗌을 처리하도록 수정했다. 같은 버튼 안에서 눌렀다 뗐을 때 방향 입력 또는 재시작을 실행한다. `GameHud`는 표시만 하고, 새 `HudLayout.cs`가 입력/표시 사각형과 화면 배율을 공유한다. Input System 설정과 코어는 유지했다.
2. **DOWN/RIGHT 버튼 글자 잘림.** 실제 가로·세로 스크린샷에서 폭70/글꼴20/기본 패딩 때문에 글자 끝이 잘렸다. 폭90과 가로 간격으로 최소 조정한 뒤 두 화면비에서 전체 글자를 확인했다.

변경 제품 파일: `Assets/WellC/Unity/GridInput.cs`, `GameHud.cs`, 새 `HudLayout.cs` 및 Unity 생성 meta. 추가 게임 기능/치트/디버그 UI는 없다. 원래 튜토리얼 `Readme.cs`는 문서 표시 클래스이며 수정하지 않았다.

## 정적 확인과 단위 테스트

- 코어 asmdef `noEngineReferences: true`, `System` 외 UnityEngine/UnityEditor 참조 없음. 테스트도 순수 코어를 참조하는 Editor 전용 NUnit 어셈블리다.
- `rg`로 `Assets/WellC` 전체에서 `?` 매치 없음. 새 코드 포함 삼항식 없음.
- 지갑/규칙/회수/드롭/게임 상태는 Core, 입력은 GridInput, 위치/표현은 GridPlayer·VehicleHazard·Pickup/DropView, 레벨은 WorldBuilder, 프레임 조합은 GameSession, 표시는 GameHud로 분리했다.
- EditMode 전체 실행: 최초 job `41e79f2fba2042099af66ccaeb55d1e0`, 16 통과/실패0/스킵0, 0.7612683초.
- UI 수정·컴파일 후 최종 job `1edf7ed2a80e4bfa8733c19d576e4a45`, **16 통과/실패0/스킵0**, 0.6914567초.
- 실제 테스트로 고철0 피격, 피해량 일치, 남은 고철 절반 내림, 1.999초 회수 가능/정확히2초 드롭 만료, 중복회수 방지, 부족량 누적회수/초과 소비, 정확한 회수 마감 게임오버, 1초 무적, 판매누적/목표초과, 종료 후 차단, 재시작/드롭ID 보존, 설정/인자/오버플로 경계를 확인했다.

## 실제 Unity 플레이 검증

| 경로 | 관찰 결과 |
| --- | --- |
| 저장된 WellC 씬 로드→Play | Playing, `(0,0)`, 고철0/판매액0, 고철9곳/차량12대 |
| `GridInput.QueueMove`: left→up | `(-1,1)`의 고철6 수집 |
| QueueMove: down→right | 판매점 `(0,0)` 재진입, 고철0/누적600,000원 |
| 코어에 테스트용94개 구성 후 QueueMove로 판매점 밖→재진입 | 누적10,000,000원, Won. 판매 전 운반량만으로 승리하지 않음 |
| Won 후 QueueMove | `(0,0)` 유지. 목표완료 오버레이/비활성 방향버튼 표시 |
| Restart | Playing, 고철0/판매액0/시작좌표, 고철 표시 복원/차량 위치 초기화 |
| InputSystem `KeyboardState(Key.W)` 합성 이벤트 | ReadDirection 키보드 경로로 `(0,2)`까지 반복 이동. 이후 빈 KeyboardState로 해제 |
| 임시 차량을 `(0,1)`에 정지 배치, 고철9 구성 후 QueueMove up | 실제 차량 접촉으로 보유3/드롭3, 코어드롭1/큐브뷰1, 수명2초/무적1초. 생성 이동에서 즉시 회수하지 않음 |
| 위 드롭에서 down→up | down에서 보유3을300,000원에 판매하고 up에서 드롭3 회수. 최종 보유3/드롭0/뷰0 |
| 동일 차량, 고철1 구성 후 QueueMove up | 실제 접촉으로 회수활성/필요2/제한4초/보유0, HUD `RECOVER 0/2 | 4.0 s` 표시 |
| 회수 중 QueueMove left로 일반 고철6 수집 | 회수성공/누적2/보유0/Playing/무적1초 |
| 고철0으로 실제 차량접촉 | GameOver, 이후 QueueMove·TryMove 차단. GAME OVER/PLAY AGAIN 표시 |
| 수정 후 합성 MouseState 누름→뗌 | 화면 UP으로 `(0,1)`, RESTART로 `(0,0)`/상태초기화, GAME OVER의 PLAY AGAIN으로 Playing 복귀 |
| 수정 후 합성 TouchState Began→Ended | 화면 UP으로 `(0,1)`, RESTART 초기화, Won 중 방향입력 차단, PLAY AGAIN으로 Playing/판매액0/시작좌표 복귀 |

차량 배치/소지량 구성과 정지 화면 관찰용 `Time.timeScale=0`은 MCP execute_code에서만 사용했다. 제품 코드는 우회 입력을 추가하지 않았다. 최종 플레이 중지·저장씬 재로드로 임시 차량 구성/시간배율/고철 상태를 버렸다. 검증 스크립트와 JSON은 OS TEMP에만 저장했다.

## 화면과 최종 상태

- 실제 GameView **731×411 가로**, 임시 고정 GameView **720×1280 세로**를 설정해 직접 스크린샷을 열었다. HUD/회수줄/전체 맵/하단 버튼 영역은 겹치지 않았다. 승리·게임오버 오버레이를 확인했다. 방향 버튼 글자 잘림 수정 후 양쪽에서 전체 표시됨을 확인했다.
- 검증용 세로 GameView 항목을 제거하고 기존 해상도 선택을 복원했다.
- 최종 저장씬을 다시 로드하고 Play했을 때 Playing/고철0/판매액0/시작좌표/차량12대로 정상 실행했다. 최종 플레이 중지 후 `Assets/Scenes/WellC.unity`를 저장했다.
- 스크립트 컴파일/도메인 리로드 때 MCP 플러그인의 `[WebSocket] Unexpected receive error: WebSocket is not initialised` 경고가 발생했다. 게임 코드 오류가 아니며, 기록 확인 후 콘솔을 비웠다. 이후 저장씬 재로드→Play→중지/저장 검증에서 최종 오류/경고0을 확인했다.

대표 증거 이미지:

- `Assets/Agent/wellc-stage3-win.png`: 10,000,000원/목표완료.
- `Assets/Agent/wellc-stage3-gameover.png`: 게임오버/재시작 오버레이.
- `Assets/Agent/wellc-stage3-drop.png`: 실제 접촉 직후 드롭 상태.
- `Assets/Agent/wellc-stage3-recovery-landscape.png`: 가로 회수HUD.
- `Assets/Agent/wellc-stage3-recovery-portrait-1.png`: 실제720×1280 회수HUD, 버튼폭 수정 전.
- `Assets/Agent/wellc-stage3-portrait-fixed.png`, `wellc-stage3-landscape-fixed.png`: 수정 후 방향버튼/화면 배치.

## 미검증과 검증 한계

- 물리 키보드/마우스를 사람이 직접 조작하거나 모바일 실기기에서 터치한 검증은 하지 않았다. 키보드/마우스/터치는 실제 Input System 합성 장치 이벤트로 확인했다. QueueMove 검증과 장치 이벤트 검증을 위 표에서 구분했다.
- 전체 목표를 처음부터 끝까지 수동으로 운반하는 난이도/밸런스 검증, 모바일 빌드/설치/성능/OS 안전영역 검증은 범위에 포함하지 않았다.
- 정확한 시간 경계는 단위테스트가 담당한다. Unity 드롭·회수 화면 검증은 시간배율0으로 정지해 표현 연결과 입력을 확인했으며 실제 벽시계2초 측정으로 주장하지 않는다.
