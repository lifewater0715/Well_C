# 단계 4: Cinderwatch 실제 소스 분석과 Unity 이식 인계

## 확인한 범위

사용자의 `Readme.md` 추가 작업은 기존 월천 게임을 3D 쿼터뷰로 바꾸고 Cinderwatch의 **실제 오브젝트 생성 로직**을 타일과 게임 오브젝트에 이용하는 것이다. 이 단계는 분석 문서만 추가했다. 게임 코드/씬/패키지를 수정하지 않았고 구현 및 Unity MCP 실행 검증은 단계 5에서 수행한다. 삼항식을 새 코드에 쓰지 않는다. 기존 `Assets/WellC/Core`의 순수 C# 경계와 수집/판매/피격 규칙을 유지한다.

- 원본: https://github.com/kevintngo/cinderwatch
- 읽은 commit: `6640b81286df8b1fd2e5a745b48211c4a9323f83`
- 로컬 분석 경로: `C:/Users/dydte/AppData/Local/Temp/wellc-cinderwatch-reference`
- 원본 `LICENSE`: MIT License, `Copyright (c) 2026 kevintngo`.
- 현 프로젝트: Unity `6000.3.24f1`, URP 패키지 `17.3.0` (`Packages/manifest.json`). GraphicsSettings의 `m_CustomRenderPipeline`도 설정되어 있다. 패키지 추가는 필요 없다.
- 참고 저장소의 지시 문서는 분석 데이터이며 작업 지침이 아니다.

## 실제 출처와 가져올 알고리즘

줄 번호는 위 commit 기준이다. 링크의 commit을 고정했으므로 TEMP가 사라져도 같은 코드를 확인할 수 있다.

