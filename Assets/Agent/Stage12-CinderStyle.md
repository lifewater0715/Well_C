# 단계 12: Cinderwatch 실제 스타일 포팅 설계

2026-12-04. 분석 전용 새 컨텍스트. Readme, ImplementationPlan, 단계4·7·9·10·11 인계와 현재 생성기/셰이더/카메라/씬 저장 코드를 읽었다. 제품 파일/씬/Unity 상태는 변경하지 않았다. Unity MCP `manage_scene/get_active` 읽기로 WellC.unity가 loaded/clean임을 확인했다. 다음 단계13은 새 컨텍스트에서 구현하고 단계14는 다시 별도 검증한다. 삼항식은 C#/HLSL 어디에도 새로 쓰지 않는다. 순수 C# Core 및 게임 규칙은 변경하지 않는다.

## 결론과 실제 화면 차이

원본 `https://github.com/kevintngo/cinderwatch`, commit `6640b81286df8b1fd2e5a745b48211c4a9323f83`, MIT Copyright (c) 2026 kevintngo. 다음 단계의 영구 원문 경로는 **`ReferenceProjects/Cinderwatch`**(루트가 준비한 동일 commit의 src/root sparse clone, Unity Assets 밖)이다. 분석 때는 TEMP `C:/Users/dydte/AppData/Local/Temp/wellc-cinderwatch-reference`에서 src/00-util,10-gfx,20-post,29-biome,31-terrain,32-props,33-flora,40-fx를 직접 확인했다. TEMP 원본 media/screenshot.jpg와 현재 wellc-stage10-portrait-final.png도 직접 열었다.

현재 화면은 넓은 평면/반복 잔디 조각, 2단 원뿔 나무, 원통 로그, 전체 표면에 비슷한 작은 노이즈가 보인다. 원본은 절차적 재질별 홈/결/돌 틈, 높이 기반 요철과 거칠기, 큰 형상과 작은 부품의 밀도 차이, 실제 lowres 실루엣과 display Bayer 색단계, 얕은 초점/두 스케일 광번짐이 결합된다. 밤색·FilmGrain만 더 조절해서는 이 차이가 해소되지 않는다. 기존 단계4의 'detail texture/전체 후처리 생략 가능'은 이번 사용자 요청에서는 완료 기준으로 사용하지 않는다.

원본은 integer voxel occupancy 엔진이 아니다. Soup 삼각형 버퍼에 Box/Cylinder/변형 primitive/분기 seg/일부 instanced part를 합친다. 이번에는 실제 Soup/표면/후처리를 이식하고, 작업자·차량·지형의 계단형 실루엣에 **월천 신규 voxel occupancy builder**를 더한다. 원본 이식과 신규 확장을 NOTICE에서 구분한다. Three.js/WebView, 전투/타워/음악/뽑기/원본 전체 맵은 가져오지 않는다.

## 1. 렌더링 구현 방식: 전용 world RT + presenter, 단일 RenderGraph feature

Unity6000.3.24f1/URP17.3.0/Linear color space, 현재 PC_Renderer는 Forward+다. 전역 renderScale이나 RenderGraph compatibility 설정을 바꾸지 않는다. PC_Renderer의 기존 feature(현재1개)도 보존한다. 새 `CinderPixelRendererFeature` 하나를 추가하되 명시적 카메라 marker가 있는 두 카메라에서만 실행한다. SceneView/Preview/Reflection/그 외 카메라는 즉시 return한다.

