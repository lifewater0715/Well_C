# 단계 13: Cinderwatch 실제 렌더·표면·블록 생성 접목

2026-12-04. 단계12 설계/단계10·11 인계와 실제 소스를 읽은 별도 컨텍스트에서 구현했다. Core/GameSession/GridInput/QuarterViewCamera/WorkerAnimation의 게임 규칙·입력·추적·리그 동작은 수정하지 않았다. 새 C#/HLSL 삼항식0. Unity MCP instance `Well_C@9e856e9a5814417c`로 컴파일, 씬 생성/저장/reload, 테스트 및 실제 Play/캡처를 수행했다.

## 실제 포팅과 파일

원문은 `ReferenceProjects/Cinderwatch`, commit `6640b81286df8b1fd2e5a745b48211c4a9323f83`, MIT Copyright (c) 2026 kevintngo. 원본 screenshot과 이전 portrait를 직접 열고 비교했다. 상세 함수/차이는 `Assets/WellC/ThirdParty/Cinderwatch/NOTICE.md`, 완전한 MIT와 해당 공지는 `Unity/Resources/ThirdPartyNotices.txt`에 포함했다. JS/Three.js를 Unity에서 실행하지 않는다.

- `Visuals/CinderDetailTextures.cs`: 원본 h2 uint overflow/hash, periodic pnoise2, 정수2배/seed31 pfbm, 실제 dirt pebble/pit, rock cracks/strata, staggered masonry, plank seams/grain/joints/nails/knot, toroidal jittered-site Voronoi cobble, metal rust/pit/rivet 수식을 이식했다. seed 기본0. 단일 노이즈 재색칠이 아니다.
- `SurfaceData.cs`/`ProceduralMeshBuilder.cs`: Dirt0/Rock1/Masonry2/Wood3/Cobble4/Metal5/Plain8. **활성 surface7종, array9slice**이며6/7은Plain filler다. RGBA32 64² linear/Repeat/mips; 원본RGB*127.5 truncation bytes를 shader에서*2, alpha height로 사용한다. Albedo Point/Height Bilinear 배열2개를 `Generated/WellC Cinder Albedo.asset`, `WellC Cinder Height.asset`에 저장한다. UV1은 실제kind/roughness/sway/emission. builder DefaultSurface로 재질데이터를 지정할 수 있고 DefaultLayer는 호환 API다. 재질 roughness 시작은 Metal.58/Wood.88/Cobble.85/그외.92. 기본 sway0. 불꽃(2/3)·철도램프(.3)의 emission은 실제UV1.w를 사용하고 material emission중복0이다. scrap은 기존 material glow.22를 유지한다.
- `Shaders/VertexSurface.shader`: 실제 array slice/sample, height difference와 원본 cwBump derivative basis, height-dependent roughness, main/Forward+ LIGHT_LOOP/fog/shadow/emission을 유지한다. 이전 genericNoise·linear56은 제거했다. DepthOnly/DepthNormals도 추가했다.
- `CinderPixelCamera.cs`/`CinderPresentationCamera.cs`/`CinderPixelRendererFeature.cs`/`CinderPixelPost.shader`: 실제 작은 HDR world RT→depth focus→half/quarter bloom→filmic/lift/saturation/gamma/Bayer28 display numeric FinalRT→point center 확대+display grain→SRGBToLinear 반환. 최종 framebuffer encode와 합쳐 한 번만 표시 변환한다. 기존 Volume ACES/Bloom/Grain은 새 씬에서 생성하지 않고 두카메라 postprocessing=false다. URP17.3 설치소스 API에 맞춰 RecordRenderGraph/AddRasterRenderPass/UseTexture/ImportTexture/MPB실행시점 draw를 쓴다. RenderGraph compatibility/OnRenderImage/obsolete Execute 우회는 없다.
- World camera는 기존 MainCamera/Follow, depth-10/HDR/depth입력이고 Presenter는 depth0/culling0/tag없음/AudioListener없음. Game camera 명시적 marker만 처리하므로 SceneView/다른카메라에는 적용되지 않는다. Frame/camera 외부에 TextureHandle을 보관하지 않는다. persistent RT wrapper는 camera controller 소유이며 resize/pixelScale 변경 재할당/disable해제. post shader serialized reference로 씬에 저장한다. HUD IMGUI는 최종 출력의 원래 해상도다.
- `VoxelMeshBuilder.cs`: 월천 신규 integer occupied dictionary→이웃6방향의 노출면만 Soup Quad로 emit. cell GameObject0. body/cab/roof/rock/bush/작업자body·head·helmet·bag·limb가 실제 scene에서 사용한다. 최소부품2×2에서 윗층전체가 사라지지 않게 corner cut은 nx/nz>2일 때만 적용한다. mesh는 Factory호출별 새 소유이며 기존 테스트의 DestroyImmediate 계약을 유지한다. 공유Mesh cache로 테스트자원을 파괴하지 않는다. Build시 생성하고 매frame texture/material/mesh를 생성하지 않는다.
- `CrossingMeshFactory.cs`: 원본32-props seg endpoint 회전/taper와 tree recursive recurrence,33-flora pine tier 수/radius/height equations를 실제 외곽에 적용했다. pine crown은 원본 deformed cone 대신 occupancy 계단 crown으로 변경했다. 로그는 wood bark/밝은 cutcaps/branch stump, 길이3.6/top.4825 유지. Car1.4/Truck2.4/Train8 및13개 moving view 계약 유지. 장애물8개는 새블록mesh. 중심 playable13행+6행 background band6개+좌우6행chunk18개=지형chunk37개로 이전40폭49개반복row와원통pine을 대체했다. 외곽은 gameplay의±5.5/통행로와 분리한다.
- `CinderPalette.cs`: source COL grass/stone/bark/wood hex를 한 번linear로 변환했다. 기존 float 식별색을 전부 다시linear변환하지 않았다. 청회색 짙은 그늘/amber pool/miniature bloom과 cyan worker/gold scrap/greenSELL/blueRiver/redWarning 유지. SELL표시는walkable floor에얇게inset(.088최고)하여발이높은판에묻히지않는다. Cobble/Masonry yard는주통로를막지않는다.
- `Editor/WellCSceneSetup.cs`: 새texture array/모든mesh/material를영속화하고 PC/Mobile해당renderer에 feature1개를 설치한다. PC기존ScreenSpaceAmbientOcclusion보존, Mobile기존feature0에추가1. Editor asmdef에 URP runtime 참조 추가.

