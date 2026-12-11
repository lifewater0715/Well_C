# 단계 2: Unity 플레이 연결 인계

## 결과와 실행

`Assets/Scenes/WellC.unity`를 열고 Play한다. 씬은 편집 모드에서도 타일/차량/고철/플레이어/카메라가 모두 보이도록 생성하여 저장했다. `ProjectSettings/EditorBuildSettings.asset`에 WellC를 유일한 활성 빌드 씬으로 등록했다. 원래 튜토리얼 소스/씬과 순수 C# 코어는 수정하지 않았다.

- WASD / 방향키: 한 칸 이동, 누르면 반복 이동한다.
- 화면 UP / LEFT / DOWN / RIGHT: 한 번 누를 때 한 칸 이동한다. 모바일용 화면 버튼이며 실제 모바일 기기 검증은 미실시다.
- 청록 큐브가 플레이어, 노랑은 고철, 빨강은 차량, 시작 위치의 초록 타일은 판매점이다.
- 노랑 칸으로 이동해 수집하고 시작점 `(0,0)`으로 돌아오면 자동 판매한다.
- 운반 고철과 누적 판매액은 별개다. 판매액 10,000,000원에 승리한다. 승패 후 이동을 차단하며 PLAY AGAIN 또는 RESTART로 다시 시작한다.
- 피격 시 코어가 피해/드롭/회수/무적/승패를 판정한다. 주황 드롭은 생성된 칸을 떠났다가 돌아와 회수한다. 생성한 이동 안에서 즉시 회수하지 않는다.

## 구현 파일과 책임

`Assets/WellC/Unity/WellC.Unity.asmdef`는 `WellC.Core`, `Unity.InputSystem`을 참조한다.

- `GridInput.cs`: Input System 키보드 입력과 화면 버튼의 이동 큐.
- `GridPlayer.cs`: 정수 칸 위치/경계와 큐브 표시, 무적/회수 중 크기 변화.
- `VehicleHazard.cs`: 차량 이동/화면 좌우 순환, 이동 구간과 플레이어 칸의 접촉 검사. Unity 물리 콜백 대신 위치 기반 검사로 통일했다.
- `ScrapPickupView.cs`: 일반 고철의 위치/수량/리스폰 표시 및 코어 수집 연결.
- `ScrapDropView.cs`: 코어 드롭 ID와 월드 칸 연결.
- `WorldBuilder.cs`: 색 큐브 레벨/카메라/URP Unlit 재질 구성, 드롭 생성, 화면 비율에 맞는 전체 레벨 카메라.
- `GameHud.cs`: 운반량/판매액/목표/회수 시간/결과 HUD, 화면 방향 버튼과 재시작. 글꼴 의존성을 피하기 위해 간결한 영문으로 표시했다.
- `GameSession.cs`: 코어 생성/프레임 Tick(한 곳)/입력/차량/수집/판매/드롭 수명 표시/재시작 연결.
- `Assets/WellC/Unity/Materials/*.mat`: 씬이 참조하는 색 재질 에셋.
- `Assets/WellC/Editor/WellCSceneSetup.cs` 및 Editor 전용 asmdef: `WellC/Create Game Scene` 메뉴로 같은 초기 레벨을 생성/저장한다. 기존 열린 씬을 빈 새 씬으로 교체하므로 일반 실행에는 저장된 씬을 사용하면 된다.

모든 게임 표현은 큐브다. 카메라는 65도 사선 orthographic이고 화면 상단 HUD와 하단 버튼을 피해 중앙에 전체 11×13 칸을 보여준다. 해상도 비율로 OnGUI 배율과 카메라 크기를 계산한다. 플레이 세션은 `Application.runInBackground = true`로 에디터가 MCP/셸 뒤에 있어도 시간이 진행되게 한다.

## 레벨 기본값

