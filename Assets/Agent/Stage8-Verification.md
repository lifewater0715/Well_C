# 단계 8: 분위기·애니메이션 독립 검증

2026-12-04. 별도 컨텍스트에서 Readme, 단계7 인계, 단계6 결과와 실제 구현 및 원본 commit `6640b81286df8b1fd2e5a745b48211c4a9323f83`을 읽었다. Unity MCP `http://127.0.0.1:8080/mcp`, `Well_C@9e856e9a5814417c`로 검증했다.

## 결과와 변경

요청 범위의 제품 결함을 발견하지 않았다. 제품 코드와 Core는 수정하지 않았다. `Tests/Visuals/WorkerAnimationTests.cs`에 독립 회귀 3개를 추가했다.

- idle/head·hit 변화와 복귀가 논리root 위치/scale/Cell을 바꾸지 않는지 확인.
- 이동 시 Cell/root 즉시 확정, 시각자식의 offset/hop/팔·다리 변화, 충분한 진행 후 offset/다리 복귀 확인.
- 연속이동 시 수평 시각위치 연속성, 경계거부 시 offset 불변, 착지와 hit/protection 중 ResetPosition의 pose 초기화 확인. 새 hop의 세로 궤적은 매 이동마다 시작한다.
- 최종 EditMode job `eae19c72b2e441b085919860927f95a8`: **22/22 통과, 실패0, 스킵0, 1.2266989초**. Core16 + 생성3 + 애니메이션3.
- 첫 job은 Editor 전환 상태로 실행 시작이 거부됐고, 다음 job은 새 파일의 asset import 전이라 기존19개만 통과했다. force/all refresh로 새 fixture를 import한 후 위22개를 확인했다. 제품 테스트 실패는 없었다.

## 정적·원본 대응

원본 `10-gfx.js` cwH/cwN과 roughness 식, `20-post.js` Bayer2/4/8을 실제 shader와 대조했다. 노이즈 hash/보간과 Bayer 식은 대응한다. 표면 linear56 양자화, URP 조명/Volume 대체와 새 worker 모션이라는 NOTICE의 구분은 실제 구현과 일치한다. 원본 LICENSE와 보존 LICENSE.txt 전문 동일, Resources/ThirdPartyNotices.txt에 전문 포함을 문자열로 확인했다.

`Assets/WellC` C#/shader에 `?` 없음. Core에 UnityEngine/UnityEditor/WellC.Unity 참조 없음, asmdef `noEngineReferences: true`. rig 생성/시각 애니메이션/논리격자/게임규칙 책임이 분리되어 있다. GameSession terminal early return에서 protection 해제도 확인했다.

## 저장씬·실행 연결

저장 `Assets/Scenes/WellC.unity` reload→Play에서 MeshFilter48 모두 persistent/누락0, material 누락·비영속0, rig visual/head/arm/leg 참조 누락0. VolumeProfile과 5개 component(Tonemapping/Bloom/ColorAdjustments/Vignette/FilmGrain) 모두 persistent/활성, camera postprocessing true. 활성 amber PointLight3, 실제 renderer `ForwardPlus`, `_CLUSTER_LIGHT_LOOP` true, shader compiler messages0.

TEMP JSON의 MCP 코드로 timeScale0에서 AdvancePose를 진행하고, 즉시 연속 경로검증에는 nextMove cooldown만 초기화했다. 물리입력/실제 쿨다운 타이밍 검증이라는 주장은 하지 않는다.

| 실제 연결 경로 | 관찰 |
| --- | --- |
| TryMove left→up | Cell(-1,1), logicalroot(-1,.65,1), visual offset(0,.17,-.66), 팔·다리 약33°, 수집6 |
| 충분한 pose 진행 | visual offset0, logicalroot/Cell 유지 |
| down→right 판매점 복귀 | 운반0, 판매600,000원 |
| GameSession.ReceiveHit, 보유9 | 시각 recoil z-.06/scale(1.10,.87,1.10), logicalroot scale1, drop1; 충분한 진행 후 offset0 |
| 연속5right→경계right | 거부True, 시각 offset 불변, 착지 후 offset0 |
| Won 상태 Update early return | protection false |
| Restart | Playing/Cell(0,0)/pose offset0·scale1·rotation0/운반0/판매0/drop0/활성FX0 |

## 화면과 최종 정리

기존 최종 game_view 캡처 `wellc-stage7-landscape-final.png`(731×411), `wellc-stage7-portrait-final.png`(720×1280)와 원본 media/screenshot.jpg를 view_image로 직접 비교했다. 청회색 그늘·거친 표면과 따뜻한 빛 웅덩이3곳/bloom이라는 분위기 대응이 보인다. 전체맵/HUD/방향버튼은 화면 안에 있고, 작은 가로화면의 개별 물체는 작다. 원본의 깊은 지형/숲/성/안개 렌더 전체를 복제한 결과는 아니다. 불필요한 재촬영은 하지 않았다.

임시 상태 제거를 위해 timeScale1→Stop→저장씬 reload→정상Play로 초기상태와 위 저장참조·shaderMessages0를 다시 확인했다. 최종 안정 Play 콘솔 error/warning0. 이후 Stop→reload→save, playing=false/timeScale1. GameView 설정은 변경하지 않았다. 이번 검증에서 제품 NullReference나 도메인리로드 플러그인 경고는 재현되지 않았다. 단계7의 실행중 코드컴파일 문제는 실행중 hot reload 지원 검증과 구분한다.

미검증: 모바일 실기기, 실제 player 빌드, 사람의 물리키보드·터치, 성능/장시간 수동플레이, 원본과 픽셀동일성. 규칙 세부 시간분기는 Core16/기존 단계 검증으로 확인하며 무관한 전체 입력검증은 반복하지 않았다.