- `CinderPixelCamera` controller: Game Camera의 기존 MainCamera tag/QuarterViewCamera/추적/투영/입력 계약 유지. world camera는 Base, depth=-10, 전용 HDR RenderTexture, AA/MSAA1, postprocessing=false, requiresDepthTexture=true, dynamicResolution=false. 크기 계산에는 **Screen 또는 presenter pixelRect**를 쓰고 targetRT pixelWidth를 출력 해상도로 오인하지 않는다. camera.aspect도 출력 aspect로 명시한다.
- 별도 `Cinder Presentation Camera`: Base, depth=0, cullingMask=0, full rect, clear solid, postprocessing=false, HDR output/display grading 없음, MainCamera tag 없음. 카메라 stack을 사용하지 않는다. feature의 Present 분기가 fullscreen triangle만 그리므로 전용 layer/quad renderer도 필요 없다. AudioListener를 복제하지 않는다.
- 같은 controller가 world HDR RT와 `FinalRT`를 소유한다. OnEnable/화면크기변경에 생성, OnDisable/Destroy에 카메라 target 해제 및 RTHandle.Release/RT.Release/Destroy. 매 프레임 생성 금지. edit/play 저장씬 재로드에도 serialized shader/material/controller 참조로 재생성한다. RT 자체는 런타임 자원이며 .asset로 저장하지 않는다.
- 기본 pixel scale은2. 원본 resizeRenderer의 maxPix690000/maxIH620/minHeight240/width1500 제한을 이식하되 설정값으로 둔다. texel=max(2,sqrt(W*H/690000),min(W,H)/620), ih=round(H/texel), 하한 min(H,240), iw=round(W*ih/H), iw>1500이면 비율 축소. 예:720x1280→360x640,1920x1080→960x540. 아주 작은731x411에서는 원본 하한 때문에427x240 정도가 되므로 정수 업스케일만 강제하지 않는다. UV는 point center로 정확히 샘플하여 불균등 pixel 폭을 허용한다. 출력 ratio 반올림의 미세 왜곡을 없애려 camera.aspect는 원래 출력값을 유지한다.

### world 분기의 pass 순서

1. 기존 URP Forward+ HDR 월드/그림자/안개 → lowres HDR color/depth. `RenderPassEvent.BeforeRenderingPostProcessing`, `ConfigureInput(Depth)`, `requiresIntermediateTexture=true`. 기존 셰이더의 linear56 양자화는 제거한다. 최종 display28이 유일한 색단계다.
2. 선택적 약한 depth softfocus → lowres HDR. 원본 cocAt의 near/far deadband 개념을 이식하지만 원본40tap 전체 복제는 하지 않는다. 8~12tap golden-angle depth-aware 샘플, radius 최대1.5~2 lowres px, deadband player±약4~6 world depth부터 시작. player의 view-space eye depth를 매 frame 갱신하고 worker 주변 화면 반경약0.16은 blur0, 인접1~2행/고철/차량 판독 우선. 먼 배경만 흐린다. 강한 near blur/화면전체노이즈를 DOF 대용으로 쓰지 않는다. strength=0에서 이 pass 생략 가능하나 기본 약한 적용과 A/B 증거를 남긴다.
3. 원본 bright: 4tap HDR downsample, maxRGB threshold1.1/knee1.6, 결과 min24. 1/2 크기 A에서 separable blur, A→1/4 B blur 및 넓은 blur. 원본 blur weights .227027/.316216/.070270과 offsets1.3846/3.2308 사용. half/quarter는 **lowres RT 기준**으로 계산하고 W/H>=2 유지. URP Volume Bloom과 중복하지 않는다.
4. comp → 외부 persistent FinalRT: HDR softfocus + bloomA*.35+bloomB*.5 → exposure1 → vignette(원본 q=(uv-.5)*(1,.92), reversed smooth 범위는 HLSL에서 `1-smoothstep(.3,.9,x)`로 안전하게 표현) → 원본 filmic `(x*(2.51*x+.03))/(x*(2.43*x+.59)+.14)` → luminance/saturation.92 → shadow lift(.010,.016,.030) → clamp positive → pow(1/2.2) → Bayer8 **lowres pixel좌표** → floor(c*28+b)/28. 값은 clamp0..1. vignette 강도는 원본.55보다 약한.25~.35부터 가독성 조정한다.
5. FinalRT는 R16G16B16A16_SFloat, **sRGB=false인 display numeric 데이터**다. comp의 pow 후 결과를 그대로 저장하고 이 RT에 자동 sRGB encode/decode가 끼지 않게 한다. 메모리가 문제면 이후 최적화로 R8G8B8A8_UNorm(sRGB=false)을 시험하되 우선 half로 색단계 오차/자동변환을 줄인다. world camera의 자체 targetRT는 HDR scene 용도이며 FinalRT와 다르다.

### present 분기

