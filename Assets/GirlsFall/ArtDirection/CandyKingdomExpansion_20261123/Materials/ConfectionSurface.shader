Shader "GirlsFall/ConfectionSurface" {
 Properties {
 _BaseColor("菓子の色",Color)=(.65,.38,.22,1)
 _IcingColor("クリームの色",Color)=(1,.9,.8,1)
 _SeamColor("溝の色",Color)=(.20,.08,.05,1)
 _CellSize("模様の幅 m",Float)=2.5
 _Pattern("0 waffle 1 chocolate 2 glaze 3 stripe 4 cookie",Float)=1
 }
 SubShader {Cull Off Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor,_IcingColor,_SeamColor;float _CellSize,_Pattern;
 CBUFFER_END
 struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
 struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;half fog:TEXCOORD2;};
 Varyings vert(Attributes v){Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 half4 frag(Varyings i):SV_Target{
  return half4(_BaseColor.rgb,1);float3 n=normalize(i.normalWS);float3 an=abs(n);float2 p=an.y>an.x&&an.y>an.z?i.positionWS.xz:(an.x>an.z?i.positionWS.zy:i.positionWS.xy);
  float2 cell=frac(p/max(.1,_CellSize));float edge=max(abs(cell.x-.5),abs(cell.y-.5));float seam=smoothstep(.43,.49,edge);float bevel=smoothstep(.35,.46,edge);
  float3 color=_BaseColor.rgb;
  if(_Pattern<.5){float cavity=1-smoothstep(.24,.38,edge);color=lerp(_IcingColor.rgb*.91,_BaseColor.rgb,.25+cavity*.5);color*=1-cavity*.13;color=lerp(color,_IcingColor.rgb,seam*.65);}
  else if(_Pattern<1.5){color=lerp(color,_SeamColor.rgb,seam*.8);color*=1-bevel*.13;}
  else if(_Pattern<2.5){float ripple=sin(p.x*2.7+sin(p.y*1.5))*.05;color=lerp(_BaseColor.rgb,_IcingColor.rgb,saturate(.32+ripple+max(0,n.y)*.6));}
  else if(_Pattern<3.5){float stripe=smoothstep(.47,.53,frac((i.positionWS.x+i.positionWS.z)*.55));color=lerp(_BaseColor.rgb,_IcingColor.rgb,stripe);}
  else {float2 tile=floor(p/.75);float2 uv=frac(p/.75)-.5;float chips=(1-smoothstep(.065,.11,length(uv-float2(hash(tile)-.5,hash(tile+19)-.5)*.55)))*step(.48,hash(tile+7));color=lerp(color,_SeamColor.rgb,chips);}
  float grain=hash(floor(p*18));color*=.97+.05*grain;
  Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));float lambert=saturate(dot(n,light.direction));float3 ambient=SampleSH(n)*.65;float3 lit=color*(ambient+light.color*(.23+.77*lambert)*lerp(.48,1,light.shadowAttenuation));float3 view=SafeNormalize(GetWorldSpaceViewDir(i.positionWS));float spec=pow(saturate(dot(n,normalize(light.direction+view))),32)*.09;lit+=spec*light.color;
  return half4(MixFog(lit,i.fog),1);
 }
 ENDHLSL
 Pass {Name "Forward" Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 ENDHLSL }
 Pass {Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma vertex shadowVert
 #pragma fragment shadowFrag
 float3 _LightDirection;
 float4 shadowVert(Attributes v):SV_POSITION{float3 p=TransformObjectToWorld(v.positionOS.xyz);float3 n=TransformObjectToWorldNormal(v.normalOS);float4 pos=TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
 #if UNITY_REVERSED_Z
 pos.z=min(pos.z,UNITY_NEAR_CLIP_VALUE*pos.w);
 #else
 pos.z=max(pos.z,UNITY_NEAR_CLIP_VALUE*pos.w);
 #endif
 return pos;}
 half4 shadowFrag():SV_Target{return 0;}
 ENDHLSL }
 Pass {Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment depthFrag
 half4 depthFrag(Varyings i):SV_Target{return 0;}
 ENDHLSL }
 }
}
