Shader "GirlsFall/VisualPilot/PastelSky"
{
 Properties { _Sky("Sky",Color)=(0.29,0.62,0.91,1) _Horizon("Horizon",Color)=(0.97,0.86,0.87,1) }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _Sky,_Horizon;
   struct A {float4 positionOS:POSITION;};struct V {float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
   V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.direction=i.positionOS.xyz;return o;}
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p){float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
   half4 frag(V i):SV_Target {
    float3 d=normalize(i.direction);float t=pow(saturate(d.y+.02),.65);
    float3 col=lerp(_Horizon.rgb,_Sky.rgb,t);
    float2 uv=d.xz/(max(.18,d.y+.48))*3.1;
    float n=noise(uv)*.57+noise(uv*2.03+8)*.28+noise(uv*4.1)*.15;
    float cloud=smoothstep(.55,.78,n)*smoothstep(.015,.16,d.y)*(1-smoothstep(.70,.99,d.y));
    col=lerp(col,float3(1,.97,.94),cloud*.87);
    float sun=pow(saturate(dot(d,normalize(float3(-.3,.6,.38)))),140);
    col+=sun*float3(.12,.095,.055);return half4(col,1);
   }
   ENDHLSL
  }
 }
}
