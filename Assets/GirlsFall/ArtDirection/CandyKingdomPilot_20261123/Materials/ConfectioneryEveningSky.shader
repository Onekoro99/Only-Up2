Shader "GirlsFall/ConfectioneryEveningSky" {
 Properties { _Zenith("Zenith",Color)=(0.39,0.31,0.71,1) _Horizon("Horizon",Color)=(1,0.69,0.77,1) _Cloud("Cloud",Color)=(1,0.86,0.83,1) }
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata {float4 vertex:POSITION;};struct v2f{float4 pos:SV_POSITION;float3 direction:TEXCOORD0;};
 float4 _Zenith,_Horizon,_Cloud;
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.direction=v.vertex.xyz;return o;}
 float hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
 float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+float3(1,1,1)),f.x),f.y),f.z);}
 float4 frag(v2f i):SV_Target{float3 d=normalize(i.direction);float t=saturate(d.y*.9+.17);float3 color=lerp(_Horizon.rgb,_Zenith.rgb,pow(t,.6));float3 p=d*7+float3(3,2,9);float n=noise(p)*.58+noise(p*2.1)*.28+noise(p*4.2)*.14;float cloud=smoothstep(.53,.72,n)*smoothstep(-.03,.25,d.y);color=lerp(color,_Cloud.rgb,cloud*.78);float sun=pow(saturate(dot(d,normalize(float3(-.6,.24,-.7)))),32);color+=sun*float3(.22,.10,.015);return float4(color,1);}
 ENDCG }
 }
}
