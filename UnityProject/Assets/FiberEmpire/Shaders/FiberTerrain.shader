Shader "FiberEmpire/Terrain"
{
 Properties { _Color("Tint",Color)=(1,1,1,1) _MainTex("Ground Detail",2D)="white"{} _Metallic("Metallic",Range(0,1))=0 _Smoothness("Smoothness",Range(0,1))=.08 _NoiseScale("Noise Scale",Float)=18 }
 SubShader { Tags { "RenderType"="Opaque" } LOD 250
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color; half _Metallic,_Smoothness; float _NoiseScale;
 struct Input { float2 uv_MainTex; float3 worldPos; };
 void surf(Input IN,inout SurfaceOutputStandard o) {
  float n=frac(sin(dot(floor(IN.worldPos.xz*_NoiseScale),float2(12.9898,78.233)))*43758.5453);
  fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
  c.rgb*=lerp(.82,1.12,n); o.Albedo=c.rgb; o.Metallic=_Metallic; o.Smoothness=_Smoothness; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse"
}