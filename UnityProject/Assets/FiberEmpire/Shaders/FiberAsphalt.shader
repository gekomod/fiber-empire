Shader "FiberEmpire/Asphalt"
{
 Properties { _Color("Asphalt Tint",Color)=(.22,.23,.24,1) _MainTex("Aggregate",2D)="gray"{} _Metallic("Metallic",Range(0,1))=0 _Smoothness("Smoothness",Range(0,1))=.12 _Grain("Grain",Range(1,100))=48 }
 SubShader { Tags { "RenderType"="Opaque" } LOD 250
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color; half _Metallic,_Smoothness,_Grain;
 struct Input { float2 uv_MainTex; float3 worldPos; };
 void surf(Input IN,inout SurfaceOutputStandard o) {
  fixed4 tex=tex2D(_MainTex,IN.uv_MainTex); float g=frac(sin(dot(floor(IN.worldPos.xz*_Grain),float2(127.1,311.7)))*43758.5453);
  o.Albedo=_Color.rgb*lerp(.72,1.18,g)*tex.rgb; o.Metallic=_Metallic; o.Smoothness=_Smoothness; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse"
}