## 기본값과 조절

`Game Camera > CinderPixelCamera`의 pixelScale2, grain.014, softFocus1.5(lowres최대px), bloom.85, exposure1. 원본resize maxPix690000/minHeight240/maxIH620/width1500 제한 유지. softFocus는 player±5depth deadband,9depth ramp,10tap depth-aware golden angle,player주변UV반경.13~.22보호다. 원본40tap DOF/강한nearblur를 그대로복사하지않는다. Bloom threshold1.1/knee1.6, Gaussian원본weights.227027/.316216/.070270 및offset1.3846/3.2308, half*.35/quarter*.5. filmic후sat.92/lift(.010,.016,.030)/gamma1/2.2/display28. vignette최대감쇠.30. Bump.028은sharedsurface material에서조절한다.

## 관측한 검증

- 최종 EditMode **35/35 passed**, failed/skipped0. job `ae44f2c49a2a44c4a1f7571f14373093`,1.3974968초. 기존 Worker static Factory/rig/foot/traffic bounds 테스트를 수정하지 않았다. 신규texture/voxel단위테스트는 독립단계14가담당한다.
- 최종 씬 reload 영속검사: MeshFilter/Renderer86, vertices224808, triangles74936(비활성열차포함), missing/transient mesh0, missing/nonpersistent sharedMaterial0, textureArray missing/nonpersistent0, UV1누락0. 실제kind0/1/2/3/4/5/8모두관측. 리그6Renderer, LaneObjectView13/legacyVehicleHazard0, terrainchunk37. emission UV1.w>0 vertices648. 약100k triangle 초기목표내지만 GPU성능통과주장은아니다.
- array2개 GPU base+mip 이론393192bytes. Editor `Profiler.GetRuntimeMemorySizeLong` 합918936bytes(CPU readable복사/Editor오버헤드포함)를관측했다. RT와전체workspace용량은이값과다르다.
- 실제 730×411→426×240,720×1280→360×640 HDR world/FinalRT. pixelScale3으로240×427/다시2복원. disable시main.targetTexture=null/FinalHandle=null, 재enable Presenter1/cameras2복구. 기본min240으로작은window는비정수확대다.
- FinalRT R16G16B16A16_SFloat/sRGBfalse. 230400pixels RGB×28의가장가까운정수오차최대.01171875(half오차),.02초과0. shader에linear56없고Volume중복없다. 자동FrameDebugger 캡처는하지않았으며 수치readback과경로코드로확인했다.
- grain0 PNG 월드영역 sampled2×2그룹173250중173139(99.936%)가4pixel완전동일. 남은영역에는IMGUI방향pad가교차한다. UI글자는lowresBayer/point처리가먹지않고선명하다.
- 같은freeze/scene에서 grain0,softFocus1.5↔0 FinalRT비교:230400중3987pixel RGB합차>.005,평균RGB절대차.000294775. worker반경.12내10420pixel변경0. 원경만아주약하게작동함을확인했다. worker/인접차량/로그끝은판독가능하다.
- 실제adapter 경로로고철6수집→SELL귀환매출600000,강row6에서.5초carry X+.4/rootY1.04,Restart복원. 추가게임전체분기/물리입력검증은단계14에서독립진행한다.
- 양shader compiler messages0,제품Consoleerror0. 처음postfocus shader loop warning은explicitLOD sampling으로수정했다. 최초Editor asmdef URP참조누락은수정후컴파일완료. 임시probe1회 Object이름모호성컴파일실패는해당probe를고쳐실행했으며제품오류가아니다.
- 캡처를view_image로직접확인: `wellc-stage13-portrait-final.png`(720×1280), `wellc-stage13-landscape-final-1.png`(최종4.3ortho), `wellc-stage13-focus-default.png`/`wellc-stage13-focus-zero-final.png`(최종palette/grain0 A/B). 이전`portrait.png`/`landscape.png`는palette튜닝전,`landscape-final.png`는freeze중portraitortho가남은비교중간본이다. source와비교해실제pixelstep/재질별wood·stone무늬/블록실루엣/짙은그늘을확인했다.

## 차이와 후속 검증

원본전투맵/전체높이장/volume mist/customAO/모든11종material은범위밖이다. 지형strata/scatter는fixedCrossyboard용chunk/배치변형이며원본전체terrain생성복제가아니다. 원본pine변형cone/40tapDOF는각각블록crown/가벼운10tap으로조정했다. 새voxel은Soup직접포팅과별도인월천확장이다. Plain거칠기는기본.92이며유리전용반투명/낮은roughness렌더분기는없다. sway채널은보존하되기본0으로현재블록나무는흔들지않는다. 물은명확한파란위험구간이며원본water shader전체는미이식이다.

모바일실기기/빌드/GPU시간/장시간난이도는미검증. 단계14는새texture determinism/adjacent voxel10face/저장참조/새렌더경로와실제입력·열차·강·왕복기능을별도검증한다. 최종Stop→scene reload/save,TimeScale1/GameViewindex1,scene clean으로인계한다.
