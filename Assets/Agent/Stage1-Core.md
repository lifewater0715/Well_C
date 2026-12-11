# 단계 1: 순수 C# 코어 인계

## 구현 파일과 책임

- `Assets/WellC/Core/WellC.Core.asmdef`: `WellC.Core` 어셈블리, `noEngineReferences: true`.
- `GameRules.cs`: 불변 설정, 인자 검증.
- `ScrapWallet.cs`: 운반 중 고철과 누적 판매액. 외부에는 읽기 전용 상태 제공.
- `RecoveryWindow.cs`: 부족량 회수 누적 및 제한시간.
- `ScrapDrops.cs`: 드롭별 ID, 수량, 남은 수명. `Active`는 읽기 전용 목록.
- `HitResult.cs`: 게임 상태, 피격 결과와 드롭 생성 정보.
- `ScrapGame.cs`: 규칙을 조합하는 진입점.
- `Assets/WellC/Tests/EditMode/ScrapGameTests.cs` 및 테스트 asmdef: NUnit 경계 검증.

코어는 UnityEngine/UnityEditor 참조 없이 System만 사용한다. 원래 튜토리얼과 Unity 표현/씬은 수정하지 않았다. 삼항 연산자를 사용하지 않았다.

## 공개 API와 단계 2 연결

네임스페이스는 `WellC.Core`. Unity 전용 어셈블리에서 `WellC.Core`를 references에 추가한다.

```csharp
var game = new ScrapGame();
game.Tick(deltaSeconds);
game.CollectScrap(1);
HitResult hit = game.Hit();
long earned = game.SellScrap();
game.Restart();
```

- `ScrapGame(GameRules rules = null)`: 설정 생략 시 기본값 사용.
- `CollectScrap(int amount) -> bool`: 일반 월드 고철 수집. 양수만 허용. 플레이 중 수집 수락 시 true, 승패 확정 후 false.
- `Hit()`, `Hit(int damage) -> HitResult`: 기본 피해 또는 명시적 양수 피해. `Outcome`은 Ignored / GameOver / ScrapLost / RecoveryStarted. `SpentScrap`, `DroppedScrap`, `DropId` 제공. `DropId == 0`은 생성된 드롭 없음.
- `CollectDrop(int id) -> bool`: 활성 드롭 묶음을 한 번에 회수. 만료/이미 회수/존재하지 않는 ID는 false. 일반 월드 고철에는 이 API를 사용하지 않는다.
- `SellScrap() -> long`: 운반 중 고철 전부 판매한 이번 수익. 회수 중/종료 후에는 0.
- `Tick(double elapsedSeconds)`: 초 단위 시간 전진. 매 프레임 한 곳에서 호출한다. 음수/NaN/무한은 예외. 0 허용.
- `Restart()`: 운반 고철/판매액/회수/드롭/무적/승패 초기화. 같은 인스턴스를 유지한다. 드롭 ID는 계속 증가해 이전 오브젝트의 ID와 충돌하지 않는다.
- `Status`: Playing / Won / GameOver.
- `Wallet.CarriedScrap`, `Wallet.TotalRevenue`: HUD 수치.
- `Recovery.IsActive`, `RequiredScrap`, `CollectedScrap`, `SecondsRemaining`: 회수 HUD. 회수 성공 후 CollectedScrap은 필요량으로 남으며 IsActive는 false.
- `InvulnerabilitySecondsRemaining`: 무적 표시.
- `Drops.Active`: 각 `ScrapDrop.Id`, `Amount`, `SecondsRemaining`을 조회한다.

이벤트 대신 호출 반환값과 읽기 전용 상태를 사용한다. Unity는 피격 당시 위치에 `DroppedScrap`만큼을 담은 드롭 큐브 하나를 `DropId`와 연결해 생성하면 된다. 수명은 코어가 관리하므로 `Drops.Active`에 없는 ID의 표현을 제거한다. 회수 성공 여부도 목록/Recovery 상태로 판정한다. Unity Update에서 Tick을 먼저 호출하면 정확한 만료 시각에 도착한 수집은 만료 처리된다. 같은 프레임 호출 순서는 Unity 어댑터에서 일관되게 유지한다.

