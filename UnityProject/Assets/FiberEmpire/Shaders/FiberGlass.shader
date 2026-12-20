Shader "FiberEmpire/Glass"
{
 Properties { _Color("Glass Tint",Color)=(.35,.65,.78,.28) _MainTex("Glass Texture",2D)="white"{} _Opacity("Opacity",Range(.05,.8))=.28 _Metallic("Metallic",Range(0,1))=.15 _Smoothness("Smoothness",Range(0,1))=.9 }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } LOD 250 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
 CGPROGRAM
 #pragma surface surf Standard alpha:fade fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color; half _Opacity,_Metallic,_Smoothness;
 struct Input { float2 uv_MainTex; float3 viewDir; };
 void surf(Input IN,inout SurfaceOutputStandard o) { fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color; float fres=pow(1-saturate(dot(normalize(IN.viewDir),o.Normal)),3); o.Albedo=c.rgb; o.Emission=c.rgb*fres*.12; o.Metallic=_Metallic; o.Smoothness=_Smoothness; o.Alpha=c.a*_Opacity; }
 ENDCG }
 FallBack "Transparent/Diffuse"
}