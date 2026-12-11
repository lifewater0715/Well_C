# 단계 5: 3D 쿼터뷰 · Cinderwatch 생성 포팅

2026-12-04, 단계 4 분석과 실제 원본/기존 소스를 읽은 별도 컨텍스트에서 구현했다. 순수 Core 및 테스트 소스와 원래 튜토리얼은 변경하지 않았다. 외부 패키지를 설치하지 않았고 삼항식을 추가하지 않았다.

## 실제 포팅과 새 설계

원본 https://github.com/kevintngo/cinderwatch 의 commit `6640b81286df8b1fd2e5a745b48211c4a9323f83`을 사용했다. 단순 Primitive 색 교체가 아닌 생성 메시를 모든 타일/작업자/차량/고철/드롭/장식에 사용한다.

- `Unity/Visuals/SeededRandom.cs`: 원본 `src/00-util.js` makeRng/h2의 unchecked uint 연산. 전역 Unity Random과 분리.
- `ProceduralMeshBuilder.cs`: 원본 `src/10-gfx.js` Soup의 독립 삼각형 정점, cross flat normal, 최대 법선축 UV, 도형당 seeded .93~1.07 색 jitter / UV offset, box/cylinder 및 merge 높이 AO를 C# Mesh 버퍼로 포팅했다. Unity용 삼각형 winding/8각 원통을 직접 생성하며 uv1에 surface 채널을 보존한다. 미사용 smooth/deform/sway는 구현하지 않았다.
- `TerrainMeshFactory.cs`: 원본 buildBoard의 홀짝 대각선 전환과 층형 측면 발상을 고정 논리격자에 축소했다. 행당 병합 메시, 상판 y=.09, 세 층의 측면과 미세 색차. 이동영역/차선/수집 배치는 기존 그대로다.
- `PropMeshFactory.cs`: 원본 PROP.crate .12/.47/1.04/.97 비율, barrel 두 tapered 원통(.2/.232 radius, .27 height, 1.16/.86 topRatio)과 .06/.27/.48 밴드, fence 기둥간격/높이 .72~.95/lean와 .36/.68 가로대를 적용했다. 울타리 가로대는 누락 없는 box로 단순화했다. cyan 작업자(머리/모자/몸통/가방/팔/발), truck(차체/적재함/cab/window/8각바퀴/등), 금속스크랩 조합은 **월천용 새 디자인**이다.
- `Shaders/VertexSurface.shader`, `VisualEnvironment.cs`: **새 URP 셰이더/조명 설계**. 버텍스 컬러, 실제 면노멀과 main light/shadow, 차가운 ambient, 따뜻한 directional light, 작은 procedural UV grain을 사용한다. ShadowCaster pass 포함. 원본은 Standard+procedural detail이며 이 셰이더를 원본 toon shader 포팅으로 주장하지 않는다. 원본 11개 텍스처/DOF/야간 후처리/Bayer 최종 양자화는 가져오지 않았다.
- `GameFeedback.cs`: 원본 fxSparks/updateFX의 azimuth/elevation, 수명 .25~.6, gravity9/drag.6, exp(-drag*dt), remaining/life*2.5 fade를 포팅했다. Unity mesh pool/먼지/이벤트 연결은 새 설계. 수집8/판매12/피격14 fleck(피격 일부 dust), 재시작 clear, spawn 즉시 크기 적용. fade는 불투명 조각의 축소로 표현한다.

`ThirdParty/Cinderwatch/LICENSE.txt`는 MIT 전문, `NOTICE.md`는 함수/파일 대응이다. 포팅 파일에 출처/commit/copyright 주석을 남겼다. `Unity/Resources/ThirdPartyNotices.txt`에도 전문을 넣어 player에 포함한다. 배포시 함께 제공해야 하는 notice와 원본 라이브러리 제외를 명시했다.

## 책임 · 기존 동작 유지

WorldBuilder는 논리 배치와 factory 호출만 담당한다. 메시/prop/terrain, 재질·조명, 카메라 프레이밍, 효과를 분리했다. GameSession에 수집/판매/피격 성공 시 표시 효과 호출만 연결했다. Game.Tick 1회/frame, 피격 먼저 검사, 기존드롭만 회수, 수집 respawn, 차량속도/충돌, 판매경제 규칙은 유지했다. ScrapPickupView root 단일 MeshRenderer 제어를 유지하고 드롭도 같은 저장 scrap mesh를 쓴다. GridPlayer protection scale은 새 외형의 baseline Vector3.one으로 수정해 이중축소를 방지했다.

`QuarterViewCamera.cs`: pitch43/yaw-45의 직교 쿼터뷰. x±5.7, y-.7..1.5, z-1.4..13.2의 모서리를 카메라 right/up에 투영해 aspect마다 프레이밍한다. 실제 장식 최고높이는 범위 안에 있다. 기존 viewport rect(0,.24,1,.53)/HUD 영역을 유지한다. 모든 이동셀과 장식이 보이고, **논리영역 밖 wrap 중인 차량 끝부분은 화면 밖일 수 있다**.

