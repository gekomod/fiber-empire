Shader "FiberEmpire/Baked"
{
    // Interiors: all light is baked into one atlas on the second UV set.
    Properties { _MainTex ("Baked light", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Input { float4 vertex : POSITION; float2 uv2 : TEXCOORD1; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying vert (Input v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv2;
                return o;
            }
            fixed4 frag (Varying i) : SV_Target { return tex2D(_MainTex, i.uv); }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
