Shader "FiberEmpire/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 col = lerp(float3(.74, .84, .93), float3(.20, .45, .82), pow(up, .55));
                float2 uv = d.xz / (up + .18) * 1.3;
                float n = noise(uv) * .55 + noise(uv * 2.3) * .28 + noise(uv * 5.1) * .17;
                float cloud = smoothstep(.52, .78, n) * saturate(up * 5);
                col = lerp(col, float3(.98, .97, .95), cloud * .9);
                float s = saturate(dot(d, normalize(float3(.45, .6, -.65))));
                col += float3(1, .92, .72) * (pow(s, 600) + pow(s, 12) * .18);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
