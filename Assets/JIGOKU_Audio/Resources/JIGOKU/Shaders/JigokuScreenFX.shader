// Bloom + colour grade + vignette + film grain + danger pulse, used by ScreenFX.cs (Built-in Render Pipeline).
Shader "Hidden/JIGOKU/ScreenFX"
{
    Properties
    {
        _MainTex ("", 2D) = "white" {}
        _BloomTex ("", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;

    float _Threshold, _Knee, _Intensity;
    float _Vignette, _Grain, _Saturation, _Contrast;
    float4 _Tint;
    float4 _PulseColor;
    float _Pulse;

    half3 Box4(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        half3 s = tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb
                + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb;
        return s * 0.25;
    }

    half3 Prefilter(half3 c)
    {
        half br = max(c.r, max(c.g, c.b));
        half rq = clamp(br - _Threshold + _Knee, 0, 2 * _Knee);
        rq = rq * rq / (4 * _Knee + 1e-4);
        half contrib = max(rq, br - _Threshold) / max(br, 1e-4);
        return c * contrib;
    }

    float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

    half4 FragPrefilter(v2f_img i) : SV_Target { return half4(min(Prefilter(Box4(i.uv, 1)), 4.0), 1); }
    half4 FragDown(v2f_img i) : SV_Target { return half4(Box4(i.uv, 1), 1); }
    half4 FragUp(v2f_img i) : SV_Target { return half4(Box4(i.uv, 0.5), 1); }

    half4 FragComposite(v2f_img i) : SV_Target
    {
        half4 src = tex2D(_MainTex, i.uv);
        half3 col = src.rgb + min(tex2D(_BloomTex, i.uv).rgb * _Intensity, 0.6);

        half lum = dot(col, half3(0.299, 0.587, 0.114));
        col = lerp(lum.xxx, col, _Saturation);
        col = (col - 0.5) * _Contrast + 0.5;
        col *= _Tint.rgb;

        float2 d = i.uv - 0.5;
        d.x *= _MainTex_TexelSize.y / _MainTex_TexelSize.x;     // keep the vignette round
        half edge = smoothstep(0.42, 1.05, length(d));
        col *= 1.0 - _Vignette * edge;
        col = lerp(col, _PulseColor.rgb, saturate(_Pulse * _PulseColor.a * (0.25 + edge)));

        col += (Hash(i.uv * _ScreenParams.xy + frac(_Time.y * 37.0) * 100.0) - 0.5) * _Grain;
        return half4(max(col, 0), src.a);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragPrefilter
               ENDCG }

        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragDown
               ENDCG }

        Pass { Blend One One
               CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragUp
               ENDCG }

        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragComposite
               ENDCG }
    }
    Fallback Off
}