45도 대각투영에서 두 격자축은 화면상 대각선이다. 키/화면버튼/QueueMove/TryMove의 기존 논리축 계약을 유지하고 HUD에 `W/UP = upper-right (+Z) | D/RIGHT = lower-right (+X)` 범례를 표시했다. 반대키는 반대 대각선이다. 새 카메라 회전 UI/입력맵은 추가하지 않았다. `GridInput` InputSystem Only의 mouse/touch 누름→뗌 처리 및 HudLayout 공유/표시전용 GameHud를 그대로 유지했다. 최초 버튼에 축접미사를 붙인 버전은 좁은 가로화면에서 잘려 원래 UP/LEFT/DOWN/RIGHT 텍스트로 복원했다.

Editor `WellCSceneSetup.CreateGameScene()` / 메뉴 `WellC/Create Game Scene`이 WellC 씬을 재생성한다. 모든 생성 mesh/material을 `Assets/WellC/Unity/Generated`에 저장하고 효과용 serialized mesh도 저장한다. 재생성시 동일 이름의 해당 생성자산만 대체한다. `Assets/Scenes/WellC.unity`를 저장했다.

## 실제 Unity MCP 검증

`http://127.0.0.1:8080/mcp`, `Well_C@9e856e9a5814417c`에 TEMP python MCP client로 요청했다. JSON 파일 파라미터, refresh_unity / execute_code / manage_editor / manage_camera / read_console 사용.

- refresh/compile 성공. 생성씬 저장→재로드→Play에서 **MeshFilter37개 모두 persistent / missing0**, 플레이어 shader `WellC/Vertex Surface` 확인. FX spark asset도 persistent True. 씬 재생성 2회 및 재로드 확인.
- 새 씬 Play: Playing, cell(0,0), 고철0/판매0, 차량12/수집9.
- TryMove left→up: (-1,1) 고철6, 수집 renderer 비활성, activeFX8.
- down→right로 시작셀 판매: 운반0, 판매600000원, 판매효과12 추가. Time.timeScale0으로 수집효과8을 남겨 총20개 확인했다.
- Restart 후 임시 정지차량을 (0,1)에 구성하고 보유9에서 실제 TryMove up 충돌: 보유3, 드롭1, 피격효과14, 드롭 mesh `WellC Scrap 303`. 생성이동 즉시 드롭을 회수하지 않았다.
- Restart의 activeFX0, 다시 burst 후 timeScale1로 수명 경과시 activeFX0 확인. 정확한 벽시계 수명 측정은 아니다.
- 최종 임시차량/상태는 Play중지→저장씬 재로드로 제거했다. 재로드→Play에서 초기상태/차량12 재확인, GameView 선택1(16:9) 복원, 최종 Play중지와 씬저장 완료.
- 도메인리로드 때 MCP 플러그인 WebSocket 초기화 경고가 있었다. 한 차례 에디터 재로드 요청이 Play 상태에서 거부되어 stop 후 정상 재시도했다. 제품 오류가 아니며 최종 콘솔 확인은 error/warning0이다.
- `rg`로 변경 Unity/Editor 소스의 `?` 매치 없음. Core는 변경하지 않았다. 전체 코어 테스트/seed 재현성 및 상세 회귀는 독립 단계6에서 수행한다.

## 직접 확인한 화면과 제한

MCP manage_camera game_view 캡처를 저장하고 view_image로 두 화면 모두 직접 열었다.

- `Assets/Agent/wellc-stage5-landscape-final.png`: 731x411. 두 옆면/상판, 층형 두께, 차량방향과 고철·작업자, 전체 이동영역, 버튼 글자/범례 확인.
- `Assets/Agent/wellc-stage5-portrait-final.png`: 720x1280. 상자/통/울타리와 worker/truck/scrap 형태 및 조명 차이 확인. HUD/범례/버튼이 맵에 겹치지 않는다.
- `wellc-stage5-collect-feedback.png`: 정지한 수집 위치/효과 증거. 최종 대표화면은 위 final 두 파일이다.

작은 가로화면은 전체맵과 HUD를 동시에 보여 개별 물체가 작다. DOF를 생략해 흐림은 없다. 그림자 pass/광원을 구현했으나 접촉 그림자 품질과 모바일 성능을 계측하지 않았다. 물리 키보드/실기기 터치를 사람이 직접 조작한 검증, 모바일 빌드/성능, 긴 목표달성 플레이는 이번 단계에서 하지 않았다. 단계6은 소스/라이선스/seed/기존코어16개 테스트/입력·피격 세분기·승패/스크린샷을 독립 검증한다.