- x -5~5 / z 0~12, 시작/판매점 `(0,0)`.
- 차량 도로 z 3,4,6,7,9,10, 각 행 2대, 교대로 역방향. 속도 1.65~2.55칸/초. 이동 간격은 키 반복0.16초, 모든 이동 최소 간격0.14초다.
- 안전한 시작 고철: `(-1,1)`과 `(1,2)`에서 각각6개, 리스폰120초. 초반 피격 여유를 제공한다.
- 위험 도로 너머 안전 구역: z5의 두 곳 각각12개, z8의 두 곳 각각16개, z11~12의 세 곳 각각20개, 리스폰12초. 전체 첫 배치가 목표100개보다 충분히 많고 이후 재수집 가능하다.
- 코어 기본값 그대로: 고철당100,000원/피해3/드롭2초/부족1개당 회수2초/무적1초/목표10,000,000원.
- 게임오버/승리 시 차량·리스폰·코어 시간 진행을 멈춘다. 재시작은 모든 고철과 차량 초기 위치까지 되돌린다.

## MCP 검증과 단계 3 API

2026-12-04, 연결된 Well_C 에디터에 공용 Python MCP 클라이언트를 사용했다.

1. `refresh_unity` force/all/compile request로 컴파일했다. 최종 `read_console` error/warning 조회0건.
2. MCP `execute_code`로 `WellC.Editor.WellCSceneSetup.CreateGameScene()`을 호출하고 WellC 씬 생성/저장 확인.
3. `manage_editor play` 후 실제 상태 Playing / `(0,0)` / 고철0 / 판매액0 / 고철9곳 / 차량12대 확인.
4. 실제 사용자 동작 `TryMove(left) → up`으로 `(-1,1)`의 고철6개를 수집했다. `down → right`로 판매점 귀환 후 고철0/누적판매액600,000원을 확인했다. 호출 사이에 프레임이 진행돼야 한다.
5. `Restart()` 후 Playing / `(0,0)` / 고철0 / 판매액0 / 첫 차량x=-5 복원 확인. 다음 MCP 호출에서 첫 차량x=-1.30으로 이동하여 프레임 진행과 차량 이동을 확인했다.
6. 731×411 Game View 스크린샷 `Assets/Agent/wellc-stage2-1.png`를 직접 열어 상단 HUD, 전체 레벨, 하단 방향/재시작 버튼이 화면 내 표시됨을 확인했다. 다른 실제 화면 크기와 모바일 터치 실기기는 미검증이다.
7. 코드 `rg` 검사에서 Unity/Editor 구현 내 `?` 문자 없음. 코어는 변경하지 않았고 단계1 테스트 재실행/피격 모든 분기/승리 경계/PC 실제 키보드와 화면 버튼 이벤트 입력은 독립 단계3 검증 대상으로 남겼다.
8. 최종 `manage_editor stop` 성공 후 `manage_scene save`로 WellC 저장 완료. 에디터는 플레이 중지가 된 상태다.

검증 진입점:

```csharp
var session = UnityEngine.Object.FindFirstObjectByType<WellC.Unity.GameSession>();
session.TryMove(UnityEngine.Vector2Int.up);
session.Restart();
// session.Game: 공개 코어 인스턴스(읽기 전용 프로퍼티)
// session.World.Player.Cell: 현재 칸
// session.World.Pickups / Vehicles: 저장된 레벨 구성 읽기
```

MCP에서 입력 버튼 경로는 `session.GetComponent<WellC.Unity.GridInput>().QueueMove(direction)`로 큐에 넣은 뒤 프레임을 진행하면 실제 Update 이동 경로를 탄다. `TryMove`는 정상 상태와 이동 간격을 검사하며 같은 MCP execute 호출에서 여러 번 연속 호출하면 첫 이동 이후는 거부된다. 제품에 치트 UI/디버그 입력은 추가하지 않았다. 피격은 플레이어 칸과 차량의 위치로 자동 판정되며 별도의 공개 피격 우회 메서드는 없다.