## 기본값과 모호성 결정

| 설정 | 기본값 |
| --- | --- |
| TargetRevenue | 누적 판매액 10,000,000원 |
| ScrapSalePrice | 고철 1개당 100,000원 |
| DefaultDamage | 3개 |
| RecoverySecondsPerMissingScrap | 부족 고철 1개당 2초 |
| DropLifetimeSeconds | 2초 |
| InvulnerabilitySeconds | 1초 |

- 시작 고철/판매액은 0. 시작 직후 고철 없이 피격하면 게임오버이므로 단계 2는 안전한 시작 구역에서 수집할 수 있게 배치한다.
- 보유량 >= 피해량: 피해량을 빼고 남은 수량의 절반을 정수 내림해 드롭한다. 예: 8개 보유, 피해 3이면 2개 드롭, 3개 유지. 피해량과 정확히 같으면 0개로 생존하며 무적 이후 다음 피격 때 게임오버.
- 보유량이 0보다 크고 피해량 미만이면 전량 소모하고 `부족량 = 피해량 - 보유량`만큼 회수해야 한다. 제한시간은 부족량 × 초 설정. 회수 중에는 누적 고철이 지갑에 들어가지 않으며 판매/추가 피격을 무시한다.
- 누적 회수가 부족량에 도달하면 성공한 수집 묶음의 초과분까지 전부 소모하여 0개로 계속한다. 성공 직후 1초 무적을 부여한다. 이후 수집부터 지갑에 쌓인다.
- 회수 제한시간이 정확히 0에 도달하면 게임오버. 드롭 수명도 정확히 0이면 제거한다.
- 피격 후 무적 중에는 피격만 무시하며 수집/판매는 허용한다.
- 누적 판매액이 목표 이상이면 Won. 운반 중 고철은 목표 판정에 포함하지 않는다. 승패 이후 수집/판매/피격/시간 전진은 상태를 바꾸지 않는다. 재시작만 가능하다.
- 수량/금액은 정수, 시간은 double. 잘못된 설정은 생성 시 예외, 고철 합산 정수 오버플로는 변경 없이 예외.
- 위치/이동/위험 충돌 여부는 Unity 책임. 코어는 스레드 동기화를 제공하지 않으며 Unity 메인 스레드에서 사용한다.

## 실제 검증

2026-12-04, `http://127.0.0.1:8080/mcp`로 연결한 Well_C Unity Editor에서 수행했다.

1. `refresh_unity` force/all/compile request로 Unity 컴파일 요청.
2. `run_tests`: EditMode, assembly_names `["WellC.Core.EditModeTests"]`.
3. `get_test_job`: job `6020cda51da14eedaeee15d3bf8226c5`, succeeded, **16개 통과 / 실패 0 / 스킵 0**, 실행 시간 0.7637167초.
4. 경계 검증: 보유량 0 피격, 피해량 일치, 홀수 내림 드롭, 드롭 중복 회수 방지/정확한 2초 만료, 회수 누적/초과 소비/정확한 마감 실패, 무적, 판매액 누적/목표 초과, 종료 후 입력 차단, 재시작 및 드롭 ID 보존, 설정 변경, 잘못된 인자와 합산 오버플로.
5. `read_console` error 조회 0건. 소스 `rg` 검사에서 `?`, UnityEngine, UnityEditor 문자열 없음(매치 없음에 따른 종료 코드 1). EditMode 테스트 실제 성공으로 코어와 테스트 컴파일도 확인.

단계 1에서는 Unity 플레이/모바일 입력/씬 검증을 수행하지 않았다. 단계 2 범위다.
