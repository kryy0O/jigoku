// Triplanar rock with glowing, pulsing veins (Built-in Render Pipeline).
// "Triplanar" = the texture is projected in world space from 3 sides, so it never stretches on scaled cubes.
Shader "JIGOKU/Triplanar Glow Rock"
{
    Properties
    {
        _MainTex ("Albedo (tileable)", 2D) = "white" {}
        _VeinTex ("Glow veins (white = glow)", 2D) = "black" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        [HDR] _GlowColor ("Glow colour", Color) = (4, 0.9, 0.15, 1)
        _Scale ("Tiling (repeats per metre)", Float) = 0.25
        _PulseSpeed ("Pulse speed", Float) = 0.35
        _PulseAmount ("Pulse amount", Range(0,1)) = 0.4
        _Glossiness ("Smoothness", Range(0,1)) = 0.15
        _Sharpness ("Blend sharpness", Range(1,8)) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _VeinTex;
        fixed4 _Tint;
        half4 _GlowColor;
        float _Scale, _PulseSpeed, _PulseAmount, _Sharpness;
        half _Glossiness;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 w = pow(abs(normalize(IN.worldNormal)), _Sharpness);
            w /= (w.x + w.y + w.z + 1e-5);
            float3 p = IN.worldPos * _Scale;

            fixed4 c = tex2D(_MainTex, p.zy) * w.x + tex2D(_MainTex, p.xz) * w.y + tex2D(_MainTex, p.xy) * w.z;
            half v = tex2D(_VeinTex, p.zy).r * w.x + tex2D(_VeinTex, p.xz).r * w.y + tex2D(_VeinTex, p.xy).r * w.z;

            // slow wave of heat travelling up the walls
            half wave = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed * 6.2831 - IN.worldPos.y * 0.45 + IN.worldPos.x * 0.15);
            half pulse = (1.0 - _PulseAmount) + _PulseAmount * wave;

            o.Albedo = c.rgb * _Tint.rgb;
            o.Emission = _GlowColor.rgb * v * pulse;
            o.Metallic = 0;
            o.Smoothness = _Glossiness * (1.0 - v);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