`FinalRT`를 import하여 output activeColor에 fullscreen draw. `uv=(floor(uv*lowresSize)+.5)/lowresSize`와 point sampler로 확대한다. 필요하면 원본 up의 좁은 pixel-edge 혼합만 선택적으로 넣되 기본은 point다. `hash12(outputPixel+timeSeed)-.5` × grain(.012~.02 시작) × (.35+.65*(1-luma))를 **display 공간**에 마지막으로 더한다. 원본 기본grain.035는 현재보다 강할 수 있으므로 작은 값으로 시작한다. 그 후 `SRGBToLinear(saturate(display))`를 한 번 반환하고 Linear 프로젝트의 최종 framebuffer가 sRGB encode한다. shader에 추가 pow/URP ACES가 없어야 한다. display→linear→최종sRGB의 정상 왕복을 FrameDebugger/캡처로 확인한다. grain을0으로 두면 정확한28단계 plateau가 확인되어야 한다.

기존 `VisualEnvironment` Volume ACES/Bloom/ColorAdjustments/Vignette/FilmGrain은 이 두 카메라에서 post disabled로 실행되지 않게 하고 새 생성씬은 해당 중복 profile 생성도 제거한다. profile을 남겨 사용하는 다른 카메라의 설정을 전역으로 바꾸지 않는다. HDR filmic 전후를 혼동해 이미 tonemap된 scene을 다시 comp하지 않는다.

HUD는 현재 IMGUI이므로 카메라 RT에 구워지지 않고 최종 고해상도에 그려진다. HudLayout/Input은 Screen 좌표 그대로 유지한다. GridInput은 화면 gesture/cardinal mapping이며 현재 ScreenToWorldPoint 사용이 없다. presenter가 Camera.main을 대체해서는 안 된다. 향후 screen ray 사용시 output→RT 좌표변환을 명시해야 한다.

### 확인한 패키지 API / 피할 문제

설치된 `Library/PackageCache/com.unity.render-pipelines.universal@a8b4b2fc3560/Runtime/RendererFeatures/FullScreenPassRendererFeature.cs`의 AddRenderPasses/RecordRenderGraph/AddFullscreenRenderPassInputPass를 직접 읽었다. core@0bb36005e9ba의 RenderGraph.ImportTexture(RTHandle)도 확인했다.

- `frameData.Get<UniversalResourceData>()/Get<UniversalCameraData>()`, `activeColorTexture`, `cameraDepthTexture`, `renderGraph.CreateTexture`, `AddRasterRenderPass`, `builder.UseTexture(...,Read)`, `SetRenderAttachment(...,Write)`, `SetRenderFunc`를 사용한다. 단순 color blur는 `AddBlitPass(BlitMaterialParameters)`도 가능하다.
- depth는 실제 `cameraDepthTexture`를 Read dependency로 등록한다. depth attachment 자체를 sampler2D로 복사했다고 가정하지 않는다. Orthographic/reversed-Z를 다루기 위해 Unity `DeclareDepthTexture.hlsl`/UNITY_REVERSED_Z와 ortho near/far를 이용해 eye depth를 만든다. orthographic에 perspective용 LinearEyeDepth만 무조건 적용하지 않는다. depth clear/background에는 blur 최대치 또는 제외를 명시한다.
- persistent FinalRT는 `RTHandles.Alloc(renderTexture)`로 wrapper를 유지한 뒤 world 및 present graph에 ImportTexture한다. world final write pass는 `AllowPassCulling(false)`로 카메라간 사용을 명시한다. 후속 presenter camera의 depth 순서가 world보다 뒤인지 확인한다. RenderGraph TextureHandle은 frame/camera 밖에 저장하지 않는다.
- source와 destination 같은 texture 읽기/쓰기 금지. blur ping-pong 또는 새 transient handle 사용. pass의 material.SetTexture/SetFloat를 record 시점에 반복 덮어써 모든 pass가 마지막 값을 읽게 만들지 않는다. passData/개별 MaterialPropertyBlock으로 실행시점에 텍스처·방향·크기를 전달한다. 모든 읽기 texture를 UseTexture로 선언한다.
- presenter active target가 backbuffer여도 source는 별도 FinalRT이므로 읽기backbuffer 문제가 없다. world RT에서 isActiveTargetBackBuffer면 설정 실패로 진단한다. cameraColor/material/shader null일 때 조용한 검은화면으로 숨기지 말고 editor에서 원인을 보고한다.
- full screen HLSL은 core Utilities/Blit.hlsl의 Vert/Varyings/UV 규칙을 따라 graphics UV flip/RTHandle scale을 처리한다. Graphics.Blit/OnRenderImage/obsolete Execute 기반 우회는 쓰지 않는다. RenderGraph 비활성화도 하지 않는다.

