# Cinderwatch adapted code

Source: https://github.com/kevintngo/cinderwatch
Fixed commit: 6640b81286df8b1fd2e5a745b48211c4a9323f83
Copyright (c) 2026 kevintngo. MIT license: LICENSE.txt (full notice).
The original source is retained for reference at ReferenceProjects/Cinderwatch, outside Unity Assets; it is not a runtime dependency.

- 00-util makeRng/h2/pnoise/pfbm and 10-gfx pnoise2/makeDetailTextures: SeededRandom.cs / CinderDetailTextures.cs. Actual periodic fractal dirt, cracked/stratified rock, staggered masonry, plank grain/joints/nails/knots, toroidal Voronoi cobble and directional rust/pits/rivets. Nine 64x64 RGBA layers preserve original IDs 0..5/8; 6/7 are Plain fillers. Original unused slate/cloth/bone/thatch layers are omitted. Linear multiplier bytes and height are shared by point albedo and bilinear height samplers.
- 10-gfx Soup tri/quad/add/box/cyl/merge: ProceduralMeshBuilder.cs. Independent flat triangles, dominant-axis UVs, seeded shape brightness/UV offsets and merge height AO. 32-props seg/tree: endpoint taper/rotation and recursive branching. CrossingMeshFactory uses the actual source tree recurrence; 33-flora pine tier equations and log cutcaps/stumps are adapted to bounded Crossy geometry.
- 10-gfx litMaterial aSurf/cwBump/roughness: SurfaceData.cs / VertexSurface.shader. UV1 surface type/roughness, typed albedo, height derivative relief and emissive surface contract. URP Forward+ lighting, depth passes and fog integration are new. Earlier generic noise and 56-level linear quantization were removed.
- 20-post resizeRenderer/bright/blur/comp/up/GLSL_BAYER: CinderPixelCamera.cs / CinderPixelRendererFeature.cs / CinderPixelPost.shader. Actual smaller HDR world target, two-scale HDR bloom, original Gaussian weights, filmic/saturation/shadow lift/gamma/display28 Bayer and point presentation with display grain. The depth focus is a lighter 10-tap, depth-aware WellC adaptation of the original CoC deadband, with a protected player region. RenderGraph, separate marked cameras, persistent display-numeric RT ownership and one display-to-linear return are Unity-specific. Original custom AO/mist-volume pass is not copied; existing URP SSAO and fixed fog remain.
- 10-gfx COL and 29-biome Ashen: CinderPalette.cs uses source grass/stone/bark/wood hexadecimal colors converted to linear once. Cool shade/amber local light direction informs VisualEnvironment. Vehicle/cyan worker/gold scrap/green SELL/blue river/red warnings retain WellC identification colors.
- 31-terrain strata/chunk/scatter separation: existing TerrainMeshFactory and new central 13-row band / six-row perimeter chunks. This is a fixed playable WellC board, not the original terrain heightmap or full source scene.
- 32-props crate/barrel/fence and 40-fx fxSparks/updateFX: PropMeshFactory.cs / GameFeedback.cs retain the previous adapted proportions, taper, seeded spacing, particle lifetime, gravity/drag and fade. Unity pooling and event integration are new.

VoxelMeshBuilder is a new WellC integer occupancy/exposed-face extension. Cinderwatch itself uses Soup primitive triangle construction, not an integer voxel engine. Worker part masks, stepped vehicle bodies/cabs/roofs, rocks/bushes/block pine crowns, rig pivots/animation, camera following, input, HUD, gameplay and Unity asset persistence are WellC-specific. No Three.js runtime, combat, original game loop, music, media or vendor libraries are included.

For distribution include this notice and the complete LICENSE.txt. Resources/ThirdPartyNotices.txt contains both for player builds.
