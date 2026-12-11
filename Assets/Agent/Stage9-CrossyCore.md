# 단계 9: 길건너 보완 순수 C# 규칙

2026-12-04. 별도 컨텍스트에서 Readme/ImplementationPlan/단계1·7·8 인계와 실제 Core, GameSession, GridPlayer, VehicleHazard, WorldBuilder를 읽고 구현했다. Unity 표현/씬은 다음 단계에서 연결한다. 기존 고철 경제, 유한맵, 안전한 초반 수집, 판매점 왕복을 유지한다.

## 책임과 기본값

- `LevelDefinition`: 불변 11열(x=-5..5) × 13행(row=0..12). Grass=0,1,2,5,8,11,12 / Road=3,4,10 / River=6,7 / Railroad=9. `KindAt(row)`, `CanOccupy(double x,row)`, 읽기전용 `Obstacles`를 제공한다. 장애물은 (-4,1),(4,2),(-5,5),(5,5),(-4,8),(4,8),(-5,11),(5,12) 8개다. x=0 통로, 판매점(0,0), 기존 고철 9곳을 가리지 않는다. `CanOccupy`는 강의 로그 유무가 아닌 경계/장애물만 판정한다.
- `LaneSimulation`: 읽기전용 `Objects`의 Row/Kind/StartX/Speed/Length/X/PreviousX를 Unity가 그린다. 자동차길이1.4/트럭2.4, row3 속도+1.8/row4 -2.1/row10 +2.5, 각2대. 로그는 row6 속도+.8/row7 -.65, 길이3.6, 시작x=-6,0,6 각3개다. 주기경계는 -9..9. 로그 접촉은 플레이어 중심이 로그 끝에서 .18 이상 안쪽인 경우다.
- 열차는 row9/길이8/속도16, 7초 주기로 Warning .9초 → Passing 1.5초 → Rest 4.6초. 최초 시점부터 경고한다. Passing에서 중심x=-12부터 이동하며 나머지 단계에는 표시하지 않는다. `RailPhase`로 경고등/차단선, Objects의 Train.X로 실제 열차를 표현한다.
- `HazardDamage(x,row,bool swept=false)`는 도로3/열차12/그외0 반환. 즉시이동에는 false, 해당 프레임 진행 후에는 true를 사용한다. swept는 실제 이동구간만 판정하며 wrap을 가로지르는 가짜 중앙충돌을 만들지 않는다. 긴 프레임의 열차통과도 놓치지 않는다. 충돌반경은 물체길이/2 + 플레이어 .22다. 무적/회수 여부는 기존 `ScrapGame.Hit(damage)`가 결정한다.
- `BoardPlayer`: `X`는 연속 double, `Row`는 정수. `CellX`는 AwayFromZero 반올림의 표시/기존Cell 호환값이다. `Move(dx,dRow,lanes)`는 1칸 상하좌우만 허용하고 경계/장애물을 거절한다. 강에서는 연속X를 유지하며 Grass/Road/Railroad로 나올 때 격자X로 반올림한다. 강 진입/옆이동 후 로그가 없으면 이동은 성공하지만 `IsFallen=true`. 이후 이동은 Reset까지 거절된다. 좌우 중심 경계 -5,5는 포함하며 초과하면 탈락한다.
- `Advance(lanes,seconds)`가 유일한 프레임 진입점이다. 기존 로그를 먼저 찾고 lane들을 한 번 진행한 뒤 해당 로그의 speed×seconds만큼 플레이어를 운반한다. wrap 후 좌표차를 운반량으로 사용하지 않는다. 뷰/접촉조회는 운반하지 않는다. 물체가 한 프레임에 wrap해도 플레이어가 순간이동하지 않고 보드밖이면 탈락한다. `LaneSimulation.Advance`는 internal이므로 Unity가 별도로 중복진행할 수 없다. 플레이어가 육지에 있어도 이 API를 호출해야 차/로그/열차가 움직인다.
- `FurthestRow`는 이번 실행에서 도달한 최대행이며 뒤로가거나 재방문해도 중복가산하지 않는다. `BoardPlayer.Reset()`은 X/Row/FurthestRow/IsFallen을 초기화한다. `LaneSimulation.Reset()`도 함께 호출한다.
- `ScrapGame.FailRun()` 추가: Playing만 GameOver로 전환한다. 물 추락은 고철/무적/회수에 관계없이 이 API로 종료한다. Won/GameOver는 변경하지 않고 지갑/드롭을 소비하거나 새로 만들지 않는다. 기존 Hit/Collect/Recover/Sell/Restart 규칙은 그대로다. 열차는 FailRun 대신 Hit(12)를 사용한다.

## 다음 Unity 단계 연결 계약