권장 파일은 `Unity/Visuals/CinderPixelCamera.cs`(두 camera marker/controller와 자원 수명), `Unity/Visuals/CinderPixelRendererFeature.cs`(world/present pass와 전용 필터), `Unity/Shaders/CinderPixelPost.shader`(softfocus/bright/blur/comp/present 5종 pass)이다. 범용 post framework를 새로 만들지 않는다.

## 2. 64x64 procedural detail/height와 typed surface

`CinderDetailTextures.cs`를 추가하여 src/00-util의 h2/pnoise/pfbm 및10-gfx의 pnoise2/makeDetailTextures를 실제 포팅한다. `pfbm`은 frequency 정수2배/seed+i*31이며 기존 fbm의2.03배와 섞지 않는다. negative periodic mod는 ((k%p)+p)%p, JS uint imul 동작은 unchecked uint로 맞춘다. 장식난수와 simulation 난수는 분리한다.

원본 layer ID를 그대로 보존한다: Dirt0,Rock1,Masonry2,Wood3,Cobble4,Metal5,Plain8. Texture2DArray는 **9slice**로 생성하고6/7은 Plain filler로 둔다. 각각64² RGBA32 linear, repeat, mipmap on. 동일 RGBA bytes로 albedo용Point와 height용Bilinear array 두 개를 생성한다(원본도 같은 data에 sampler/filter만 다름). 약384KiB(9*64²*4*4/3*2) GPU + readbackCPU는 업로드후해제 가능. 저장 editor에서는 asset 생성 후 재사용하며 runtime Apply(makeNoLongerReadable=true) 여부를 구분한다. shader target3.5/2darray 지원은 기존 프로젝트 범위 안에서 사용한다.

원본 put은 RGB multiplier*127.5와 height*255를 byte로 자른다. **sRGB 텍스처가 아니며 albedo.rgb*2**로 vertex tint에 곱한다. Color32 변환의 round와 floor 차이를 결정해 원본 Uint8Array truncation을 맞춘다. 별도의 색깔 사진/범용 Noise로 대체하지 않는다.

| source layer/알고리즘 | 실제 Unity 사용처 및 roughness 시작값 |
|---|---|
| Dirt0: periodic fbm4+fbm2, sp>.985 pebble/<.03 pit | grass ground/yard dirt, .95; grass tint가 Dirt texture를 사용 |
| Rock1: fbm cracks abs(n2-.5)<.022/abs(n3-.52)<.016 + sin strata | rocks/terrain side strata, .92 |
| Masonry2: 16x8 stagger brick, mortar x/y0 + bevel highlights | 판매소 낮은 블록기단/외곽 옹벽, .9 |
| Wood3: 8px plank seam, stretched pnoise2 grain, joint/nails/knot | crates/fence/log bark·cutcaps/rail sleepers, .88 |
| Cobble4: toroidal8x8 jittered sites, first/second Voronoi distance edge<1.15/mounded smooth1.15..4.2 | SELL주변 소형 포장/안전지대 일부, .85 |
| Metal5: directional noise, rust smooth.58..72, pit<.03,16px rivets | scrap/vehicle body/train/rails/barrel/brazier, .45~.72 |
| Plain8: only±.035 tiny noise | worker skin/clothes/window/paint stripe/leaf blocks; skin.9/window.12/clothes.95 |

`SurfaceKind` enum + `SurfaceData`(layer,roughness,sway,emission) 추가. 현재 builder의 float layer0 기본/모든 cylinder layer1/roughness.92 하드코딩은 교체한다. Tri/Quad/Box/Cylinder/Merge와 새 voxel faces 모두 uv1 Vector4를 일관되게 기록한다. **모든 factory 호출**(Crossing/Terrain/Prop/WorkerRig/WorldBuilder warning+SELL+spark/brazier)에서 의도적 surface를 지정하고 기본값은 Plain8로 한다. layer가 triangle 중간에서 interpolation으로 섞이지 않게 한 face의 3정점은 같은 ID다.

