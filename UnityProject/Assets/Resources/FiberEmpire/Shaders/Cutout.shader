Shader "FiberEmpire/Cutout"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Cutoff ("Cutoff", Range(0,1)) = 0.45
        _Lift ("Shade lift", Range(0,1)) = 0.16
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff addshadow
        sampler2D _MainTex;
        fixed4 _Color;
        half _Lift;
        struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            // Leaves and grass are thin: keep their shaded side from turning black.
            o.Emission = c.rgb * _Lift;
            o.Alpha = c.a;
        }
        ENDCG
    }
}
