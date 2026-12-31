Shader "GirlsFall/CandyCliff/SunsetSky" {
Properties {_Zenith("Zenith",Color)=(0.48,0.68,0.92,1) _Horizon("Horizon",Color)=(1,0.73,0.77,1) _Lower("Lower",Color)=(0.87,0.75,0.88,1)}
SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
Pass {HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A{float4 positionOS:POSITION;};struct V{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
half4 _Zenith,_Horizon,_Lower;
V vert(A v){V o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.direction=mul((float3x3)unity_ObjectToWorld,v.positionOS.xyz);return o;}
half4 frag(V i):SV_Target{float3 d=normalize(i.direction);float up=smoothstep(0,0.85,d.y);half3 c=lerp(_Horizon.rgb,_Zenith.rgb,up);c=lerp(_Lower.rgb,c,smoothstep(-.3,.08,d.y));float sun=dot(d,normalize(float3(-.55,.18,.75)));c+=half3(1,.75,.42)*(pow(saturate(sun),1400)*1.6+pow(saturate(sun),32)*.13);return half4(c,1);}
ENDHLSL}}
Fallback Off
}