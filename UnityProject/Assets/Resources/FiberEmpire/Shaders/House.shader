Shader "FiberEmpire/House"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _AOTex ("Baked shading", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        sampler2D _MainTex, _AOTex;
        fixed4 _Color;
        half _Smoothness;
        struct Input { float2 uv_MainTex; float2 uv2_AOTex; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float shade = lerp(1.0, tex2D(_AOTex, IN.uv2_AOTex).r, 0.85);
            o.Albedo = c.rgb * shade;
            o.Smoothness = _Smoothness;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
