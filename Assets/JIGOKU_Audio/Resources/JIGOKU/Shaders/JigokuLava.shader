// Flowing lava (Built-in RP): two scrolling noise layers mixed from dark crust → orange → yellow-hot.
// Unlit (lava makes its own light) with fog. Colours stay below white so it never washes out.
Shader "JIGOKU/Lava"
{
    Properties
    {
        _NoiseTex ("Noise (tileable)", 2D) = "gray" {}
        _Dark ("Crust", Color) = (0.22, 0.02, 0.0, 1)
        _Hot ("Lava", Color) = (0.95, 0.3, 0.02, 1)
        _Bright ("Hot spots", Color) = (1.0, 0.72, 0.18, 1)
        _Scale ("Tiling (per metre)", Float) = 0.35
        _Speed ("Flow speed", Float) = 0.04
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _NoiseTex;
            fixed4 _Dark, _Hot, _Bright;
            float _Scale, _Speed;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.wp.xz * _Scale;
                float t = _Time.y * _Speed;
                float a = tex2D(_NoiseTex, uv + float2(t, t * 0.6)).r;
                float b = tex2D(_NoiseTex, uv * 1.7 + float2(-t * 0.8, t)).r;
                float h = saturate(a * 0.65 + b * 0.55 - 0.1);
                float pulse = 0.88 + 0.12 * sin(_Time.y * 1.7 + (i.wp.x + i.wp.z) * 0.8);
                fixed3 c = lerp(_Dark.rgb, _Hot.rgb, smoothstep(0.2, 0.55, h));
                c = lerp(c, _Bright.rgb, smoothstep(0.62, 0.9, h));
                fixed4 col = fixed4(c * pulse, 1);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    FallBack "Unlit/Color"
}
