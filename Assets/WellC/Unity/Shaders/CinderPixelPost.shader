// Cinderwatch 20-post bright/blur/comp/up equations, MIT (c) 2026 kevintngo.
// Fixed source commit 6640b81286df8b1fd2e5a745b48211c4a9323f83.
Shader "Hidden/WellC/CinderPixelPost"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  ZTest Always ZWrite Off Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
  TEXTURE2D(_Depth); TEXTURE2D(_BloomA); TEXTURE2D(_BloomB);
  float4 _Size,_Settings,_Focus,_Direction;
  float _Saturation;
  float3 Read(float2 uv){return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0).rgb;}
  float Bayer2(float2 p){p=floor(p);return frac(p.x/2+p.y*p.y*.75);}
  float Bayer4(float2 p){return Bayer2(.5*p)*.25+Bayer2(p);}
  float Bayer8(float2 p){return Bayer4(.5*p)*.25+Bayer2(p);}
  float Hash(float2 p){float3 q=frac(float3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
  float Eye(float2 uv)
  {
   float d=SAMPLE_TEXTURE2D_LOD(_Depth,sampler_PointClamp,uv,0).r;
   if(unity_OrthoParams.w>.5)
   {
    #if UNITY_REVERSED_Z
     d=1-d;
    #endif
    return lerp(_ProjectionParams.y,_ProjectionParams.z,d);
   }
   return LinearEyeDepth(d,_ZBufferParams);
  }
  half4 FocusFrag(Varyings i):SV_Target
  {
   float2 uv=i.texcoord;float z=Eye(uv);
   float radius=saturate((abs(z-_Focus.z)-5)/9)*_Focus.w;
   radius*=smoothstep(.13,.22,distance(uv,_Focus.xy));
   float3 c=Read(uv);float total=1;
   if(radius>.02)
   {
    for(int k=0;k<10;k++)
    {
     float angle=k*2.39996323;float2 offset=float2(cos(angle),sin(angle))*sqrt((k+.5)/10)*radius*_Size.zw;
     float dz=abs(Eye(uv+offset)-z);float weight=1-smoothstep(.4,2,dz);
     c+=Read(uv+offset)*weight;total+=weight;
    }
   }
   return half4(c/total,1);
  }
  half4 BrightFrag(Varyings i):SV_Target
  {
   float2 p=_Size.zw*.5,uv=i.texcoord;
   float3 c=(Read(uv+float2(-p.x,-p.y))+Read(uv+float2(p.x,-p.y))+Read(uv+float2(-p.x,p.y))+Read(uv+p))*.25;
   c*=smoothstep(1.1,2.7,max(c.r,max(c.g,c.b)));return half4(min(c,24),1);
  }
  half4 BlurFrag(Varyings i):SV_Target
  {
   float2 uv=i.texcoord,d=_Direction.xy*_Size.zw;
   float3 c=Read(uv)*.227027;
   c+=(Read(uv+d*1.3846)+Read(uv-d*1.3846))*.316216;
   c+=(Read(uv+d*3.2308)+Read(uv-d*3.2308))*.070270;
   return half4(c,1);
  }
  half4 CompFrag(Varyings i):SV_Target
  {
   float2 uv=i.texcoord;
   float3 c=Read(uv);
   c+=(SAMPLE_TEXTURE2D(_BloomA,sampler_LinearClamp,uv).rgb*.35+SAMPLE_TEXTURE2D(_BloomB,sampler_LinearClamp,uv).rgb*.5)*_Settings.y;
   c*=_Settings.x;
   float2 q=(uv-.5)*float2(1,.92);float vig=1-smoothstep(.3,.9,length(q)*1.25);
   c*=lerp(.7,1,vig);c=max(c,0);
   c=saturate((c*(2.51*c+.03))/(c*(2.43*c+.59)+.14));
   float l=dot(c,float3(.2126,.7152,.0722));c=lerp(l.xxx,c,_Saturation);
   c+=float3(.010,.016,.030)*(1-smoothstep(0,.3,l))*lerp(.55,1,vig);
   c=pow(max(c,0),1/2.2);c=floor(c*28+Bayer8(floor(uv*_Size.xy)))/28;
   return half4(saturate(c),1);
  }
  half4 PresentFrag(Varyings i):SV_Target
  {
   float2 uv=(floor(i.texcoord*_Size.xy)+.5)*_Size.zw;
   float3 c=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,uv).rgb;
   float g=Hash(i.positionCS.xy+floor(_Settings.w*24))-.5;
   c+=g*_Settings.z*(.35+.65*(1-dot(c,float3(.333,.333,.333))));
   return half4(SRGBToLinear(saturate(c)),1);
  }
  ENDHLSL
  Pass
  {
   Name "MildDepthFocus"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment FocusFrag
   ENDHLSL
  }
  Pass
  {
   Name "Bright"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment BrightFrag
   ENDHLSL
  }
  Pass
  {
   Name "Blur"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment BlurFrag
   ENDHLSL
  }
  Pass
  {
   Name "DisplayFilmicBayer28"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment CompFrag
   ENDHLSL
  }
  Pass
  {
   Name "PointPresentation"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment PresentFrag
   ENDHLSL
  }
 }
}