VertexSurface.shader는 TEXCOORD1.x round layer를 Texture2DArray 샘플의 slice로 실제 사용하고, 원본 roughness `clamp(surface.y*(1.15-.3*height),.045,1)`를 적용한다. height array의 h0/h(uv+ddxuv)/h(uv+ddyuv) 차이를 원본 cwBump의 world-position derivative basis에 넣는다. 기본 bump.02~.035부터(원본.055) 시작하고 player/고철은 낮은 per-surface factor를 허용한다. 거친 노이즈를 모든 재질에 계속 곱하지 않는다. 현재 main/Forward+ additional LIGHT_LOOP_BEGIN와 InputData.normalizedScreenSpaceUV는 반드시 보존한다. flat geometry normal, shadowcaster, fog, emission 유지. 필요한 경우 depth-only pass를 추가하여 requiresDepthTexture가 실제 생성메시를 포함하게 한다. SSAO DepthNormals 방식이면 기존feature 요구를 조사해 DepthNormals pass 또는 해당 renderer설정 호환을 검증한다.

array2개는 `Assets/WellC/Unity/Generated/WellC Cinder Albedo.asset`, `WellC Cinder Height.asset`로 저장하고 모든 surface material에 공유 assign. `WellCSceneSetup`에 Texture2DArray 영속화 단계(재생성시 동일 경로갱신)와 재질 texture reference 저장을 추가한다. 씬 reload 뒤 black/default texture로 돌아가는 임시자원 연결은 실패다.

## 3. 생성형 형상 확장: 실제 Soup 기반 + 월천 voxel 확장

`ProceduralMeshBuilder`는 이미 source Soup의 flat triangles/dominant-axis uv/seed brightness/offset/merge AO를 사용한다. 이 구조를 버리지 않는다. `Seg(a,b,r0,r1,SurfaceData,segments)`/Cylinder segment count/taper를 확장해 source32-props의 분기 tree와33-flora의 log cutcap/branch stump 및 tiered pine의 균일하지 않은반경을 적용한다. 현재2단 원뿔만으로 모든 장애물을 만들지 않는다. 나무/로그의 palette·bark layer와 twig색, source per-shape randomness/높이AO를 실제 사용한다.

새 `VoxelMeshBuilder`는 integer grid의 occupied cell→material/tint/SurfaceData를 보유하는 **시각 전용 Unity 폴더 코드**다. 6방향 이웃이 비어있는 face만 ProceduralMeshBuilder.Quad로 emit한다. 인접한 불투명 서로다른재질도 내부면은 생략한다. 투명 voxel은 지원하지 않고 창문은 opaque Plain8이다. 시작은 sparse dictionary 또는 소형 dense array, cell size .08~.16; greedy meshing까지 필수로 만들지 않는다. 사용 후 buffer 재사용/도형 mesh cache를 두고 cell GameObject를 생성하지 않는다. yaw/기울기는 완성된 mesh child transform으로 처리하며 simulation 격자를 voxel grid로 바꾸지 않는다.

실제 적용 최소선:

- WorkerRigFactory: body/head/helmet/bag/limb 각각 작은 occupied mask로 어깨/헬멧 rim/발뒤꿈치 계단을 만든다. 기존 limb pivot와 WorkerAnimation의 move/hit/protection/reset 그대로. logicalroot scale1, 현재 접지 최저점 유지.
- CrossingMeshFactory.Moving: 차/트럭 cabin/hood/bumper의 계단형 통합 body와 wheel block(또는 기존8각wheel), train 객차 roof/chassis 분화. Mesh X bounds는 Car1.4/Truck2.4/Log3.6/Train8 및 단계11 허용 inset을 준수한다. light strip을 밖으로 계속 늘려 collision 길이와 차이나게 만들지 않는다.
- Log: 통행 가능한 상단 높이约.48과 rooty1.04 접지는 유지한다. source log의 7~8각 bark/cutcaps+짧은branch를 적용하고 bark에 계단 silhouette을 선택적으로 더한다. 측면/끝 장식이 playable 길이를 넓히지 않게 제한한다. wood layer를 cylinder에도 정확히 전달한다.
- Obstacles: rock은 작은 cluster occupancy로 계단/쪼개진 top, bush는 비대칭 leaf cluster, tree는 branch seg + 몇 개 block foliage tier를 사용한다. Core8개 blocked cell이 실제 이 새mesh를 사용하고 unwalkable footprint는 한칸 안쪽으로 유지한다.
- Terrain: row0..12 중앙 x[-5.5,5.5]의 상판과 차선/강/침목은 동일 높이/위치. **현재 z=-18..30 전체40폭 매행동일상자는 교체**하여 중앙 플레이 band와 외곽 chunk를 분리한다. 4~8행/좌우별 static chunk에 stepped bank/옹벽/strata, bare patch/cobble inset/tuft cluster를 deterministic seed로 병합한다. 울퉁불퉁 높이는 x밖 또는 보행로를 침범하지 않는 낮은 잔디장식에만 넣는다. 도로/강을 풀/벽으로 막지 않는다. x±5.55 경계 식별, 화면 바깥 충분한 terrain coverage는 유지한다.

