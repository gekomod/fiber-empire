Shader "FiberEmpire/OpticalCable"
{
 Properties { _Color("Cable Color",Color)=(.08,.42,1,1) _EmissionColor("Emission",Color)=(.02,.22,.95,1) _Emission("Emission Strength",Range(0,8))=2.5 _MainTex("Cable Texture",2D)="white"{} _Smoothness("Smoothness",Range(0,1))=.72 }
 SubShader { Tags { "RenderType"="Opaque" } LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color,_EmissionColor; half _Emission,_Smoothness;
 struct Input { float2 uv_MainTex; };
 void surf(Input IN,inout SurfaceOutputStandard o) { fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color; o.Albedo=c.rgb*.35; o.Emission=c.rgb*_EmissionColor.rgb*_Emission; o.Metallic=.35; o.Smoothness=_Smoothness; o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse"
}