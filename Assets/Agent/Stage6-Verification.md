# 단계 6: 독립 검증

2026-12-04, 이전 대화를 전달받지 않은 별도 컨텍스트에서 Readme, ImplementationPlan, 단계3/4/5 결과와 실제 구현 및 원본 commit `6640b81286df8b1fd2e5a745b48211c4a9323f83`을 읽었다. Unity MCP `http://127.0.0.1:8080/mcp`, `Well_C@9e856e9a5814417c`를 실제 호출했다.

## 결과와 변경

요구 범위의 제품 결함은 발견하지 않았다. 제품 코드와 Core를 수정하지 않았다. `Tests/Visuals`에 Unity 표현 전용 asmdef와 생성 검증 3개를 추가했다. 기존 Core 테스트 어셈블리는 순수 C# 경계를 유지한다.

- 최종 EditMode MCP job `86ad8d1279004408a31ba48a8c5d4889`: **19 통과, 실패0, 스킵0, 1.3231685초**. 기존 Core16 + 생성3.
- 생성 검증: 동일 seed의 vertices/normals/colors/UV/indices 일치, 다른 seed의 색과 형상 차이; worker/truck/scrap/crate/barrel/도로·일반지면의 유한 bounds·UV, 유효 indices, 삼각형 면적과 flat normal; Merge의 위치/회전/scale·UV 보존·높이 AO 색곱.
- 최초 job `303ded35d2bd4708ba5297fc6d00e594`는 18/19였다. 새 테스트의 `Bounds.Contains`가 center/extents 재구성 시 경계 float 반올림을 허용하지 않아 실패했다. 검사만 `ClosestPoint` 거리 1e-5 미만으로 수정했으며 메시 코드는 변경하지 않았다.
- Core16은 판매누적/목표초과·운반량 분리, 피격 세 분기, 홀수 내림, 무적, 드롭 2초 경계/중복회수, 부족량 누적회수/정확한 실패마감, 종료차단/재시작을 다시 통과했다.
- `Assets/WellC`의 전체 C#/shader에 `?` 없음. Core에 UnityEngine/UnityEditor 참조 없음, Core asmdef `noEngineReferences: true` 확인. 기능별 생성/표현/카메라/효과 책임과 기존 코어 경계를 확인했다.

## 실제 원본 대응과 라이선스

원본 TEMP clone의 실제 함수와 이식 코드를 대조했다.

| 원본 | 검증한 이식 |
| --- | --- |
| `00-util.js makeRng/h2` | SeededRandom의 uint 덧셈·XOR·논리shift·32비트곱 혼합. Hash는 원본 정규화 전 uint를 지역seed로 반환하는 의도적 차이 |
| `10-gfx.js Soup.tri/add/merge/build` | 독립 triangle 정점/외적 flat normal/최대법선축 UV, 도형당 .93~1.07 밝기와 floor(rng*64)/16 UV offset, merge smooth 높이 AO·tint, Mesh 버퍼 출력. 일반 add 대신 Box/Cylinder에서 변환 구현 |
| `31-terrain.js buildBoard` | 홀짝 대각선 전환과 층형 측면 발상을 고정 평탄격자에 축소. 원본 높이장·하천 전체 이식 아님 |
| `32-props.js PROP.crate/barrel/fence` | crate .12/.47/1.04/.97, barrel .2/.232·.27·1.16/.86와 세 밴드, fence 간격/높이/lean 및 두 가로대 대응. fence 가로대는 연속 box로 단순화 |
| `40-fx.js fxSparks/updateFX` | azimuth/elevation, .25~.6 수명, gravity9/drag.6, exp 감쇠, remaining/life*2.5 fade 대응. pool/축소 fade/먼지는 월천 설계 |

셰이더는 원본 직접복제가 아닌 새 URP 설계다. 버텍스 컬러·flat normal·주광 그림자와 grain으로 분위기를 참고한다. 원본 Standard ShaderChunk, 11레이어 텍스처, DOF/Bayer 후처리는 가져오지 않았다. worker/truck/scrap 실루엣도 월천 설계다. NOTICE가 이 구분을 명시한다.

