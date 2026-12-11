// Noise / Bayer equations adapted from Cinderwatch src/10-gfx.js and 20-post.js.
// commit 6640b81286df8b1fd2e5a745b48211c4a9323f83, Copyright (c) 2026 kevintngo.
// MIT: ../../ThirdParty/Cinderwatch/LICENSE.txt. URP lighting is WellC-specific.
Shader "WellC/Vertex Surface"
{
 Properties { _BaseColor("Tint", Color)=(1,1,1,1) _Emission("Emission", Float)=0 _Bump("Height relief",Range(0,.08))=.028 _DetailAlbedo("Detail albedo",2DArray)="" {} _DetailHeight("Detail height",2DArray)="" {} }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Name "ForwardLit"
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;
   float _Emission; float _Bump;
   CBUFFER_END
   TEXTURE2D_ARRAY(_DetailAlbedo); SAMPLER(sampler_DetailAlbedo);
   TEXTURE2D_ARRAY(_DetailHeight); SAMPLER(sampler_DetailHeight);
   struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; float2 uv:TEXCOORD0; float4 surface:TEXCOORD1; };
   struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 color:COLOR; float2 uv:TEXCOORD2; float4 shadow:TEXCOORD3; float4 surface:TEXCOORD4; float fog:TEXCOORD5; };
   Varyings Vert(Attributes v)
   {
    Varyings o; VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
    o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(v.normalOS);
    o.color=v.color*_BaseColor;o.uv=v.uv;o.shadow=GetShadowCoord(p);o.surface=v.surface;o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   half3 Illuminate(Light l,half3 n,half3 view,float rough)
   {
    float diffuse=saturate(dot(n,l.direction));
    float spec=pow(saturate(dot(n,normalize(l.direction+view))),lerp(64,8,rough))*.11*(1-rough*.7);
    return l.color*(diffuse+spec)*l.distanceAttenuation*l.shadowAttenuation;
   }
   half4 Frag(Varyings i):SV_Target
   {
    float layer=floor(i.surface.x+.5);
    half4 tex=SAMPLE_TEXTURE2D_ARRAY(_DetailAlbedo,sampler_DetailAlbedo,i.uv,layer);
    float h=SAMPLE_TEXTURE2D_ARRAY(_DetailHeight,sampler_DetailHeight,i.uv,layer).a;
    float hx=SAMPLE_TEXTURE2D_ARRAY(_DetailHeight,sampler_DetailHeight,i.uv+ddx(i.uv),layer).a-h;
    float hy=SAMPLE_TEXTURE2D_ARRAY(_DetailHeight,sampler_DetailHeight,i.uv+ddy(i.uv),layer).a-h;
    half3 n=normalize(i.normalWS);
    float3 dpdx=ddx(i.positionWS),dpdy=ddy(i.positionWS);
    float3 r1=cross(dpdy,n),r2=cross(n,dpdx);
    float det=dot(dpdx,r1);
    n=normalize(abs(det)*n-sign(det)*(hx*r1+hy*r2)*_Bump);
    half3 view=GetWorldSpaceNormalizeViewDir(i.positionWS);
    float rough=clamp(i.surface.y*(1.15-.3*h),.045,1);
    half3 lighting=lerp(half3(.045,.05,.075),half3(.17,.22,.34),saturate(n.y*.5+.5));
    lighting+=Illuminate(GetMainLight(i.shadow),n,view,rough);
    #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
    uint count=GetAdditionalLightsCount();
    InputData inputData=(InputData)0;
    inputData.positionWS=i.positionWS;
    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
    LIGHT_LOOP_BEGIN(count)
     lighting+=Illuminate(GetAdditionalLight(lightIndex,i.positionWS),n,view,rough);
    LIGHT_LOOP_END
    #endif
    half lum=dot(i.color.rgb,half3(.2126,.7152,.0722));
    half3 albedo=i.color.rgb*tex.rgb*2;
    half3 color=albedo*lighting+i.color.rgb*(_Emission+i.surface.w*6);
    // Display-space filmic and Bayer quantization are applied once by CinderPixelPost.
    color=MixFog(color,i.fog);

    return half4(color,1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly"
   Tags { "LightMode"="DepthOnly" }
   ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma vertex DepthVert
   #pragma fragment DepthFrag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 DepthVert(float4 p:POSITION):SV_POSITION {return TransformObjectToHClip(p.xyz);}
   half4 DepthFrag():SV_Target{return 0;}
   ENDHLSL
  }
  Pass
  {
   Name "DepthNormals"
   Tags { "LightMode"="DepthNormals" }
   ZWrite On
   HLSLPROGRAM
   #pragma vertex NormalVert
   #pragma fragment NormalFrag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct NormalIn {float4 p:POSITION;float3 n:NORMAL;};
   struct NormalOut {float4 p:SV_POSITION;float3 n:TEXCOORD0;};
   NormalOut NormalVert(NormalIn v){NormalOut o;o.p=TransformObjectToHClip(v.p.xyz);o.n=TransformObjectToWorldNormal(v.n);return o;}
   half4 NormalFrag(NormalOut i):SV_Target{return half4(normalize(i.n),0);}
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection;
   struct A { float4 positionOS:POSITION;float3 normalOS:NORMAL; };
   float4 ShadowVert(A v):SV_POSITION
   {
    float3 p=TransformObjectToWorld(v.positionOS.xyz);float3 n=TransformObjectToWorldNormal(v.normalOS);
    float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
    #if UNITY_REVERSED_Z
    clip.z=min(clip.z,UNITY_NEAR_CLIP_VALUE*clip.w);
    #else
    clip.z=max(clip.z,UNITY_NEAR_CLIP_VALUE*clip.w);
    #endif
    return clip;
   }
   half4 ShadowFrag():SV_Target{return 0;}
   ENDHLSL
  }
 }
}