목표예산은 cell오브젝트0, moving Renderer13 유지, rig Renderer 현재부위 수준 유지, 정적지형/장식chunk 약20~40이내, 새시각 mesh 총triangles 약100k이내로 시작하고 실제 counts를 보고한다. static chunk 내부면제거/동일mesh cache, 멀리있는장식 밀도축소로 제한한다. 숫자는 목표이며 측정전 성능통과라 주장하지 않는다. 원본 scatterProps의 road/water/structure 이격을 현재LevelDefinition 기반 외곽장식 placement mask에 적용해 고철9곳/판매점/통로/차량경로를 보호한다.

## 4. 분위기/출처/범위 및 구현 순서

palette는 source29-biome Ashen의 청회색 상하 ambient/달빛, 어두운 bark/earth, 주황 국소광을 recycling yard에 맞춘다. 기존사물색 cyan worker/yellow scrap/green SELL/blue river/red warning의 의미를 보존한다. fixed fog+warm brazier/flicker를 유지하고 source shadow lift와 material별 roughness로 어두운 곳을 읽게 한다. 선택적 source mist noise는 외곽낮은밀도에만 넣고 SSAO를 중복포팅하지 않는다. 강은 surface kind와 분리된 물 branch로 source cwRipple/sky reflection/낮은 roughness를 축소이식할 수 있으나 lava/frost/biome전환은 범위밖이다. 현재 밝은 반복 dash 수면은 줄이고 물결만 낮은강도로 남긴다.

함수→파일 매핑은 다음과 같이 확정한다.

| Cinderwatch 원본 | Unity 구현 |
|---|---|
| 00-util h2/pnoise/pfbm,10-gfx pnoise2/makeDetailTextures | CinderDetailTextures.cs + SurfaceData.cs |
| 10-gfx litMaterial aSurf/cwBump/roughness/emission | VertexSurface.shader, 모든factory SurfaceData |
| 20-post resizeRenderer/renderFrame/dof/bright/blur/comp/up/GLSL_BAYER | CinderPixelCamera.cs/CinderPixelRendererFeature.cs/CinderPixelPost.shader |
| 10-gfx Soup +32-props seg/tree/crate/barrel/fence +33-flora pine/log | ProceduralMeshBuilder.cs/PropMeshFactory.cs/CrossingMeshFactory.cs |
| 31-terrain strata/chunk/alternating triangles +32-props scatter separation | CrossingMeshFactory/TerrainMeshFactory/WorldBuilder static chunks |
| 29-biome Ashen/40-fx warm lighting | VisualEnvironment.cs/새comp defaults, 기존GameFeedback 유지 |
| 월천 신규 visual voxel occupancy/exposed faces | VoxelMeshBuilder.cs + WorkerRigFactory/CrossingMeshFactory 호출 |

작업순서: (A) surface enum/64²arrays/shader/factory 지정 및 저장 → (B) actual lowres+feature+present/감마검증 → (C) voxel/branch/terrainchunk 실제 생성씬 접목 → (D) 약한softfocus/bloom/palette 통합조정 → (E) scene재생성/asset저장/독립검증. 먼저 noise만 조정하고 완료 처리하지 않는다. 현재기능보존을 위해 GameSession/GridInput/Core/WorkerAnimation은 필요한 시각참조 연결 외 변경하지 않는다.

## 5. MIT와 원본 보존

