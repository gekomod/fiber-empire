Shader "FiberEmpire/Foliage"
{
 Properties { _Color("Leaf Tint",Color)=(.35,.55,.25,1) _MainTex("Leaf Texture",2D)="white"{} _Cutoff("Alpha Cutoff",Range(0,1))=.32 _WindStrength("Wind Strength",Range(0,.3))=.06 _WindSpeed("Wind Speed",Float)=1.2 }
 SubShader { Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" } LOD 250 Cull Off
 CGPROGRAM
 #pragma surface surf Standard alphatest:_Cutoff addshadow vertex:vert
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color; half _Cutoff,_WindStrength,_WindSpeed;
 struct Input { float2 uv_MainTex; };
 void vert(inout appdata_full v) { float h=saturate(v.vertex.y); v.vertex.x+=sin(_Time.y*_WindSpeed+v.vertex.x*2+v.vertex.z)*_WindStrength*h; }
 void surf(Input IN,inout SurfaceOutputStandard o) { fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color; o.Albedo=c.rgb; o.Alpha=c.a; o.Smoothness=.18; }
 ENDCG }
 FallBack "Transparent/Cutout/VertexLit"
}