원본 LICENSE와 `ThirdParty/Cinderwatch/LICENSE.txt` 전문이 동일함을 문자열 비교했다. `Unity/Resources/ThirdPartyNotices.txt`에도 전문이 온전히 포함됨을 확인했다. 실제 포팅 파일의 출처/commit/copyright/MIT 경로와 NOTICE 대응 확인. 실제 player 빌드 산출물 검사는 수행하지 않았다.

## Unity MCP 실행 회귀

저장 `Assets/Scenes/WellC.unity` 재로드→Play에서 Playing/(0,0)/차량12/수집9 확인. MeshFilter37 모두 persistent, missing0, 잘못된 material0, shader compiler message0. FX spark 참조도 persistent. worker288/truck600 정점으로 새 합성 메시를 실제 Renderer가 사용하며 Primitive 색변경에 머무르지 않는다.

| 실제 플레이 경로 | 관찰 |
| --- | --- |
| TryMove left→up | (-1,1), 수집6, pickup renderer1 비활성, FX8 |
| down→right로 판매점 복귀 | 운반0/판매600,000원, FX20(정지해 남긴 수집8+판매12) |
| Restart 후 검증용 차량을 (0,1)에 정지, 보유9에서 up | 실제 차량접촉, 운반3/코어드롭1, 드롭 Renderer enabled 및 `WellC Scrap 303` 메시, 피격FX14 |
| Restart | 드롭0/FX0. 목표 구성 전 초기상태 복원 |
| 검증용100개 구성 후 판매점 밖→복귀 | 10,000,000원/Won. 다음 MCP 호출에서 쿨다운 경과 후 TryMove도 차단 |
| Won 후 Restart | Playing/(0,0)/고철0/판매0/FX0 |

소지량/정지차량/Time.timeScale0은 TEMP JSON의 MCP 실행 코드에서만 구성했다. 이번 입력 검증은 TryMove 경로이며 물리 장치 조작이라고 주장하지 않는다. GridInput 계약은 바뀌지 않아 단계3의 키보드/마우스/터치 합성 이벤트 검증을 불필요하게 반복하지 않았다. 회수·시간 세부 분기는 위 Core16과 단계3의 Unity 연결검증으로 확인했다.

## 화면과 최종 정리

- `wellc-stage5-landscape-final.png` 731×411 및 `wellc-stage5-portrait-final.png` 720×1280을 직접 열었다. pitch43/yaw-45에서 상판/두 측면과 층 두께, 전체 playable 영역, HUD/방향범례/버튼 전체가 보인다. 작은 가로화면의 개별 물체는 작다. offboard 차량 wrap은 화면이탈 허용 정책이다.
- 새 `wellc-stage6-drop.png`를 MCP game_view로 촬영하고 직접 열어 실제 접촉 상태의 고철3/드롭·차량·효과와 화면을 확인했다. 대표 가로·세로 화면은 위 단계5 final 이미지다.
- Play중지→저장씬 재로드로 임시 차량/플레이 상태 제거. 다시 Play에서 Playing/(0,0)/차량12/첫차량 row3/timeScale1/고철0/판매0 확인 후 중지하고 WellC 씬 저장했다. GameView 설정은 변경하지 않았다.
- 최종 read_console error/warning **0**, Play 종료. 이전 단계의 도메인리로드 MCP WebSocket 경고는 플러그인 경고로 기록되어 있으며 이번 최종 안정검증에서는 재발하지 않았다.

미검증: 사람의 물리 키보드/터치 조작, 모바일 실기기·빌드·성능·안전영역, 장시간 수동 목표달성 난이도, 그림자 품질 계측. 정확한 벽시계 FX/드롭 수명 측정은 수행하지 않았고 규칙 시간 경계는 단위테스트 결과다.
