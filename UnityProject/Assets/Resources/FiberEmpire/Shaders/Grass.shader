Shader "FiberEmpire/Grass"
{
    Properties
    {
        _Base ("Base colour", Color) = (0.16,0.27,0.08,1)
        _Tip ("Tip colour", Color) = (0.50,0.66,0.24,1)
        _Dry ("Dry tip colour", Color) = (0.72,0.66,0.34,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert
        fixed4 _Base, _Tip, _Dry;
        struct Input { float tall; float dry; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
            float h = v.texcoord.y;
            float sway = sin(_Time.y * 1.7 + world.x * 0.35 + world.z * 0.27) + 0.4 * sin(_Time.y * 3.9 + world.x * 1.3);
            v.vertex.x += sway * 0.035 * h * h;
            v.vertex.z += sway * 0.022 * h * h;
            // Blades shrink into the ground texture with distance so nothing pops in.
            float fade = saturate((33.0 - distance(world.xz, _WorldSpaceCameraPos.xz)) / 10.0);
            v.vertex.y -= (1.0 - fade) * v.texcoord1.x;
            o.tall = h;
            o.dry = v.texcoord.x;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 tip = lerp(_Tip.rgb, _Dry.rgb, saturate(IN.dry));
            fixed3 c = lerp(_Base.rgb, tip, IN.tall);
            o.Albedo = c;
            o.Emission = c * 0.14;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