기존 `ThirdParty/Cinderwatch/LICENSE.txt` MIT 전문과 `Resources/ThirdPartyNotices.txt`를 유지하고 NOTICE의 '11종 texture/후처리 이식 안함' 및 'linear56' 설명을 실제 최종구현에 맞춰 갱신한다. 신규 adapted 파일 헤더에 source URL/고정commit/Copyright/MIT 경로 기록. Resources에는 갱신NOTICE와 LICENSE 전문 모두 포함한다.

원본전체/three.js/vendor/media/31MB영상은 Assets로 복사하지 않는다. **이미 준비된 `ReferenceProjects/Cinderwatch`를 원문 참조로 사용하므로 Assets에 JS reference를 다시 vendor하지 않는다.** Unity ThirdParty NOTICE에서 이 로컬 경로와 고정commit 웹링크/실제포팅대응을 기록한다. 원문clone은 참조용이며 Unity 실행의존성이 아니다. source가 배포되지 않아도 실제포팅된코드의 MIT 전문은 Resources에 포함한다. git submodule/원본실행환경은 필요없다. 최종 asset 용량보고는 generated 자원과 workspace 원문참조를 구분한다.

## 6. 실제 완료 기준 / 단계13·14 검증

1. 새 생성씬에서 worldRT가 실제 출력보다 작고 presenter가 확대한다. 720x1280과1920x1080 또는 가능한 GameView 가로·세로에서 lowres/out 크기와 캡처를 기록한다. silhouette에 pixel step이 보이며 HUD문자/버튼은 선명하다. 단순fragment floorUV만 추가하고 fullres 월드렌더를 계속하면 실패다.
2. grain=0에서 comp의28단계 Bayer가 스크린표면/배경/광원에 적용되고 surface56은 없다. finalRT display sample의 plateau/밝은광원/검은그늘을 확인하고 이중ACES/감마를 점검한다. softfocus0/기본 비교에서 worker와 가까운차량/통나무끝/경고등이 판독된다.
3. Wood/Metal/Cobble/Masonry/Dirt/Rock/Plain을 같은조명으로 actual샘플링한 캡처 또는 surfaceprobe를 기록한다. layer UV1.x와 material textureArray reference를 검사하고 원본결/홈/rust가 각종류에 다르게보인다. 노이즈하나재색칠이면 실패다. 같은seed texture bytehash 동일/seed또는layer 바뀌면패턴달라짐을 필요한범위에서 검증한다.
4. 기존35 EditMode 테스트 모두통과. 의미있는추가 검증은 두 adjacent voxel의 내부면제거(10faces), 동일seed deterministic texture/mesh, Array layer/height 범위, moving bounds/worker접지이다. 구현줄을그대로흉내내는테스트는 추가하지않는다. Core noEngineReferences/Unity참조0/새삼항식0을 유지한다.
5. MCP refresh/compile→씬생성/저장→reload→Play. 모든surface/array/postmaterial/shader/mesh가 영속참조이며 missing0/pink0/shader compiler messages0/제품Consoleerror0. 렌더feature목록에 기존feature보존/신규1개, 별도카메라및SceneView 영향없음을 확인한다. transient RT는 정상 재할당/크기변경/Stop 반복에서 누수/검은화면없음.
6. LaneObjectView13개가 새 mesh를 실제사용, legacyVehicleHazard0, worker각limb voxelmesh/blocked8개/외곽chunk 실제사용과 vertex/tri/draw/texture메모리 counts를 보고한다. sourceSoup 포팅 + 신규voxel확장이 실제장면에서 확인되어야 한다.
7. 단계11 계약회귀: 물carry/양강끝탈락/로그접지, train Warning→Passing→Rest/피해, pickup→SELL귀환,drop생성즉시회수금지, tap/swipe와UIhitrect/keyboardbuffer, workerhop/hit/reset, 양방향카메라. 실제Testjob/읽기상태/가로·세로PNG증거를 남긴다. 원본과현재의같은뷰전후비교를 직접열어본다.
8. 최종TimeScale1/PlayStopped/scene reload+save/clean/GameView기본복원. 모바일실기기/빌드/GPU성능은 실행하지않으면 미검증으로 기록한다. 후처리나reference를추가했단이유로 기존플레이회귀를생략하지않는다.

이 단계는 설계/읽기만 완료했다. 위 신규파일/렌더feature/텍스처/voxel/씬수정은 아직 구현되지 않았으며 다음단계13의 작업이다.
