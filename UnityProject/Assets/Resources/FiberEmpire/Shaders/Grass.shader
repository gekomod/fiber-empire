Shader "FiberEmpire/Grass"
{
    Properties { _MainTex ("Grass tuft", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; float dry; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
            float h = v.texcoord.y;
            float sway = sin(_Time.y * 1.7 + world.x * 0.35 + world.z * 0.27) + 0.4 * sin(_Time.y * 3.9 + world.x * 1.3);
            v.vertex.x += sway * 0.02 * h * h;
            v.vertex.z += sway * 0.014 * h * h;
            // Tufts shrink into the ground texture with distance so nothing pops in.
            float fade = saturate((31.0 - distance(world.xz, _WorldSpaceCameraPos.xz)) / 10.0);
            v.vertex.y -= (1.0 - fade) * v.texcoord1.x;
            o.dry = v.texcoord1.y;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
            clip(c.a - 0.4);
            o.Albedo = c.rgb * fixed3(0.93, 0.87, 0.82) * lerp(fixed3(1.0, 1.0, 1.0), fixed3(1.16, 1.03, 0.8), saturate(IN.dry));
        }
        ENDCG
    }
}