GameSession에 실행당 `LevelDefinition`, `LaneSimulation` 하나씩을 만들고 GridPlayer가 같은 lanes를 사용한다. GridPlayer는 기본 BoardPlayer/기본 LaneSimulation을 필드에 생성해 기존 standalone 애니메이션 테스트의 Move/ResetPosition이 Configure 없이도 동작하게 한다. 실제 세션에서는 `Configure(level,lanes)` 같은 명시적 주입으로 공유 인스턴스를 연결한다. Cell은 `Vector2Int(board.CellX,board.Row)` 읽기뷰를 유지하고 별도 LogicalX/Board 공개속성으로 실제 위치를 조회한다.

권장 프레임 순서:

1. `Game.Tick(dt)`와 만료드롭 동기화. terminal이면 표시/입력만 종료하고 simulation을 전진하지 않는다.
2. cooldown/입력은 Unity 담당. 허용된 방향이 있으면 `BoardPlayer.Move` 한 번 호출. 성공한 경우 root를 (X,.65,Row)로 즉시 동기화하고 기존 WorkerAnimation.Step을 호출한다.
3. `board.IsFallen`이면 즉시 Game.FailRun. 아니면 `board.Advance(lanes,dt)`를 정확히 한 번 호출한다. 로그 carry 후에도 root를 논리X에 동기화하고 `IsFallen`을 다시 검사한다. carry 자체에 Step/hop을 재시작하지 않는다. 화면방향 입력, 카메라는 이 실제X를 사용한다.
4. 살아있으면 `damage=lanes.HazardDamage(board.X,board.Row,true)`; 양수면 기존 ReceiveHit를 damage 매개변수로 바꿔 `Game.Hit(damage)`/ShowHit/drop/feedback을 그대로 연결한다. 차량뷰 Advance/Touches의 독립 이동·충돌은 제거한다. 입력에 의한 즉시 충돌검사가 별도로 필요하면 swept=false를 사용한다.
5. 위험 판정 후 기존 pickup/기존드롭 회수/판매를 처리한다. 같은 피격에서 새로 생성된 드롭을 즉시 회수하지 않는 기존 existingDrops 계약을 지킨다. 강에서는 CellX가 실제X가 아니므로 격자 수집/판매를 실행하지 않는다. 기존 pickup은 모두 Grass다.
6. `Objects`와 `RailPhase`를 읽어 뷰를 동기화한다. Reset은 Game.Restart + board.Reset + lanes.Reset + 기존pickup/입력/FX reset을 함께 한다.

`WorldBuilder`는 기존 6개 도로 대신 LevelDefinition.KindAt로 지면, Obstacles로 나무/바위, Objects로 차량변주/로그/열차를 생성한다. Physics 충돌/Unity 랜덤으로 규칙을 중복시키지 않는다. 기존 pickup좌표/판매점과 code-generated 메시 저장 구조는 유지한다. WorkerAnimation은 child만 움직이고 root는 항상 보드 논리좌표를 따른다. 이 단계는 화면/캐릭터 크기, 근접추적카메라, 간결HUD, tap/swipe 입력을 구현하지 않았다.

## 검증

Unity MCP `http://127.0.0.1:8080/mcp`, instance `Well_C@9e856e9a5814417c`. Editor Stop 확인 후 force/all refresh 및 compile request를 실행했다. 신규 `CrossingTests`는 장애물/경계/잘못된 이동, 기존 고철/왕복 보호, 연속X 운반/조회 무중복/육지 snap, 로그 누락/이탈, wrap와 양쪽 강끝, 교통 sweep, 열차 경고/통과/휴지/재시작/긴 프레임, FailRun terminal/경제 보존, 잘못된 시간입력을 확인한다. Core asmdef의 noEngineReferences=true 유지, Core에 UnityEngine/UnityEditor/삼항연산자 없음. 기존 Visuals/애니메이션 테스트 소스는 변경하지 않았다.

첫 전체 EditMode job `3f520c89816f4a549e03c9656304daa6`: 기존22+신규9 **31/31 통과**, 실패0/스킵0. 양쪽 강끝 경계를 추가한 최종 job `505f23b495684300b402d04330d56469`: **32/32 통과**, 실패0/스킵0, 1.4446867초. 기존 Core16+Visuals6+신규Crossing10이다.

최종 Editor는 playing=false/compiling=false/testsRunning=false/ready=true다. 콘솔 error/warning 합산 조회에는 MCP 플러그인의 `[WebSocket] Unexpected receive error: WebSocket is not initialised` 1건이 있었으며 제품코드 오류는 없었다. 이후 MCP 결과조회와 상태조회는 정상 동작했다. Play/씬 재생성/새규칙의 Unity 표현 검증은 이 단계에서 수행하지 않았다.
