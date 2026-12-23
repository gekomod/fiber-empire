Shader "FiberEmpire/Ground"
{
    Properties { _MainTex ("Grass", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 uv = IN.uv_MainTex;
            float2 turned = float2(uv.y, -uv.x);
            fixed3 close = tex2D(_MainTex, uv).rgb;
            fixed3 other = tex2D(_MainTex, turned * 0.43 + 0.37).rgb;
            fixed3 c = lerp(close, other, 0.4);
            // Broad patches of lusher and drier meadow break up the repetition.
            float broad = tex2D(_MainTex, uv * 0.047).g;
            float wide = tex2D(_MainTex, turned * 0.011 + 0.2).g;
            float tone = saturate((broad + wide - 0.55) * 2.2 + 0.5);
            c *= lerp(fixed3(1.14, 1.02, 0.80), fixed3(0.82, 0.96, 0.90), tone);
            o.Albedo = c * fixed3(0.93, 0.87, 0.82);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