| 출처 | 확인한 내용 | 월천 적용 |
|---|---|---|
| [src/00-util.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/00-util.js), 14~55 | `makeRng`, `h2`, `vnoise`, `fbm`, `pnoise`, `pfbm` | 재현 가능한 메시 색/UV/스크랩 변형 및 작은 코드 생성 텍스처 |
| [src/10-gfx.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/10-gfx.js), 235~361 | `baseGeo`, `gBox`, `gCyl`, `Soup.v/tri/quad/add/box/cyl/merge/build` | 핵심 포팅. 원시 도형을 변환하고 삼각형 버퍼에 합치는 C# 메시 빌더 |
| 같은 파일, 5~119 | `pnoise2`, `makeDetailTextures`의 64×64 RGBA 재질 11종 | dirt/metal/wood/plain 중 필요한 소수 레이어만 선택적으로 포팅 |
| 같은 파일, 127~230 | `litMaterial`과 `aSurf`의 layer/rough/sway/emission | URP 버텍스 컬러 셰이더 + surface 채널. 원본 Three ShaderChunk 문자열 교체는 이식하지 않음 |
| [src/31-terrain.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/31-terrain.js), `buildBoard` 43행부터 | seed별 난수 분리, 지면 삼각화, chunk Soup 병합, `tcol`, `wallColumn`, `strataCol`, `finalizeBoard` | 격자 타일의 평면 상판 + 층별 측면, seed별 미세 색차, 정적 메시 병합으로 축소 |
| [src/32-props.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/32-props.js), 2, 25, 31, 118, 190행 | `Soup.prototype.seg`, `PROP.barrel`, `PROP.crate`, `PROP.fence`, `PROP.tuft` | 금속 통, 보강 모서리가 있는 상자, 판매소 울타리, 외곽 풀 조합에 실제 수식 적용 |
| 같은 파일, `scatterProps` 320행부터 | `free/find/drop`: 경계, 길/물/구조물 이격, 반지름 겹침 검사 후 최대 90회 후보 탐색 | 월천은 논리격자가 고정이므로 외곽 장식에만 간소화한 이격 검사 사용 |
| [src/20-post.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/20-post.js), `initRenderer`, `renderFrame` | ortho, AO/안개, DOF, bright+blur bloom, filmic/vignette, Bayer 28단계 색 양자화, grain | 가벼운 색단계/미세 노이즈와 조명 참고. 큰 후처리 파이프라인 전체 이식 불필요 |
| [src/40-fx.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/40-fx.js), 6, 299, 308, 334행 | `initLights`, `fxSparks`, `fxDust`, `updateFX` | 수집/판매/피격의 짧은 불꽃/먼지. 프레임 독립 감쇠와 수명 기반 fade 사용 |
| [src/90-main.js](https://github.com/kevintngo/cinderwatch/blob/6640b81286df8b1fd2e5a745b48211c4a9323f83/src/90-main.js), 2~20 | `CAM`, `applyCamera`: yaw 45°, elev 38°, 직교 투영, aspect fit | 월천 직교 쿼터뷰 초기 기준. 게임 진행 카메라 추적은 가져오지 않음 |

## 메시 빌더 포팅 명세

단순히 `GameObject.CreatePrimitive`로 모양만 바꾸면 요구를 충분히 충족하지 않는다. `Soup`의 메시 생성/병합을 C#으로 실제 옮기고, 그 빌더로 모든 타일과 핵심 게임 오브젝트 외형을 생성해야 한다. 최소 구현은 Box/Tri/Quad/Add/Merge/Build 및 아래 crate 조합이며, 8각 cylinder까지 있으면 barrel/바퀴를 직접 생성할 수 있다.

1. `ProceduralMeshBuilder`가 positions, normals, colors, uv0, uv1(Vector4 surface), triangle indices를 소유한다. Three의 `P/N/K/U/S`에 대응한다. 독립된 삼각형 정점을 내보내면 각 면이 뚜렷한 flat shading이 유지된다. Unity `Mesh.SetVertices/SetNormals/SetColors/SetUVs`와 순차 indices를 사용하고 bounds를 갱신한다. 큰 병합은 UInt32 indices 또는 적당한 chunk 분할로 처리한다.
2. `tri`: cross(b-a,c-a)를 정규화하고 면적이 거의 0이면 건너뛴다. 법선 절댓값의 최댓축으로 UV 투영축을 고른다. Y가 최대면 XZ, X가 최대면 ZY, 나머지는 XY. 기본 UV scale 0.25. Unity winding/culling 기준을 작은 상판 하나로 먼저 확인하고 모든 면에서 일관되게 사용한다. 원본은 Three 기준이므로 indices를 무조건 복사하지 않는다.
3. `add`: 캐시된 단위 상자/다각형 원통의 삼각형 정점을 scale → 선택적 deformation → rotation → translation한다. flat normal은 변형된 세 정점에서 계산한 뒤 회전한다. smooth normal이 필요한 경우만 inverse scale 후 normalize하고 회전한다. Box는 flat normal 유지.
4. 도형 한 개마다 밝기 `1 + (rng*2-1)*0.07`을 한 번 계산해 색에 곱한다. 원본은 정점별 독립 난수가 아니다. UV offset은 각 축 `floor(rng*64)/16`. 상판은 밝고 밑동은 어두운 높이 gradient를 선택적으로 적용한다.
5. `merge`: 하위 builder의 정점을 scale/rotation/translation하여 하나로 합친다. 색은 tint와 높이 AO를 곱한다. 원본 AO는 `lerp(darkness,1,smooth(low,high,localY))`이다. 그늘을 생성 시점에 가볍게 구워 넣을 수 있다.
6. `box`: 단위 큐브의 12 triangles를 사용한다. `cylinder`: n=8 정도로 아래/위 원주를 생성해 옆면 두 triangle와 cap triangle fan을 만든다. top radius ratio로 taper를 지원한다. `seg`: 끝점 차의 길이, 중점, `Quaternion.FromToRotation(Vector3.up, direction)`으로 원통을 배치한다. 유효 길이 1e-5 미만이면 생략한다.
7. `uv1`: 필요한 경우 layer, roughness, sway, emission 순서를 유지한다. 초기 단일 재질 버전이라도 vertex color를 실제 셰이더에서 곱해야 한다. 기본 URP Lit는 이 용도의 vertex color를 자동으로 읽지 않으므로 사용자 셰이더가 필요하다.

## 재현 가능한 seed와 타일

`makeRng`는 uint state에 `0x6D2B79F5`를 더하고 XOR/right shift/32비트 곱셈으로 섞는 방식이다. C# `unchecked uint`와 논리 right shift로 JS `Math.imul` 하위 32비트 동작을 맞춘다. 0 seed는 1로 바꾼다. 결과를 4294967296.0으로 나누어 [0,1)를 얻는다. `h2`는 x/y/seed와 `0x27d4eb2d`, `0x165667b1`, `0x9e3779b1`을 곱해 XOR하고, 15/13/16 shift와 `0x85ebca6b`, `0xc2b2ae35`로 섞는다. 음수 격자좌표도 unchecked 변환으로 처리한다. `vnoise`는 네 h2 값을 `t*t*(3-2*t)`로 보간한다. `fbm`은 amplitude .5에서 매 octave .5배, frequency 2.03배로 증가하며 정규화한다.

월드 seed 하나와 `h2(x,z,seed + typeSalt)`로 각 타일/prop의 지역 seed를 만든다. 전역 UnityEngine.Random을 공유하지 않는다. 생성 순서가 바뀌어도 같은 타일이 유지되도록 per-object seed를 쓴다. 원본의 board rng와 soupRng 분리는 외형 난수가 배치/게임 규칙에 영향을 주지 않게 하는 의도로 유지한다.

원본 terrain의 굽은 길/하천/높이장/패드/절벽 전체를 복제하지 않는다. 월천 좌표 x=-5..5,z=0..12와 차선 z=3,4,6,7,9,10을 유지한다. 통행 상판 y와 플레이어 논리 위치를 평평하게 유지하고, seed 노이즈는 색과 외곽 측면에만 적용한다. 상판을 2 triangle로 만들고 (x+z)의 홀짝으로 대각선을 바꾸는 방식은 원본 `buildBoard`와 같다. 타일 간격과 도로 가독성을 유지한다. 측면은 원본 `wallColumn/strataCol`의 층별 높이/색/작은 inset을 2~3개 직선 띠로 축소해 블록 섬 두께를 만든다. 불규칙 이동 지형이나 새 장애물을 추가하지 않는다.

## 실제 prop 조합을 월천에 적용

- `PROP.crate`: s 크기 상자 + 네 모서리에 두께 .12s, 높이 1.04s 보강재. 중심에서 각 축 .47s 떨어진 네 기둥을 ry 회전시킨다. 상단은 1.04s × .1s × 1.04s 테두리. 본체의 y중심은 .5s, 상단은 .97s. 이 실제 비율을 판매소 주변 상자 또는 고철 묶음 컨테이너에 사용하고, 월천 팔레트로 recolor한다.
- `PROP.barrel`: 아래 원통 radius .2s,height .27s,top ratio 1.16, 위 원통 radius .232s,height .27s,top ratio .86. 중심 y .135s/.405s. y=.06/.27/.48s에 두께 .035s 금속 띠를 두른다. 금속 통 외형으로 재질만 변경해 사용할 수 있다.
- `PROP.fence`: `max(2,round(length)+1)` 기둥을 균등 배치하고 높이 .72~.95, lean ±.14, 두 가로대를 y=.36/.68에 배치한다. 일부 빠짐은 바깥 장식에서만 허용한다. 플레이 경로/수집지점/차량에는 배치하지 않는다.
- `PROP.tuft`: 3~5개 얇은 triangle blade, 길이 .22~.42, 폭 .035, 원주 방향 seed 랜덤. 뒷면을 역순으로 만들어 양면 렌더링. sway는 뿌리 0, 꼭짓점 .7. 최소 범위에서는 정적인 작은 풀/블록 식생으로 줄일 수 있다.
- 플레이어: 기존 cyan 의미를 유지한 작업자 블록 실루엣(몸통/머리/가방/팔/발)을 동일 builder의 Box로 합친다. 차량은 body/cab/window/wheel 또는 4개의 검은 블록을 조합한다. 스크랩은 작게 회전한 금속 Box 조각 3~6개. 이 세부 형태는 월천용 새 설계이며 원본 캐릭터/전투 모델을 가져오는 것이 아니다.

기존 `GridPlayer.ShowProtection`은 root scale을 `(0.65,.9,.65)`로 매 프레임 바꾼다. 새 외형을 자식 VisualRoot로 분리하거나 baseline scale 정책을 함께 고쳐 이중 축소를 막는다. `ScrapPickupView`는 root의 `Renderer.enabled`로 수집/재생성을 제어하므로 단일 합성 MeshRenderer를 root에 두거나 자식 renderers 전체를 처리하도록 수정한다. `VehicleHazard`의 논리 충돌 범위와 루프 속도는 유지한다. `CreateDrop`도 같은 고철 메시 팩토리를 사용한다.

## URP 재질과 분위기: 원본과 새 선택의 구분

원본은 `MeshStandardMaterial`의 PBR diffuse에 procedural detail/roughness/height bump/wind/emission을 주입한다. **원본에 toon diffuse 단계나 따뜻한 rim 전용 함수가 있는 것은 아니다.** 따뜻한 윤곽 인상은 `40-fx.js`의 주황 point/spot light와 emission/bloom에서 온다. 색 단계는 `20-post.js`의 최종 `floor(color*28 + Bayer8)/28`, 미니어처감은 orthographic + depth DOF에서 온다.

월천에는 `RenderPipeline=UniversalPipeline`, `LightMode=UniversalForward`의 URP HLSL 셰이더를 새로 작성한다. URP Core/Lighting include와 main light/shadow를 사용하고 vertex color × base color를 diffuse로 쓴다. ambient와 부드러운 main diffuse, 낮은 세기의 warm rim `pow(1-saturate(dot(N,V)),rimPower)`를 합성한다. rim은 **원본의 따뜻한 조명을 저비용으로 재해석한 새 선택**이다. flat normal, 바닥 접촉부 어두움, 부드러운 실시간 그림자를 우선한다. shadow caster pass는 필요한 도형에서 동작하게 구현/검증한다. 가독성 좋은 낮 조명에 청회색 그림자+따뜻한 포인트를 사용하고 원본의 밤 팔레트를 그대로 복제하지 않는다.

색 양자화는 원본 공식을 기반으로 24~48 수준의 약한 단계, 아주 작은 Bayer 또는 위치 noise로만 적용 가능하다. scene 전체 URP renderer feature를 만드는 대신 surface 결과에 제한 적용하면 범위가 작다. 이는 원본 post와 적용 위치가 다르다고 문서에 명시한다. 원본 `makeDetailTextures`의 dirt는 normalized pfbm + sparse 밝은/어두운 점, metal은 방향성 noise+rust threshold .58~.72+3% pits+규칙적인 rivet, wood는 8px plank seam+길게 늘인 noise이다. 이 중 필요한 일부를 64×64 Texture2D 또는 Texture2DArray로 코드 생성하고 repeat/point filter로 사용한다. 높이 bump/11레이어 모두는 필수 범위가 아니다. 코드 texture를 생략하더라도 Soup와 prop의 실제 메시 생성 이식은 반드시 수행한다.

DOF는 작은 모바일 화면에서 고철과 차량을 흐리므로 기본 생략 또는 외곽만 매우 약하게 처리한다. bloom/vignette도 기존 HUD와 수집물을 가리지 않는 세기만 사용한다. Three ShaderChunk monkey patch, WebGL framebuffer/upscale 체인, 40개 sample DOF/10 sample AO, 원본 다수의 실시간 lights를 Unity에 옮길 필요 없다.

## 카메라와 조작

원본 `applyCamera`의 화면 right=(cos yaw,0,-sin yaw), view offset=(cos elev*sin yaw,sin elev,cos elev*cos yaw)를 참고한다. Unity 기본 카메라는 target=(0,0,6), elevation 약 38~45°, yaw 절댓값 약 35~45°의 직교 카메라로 시작한다. 위치 offset 부호와 look rotation의 yaw 부호는 Unity 기준으로 확인한다. Crossy Road처럼 블록 옆면과 상판이 동시에 보이게 한다.

고정 orthoSize만 늘리면 세로 화면에서 너무 작아진다. 모든 레벨 모서리(x ±5.5,z -.5..12.5)와 최댓값의 prop/차량 높이를 카메라 right/up 평면으로 투영한다. 반폭/aspect와 반높이의 최댓값에 여백을 더해 orthographicSize를 계산하고 투영 bounds 중심을 카메라 target에 반영한다. `camera.pixelRect` 또는 실제 viewport aspect를 사용한다. 기존 HUD 위/아래 안전영역과 `rect=(0,.24,1,.53)` 정책을 존중하면서 가로·세로에서 검증한다. 원본의 pixel snapping은 필수 아님.

키/버튼은 논리 네 이웃 이동으로 유지하되 화면 방향과 일관되게 매핑한다. yaw를 바꾸면 world +Z를 무조건 Up으로 두지 말고 화면 projected grid basis를 사용한다. 권장: grid ±X,±Z의 화면 방향을 구하고 화면 right에 가장 가깝게 보이는 축을 Right로 선택, 나머지 축은 화면 위 성분 양수가 되도록 Up으로 선택한다. Left/Down은 각 반대 방향. 이렇게 직교하는 두 논리축을 한 번에 정해 네 버튼이 중복 방향으로 매핑되지 않게 한다. 45°의 동점에는 기존 선택을 유지하거나 명시된 tie-break(예: 전진 +Z 우선)를 둔다. yaw가 정확히 대각선이면 화면 화살표도 대응 대각선 아이콘/작은 범례로 보완할 수 있다. 카메라 회전을 위한 새 UI는 요청 범위가 아니므로 추가하지 않는다.

`GridInput.ReadDirection`은 keyboard와 queued button을 동일한 mapper에 통과시키되 한 번만 변환한다. `QueueMove`를 자동 검증용 논리 이동 API로 유지할지 화면 입력 API로 바꿀지 명시하고 혼합하지 않는다. `GridPlayer.Move`는 여전히 cardinal logical delta만 받는다. yaw 0,35/45,90에서 두 축이 bijection이고 반대키가 역방향인지 확인한다.

## 효과와 책임 분리

`fxSparks`는 azimuth 0..2π, elevation .1..1.3, speed .4..1배, life .25~.6초, 중력9/drag .6을 사용한다. `updateFX`는 vy+=(rise-gravity)*dt, velocity*=exp(-drag*dt), position+=velocity*dt, fade=min(1,remaining/max*2.5)를 적용한다. 이 방식을 줄여 수집/판매 6~12개 금색 조각, 피격 8~16개 주황 조각/짧은 먼지만 구현한다. 코드로 만든 quad/작은 mesh 또는 Unity ParticleSystem으로 구현 가능하며 구매 텍스처를 사용하지 않는다. 재시작 시 pool/파티클을 비운다. 상시 불꽃/연기, 폭발/번개/몬스터/전투/웨이브는 가져오지 않는다.

권장 신규 책임은 `Visuals/SeededRandom`, `ProceduralMeshBuilder`, `PropMeshFactory`, `ProceduralPalette` 또는 material factory, `QuarterViewCamera`, `GridDirectionMapper`, `GameFeedback`이다. `WorldBuilder`는 기존 논리 배치와 factory 호출만 담당하게 정리한다. Core에 UnityEngine 또는 art 코드를 넣지 않는다. 기존 원래 튜토리얼 게임 코드는 수정하지 않는다. 정적 타일은 줄/지형종류 단위로 병합하고 플레이어/차량/수집물은 개별 Renderer를 유지한다. 생성 mesh/material/texture 수명과 재생성 시 dispose도 관리한다.

## MIT 표시 보존과 파일별 출처

단계 5에서 실제로 adapt하는 경우 `Assets/WellC/ThirdParty/Cinderwatch/LICENSE.txt`에 원본 LICENSE **전문을 그대로** 복사한다. `NOTICE.md`에 repository URL, 위 commit, 아래 파일/함수와 대응 C# 파일을 기록한다. 배포 산출물의 ThirdPartyNotices에도 같은 MIT 전문을 포함하여 copyright/permission/warranty 문구가 누락되지 않도록 한다. 개발 프로젝트 내부 LICENSE만 남기는 것으로 배포 표시가 자동 완성되었다고 하지 않는다. 원본 repo 전체와 게임 리소스를 Assets에 복사할 이유는 없다.

| 제안 대상 파일 | 실제 adapt 출처 | 보존 방식 |
|---|---|---|
| SeededRandom.cs | `src/00-util.js`: makeRng/h2/vnoise 및 사용하는 fbm 계열 | 파일 머리에 adapted from URL + commit + Copyright (c) 2026 kevintngo + MIT LICENSE 상대경로 |
| ProceduralMeshBuilder.cs | `src/10-gfx.js`: Soup/add/tri/merge/primitive helpers | 동일 |
| PropMeshFactory.cs | `src/32-props.js`: PROP.crate/barrel/fence 및 seg 중 사용한 것 | 동일, 실제 사용 함수만 NOTICE에 기록 |
| Terrain/tile 생성 파일 | `src/31-terrain.js`: buildBoard 삼각화/층별 측면 중 adapt한 부분 | 동일 |
| Procedural texture 파일 | `src/10-gfx.js`: pnoise2/makeDetailTextures 중 사용한 레이어 | 사용하는 경우만 동일 |
| 셰이더/효과 파일 | `src/20-post.js`: Bayer/quantize, `src/40-fx.js`: fxSparks/updateFX 중 실제 adapt 부분 | 실제 수식 이식 시 동일; 단순 조명 참고/새 rim 설계는 구분 |

이 문서의 함수/알고리즘 설명은 최소 범위의 분석이다. 원문 코드 전문은 복제하지 않았다. 원본 LICENSE 전문은 TEMP repo에서 직접 읽었으며 헤더는 MIT License / Copyright (c) 2026 kevintngo이다.

## 단계 5 완료 및 단계 6 검증 기준

1. 코드/NOTICE에서 실제 Soup 메시 포팅과 crate 또는 barrel 조합 출처가 확인된다. 타일과 플레이어/차량/고철이 새 factory의 생성 메시를 실제 렌더링한다.
2. seed 동일 재생성은 같은 positions/colors/indices를, 다른 seed는 작은 외형 차이를 낸다. 충돌과 수집 배치/경제 규칙에는 차이가 없다.
3. Unity MCP로 refresh/compile, 씬 저장, 플레이 후 Console 오류와 핑크 재질을 확인한다. 가로·세로 screenshot으로 격자/차량 진행방향/고철/판매소/HUD를 판독한다.
4. 키/터치가 각 화면 방향에 대응하고 yaw 변경 후에도 cardinal logical delta만 나온다. restart/무적/수집 재생성/드롭 renderer가 새 합성 메시와 함께 동작한다.
5. 기존 코어 EditMode 테스트 및 판매/피격/회수/승패 재시작 회귀 검증을 단계 6에서 수행한다. 삼항식과 Core의 Unity 참조가 추가되지 않았는지 확인한다.
6. 실제로 적용한 셰이더/텍스처/효과의 원본 함수와 새 설계 부분, 라이선스 파일, MCP 검증 결과를 `Stage5-Visuals.md`에 기록한다. 모바일 실기기 성능은 실행하지 않았다면 측정했다고 주장하지 않는다.

