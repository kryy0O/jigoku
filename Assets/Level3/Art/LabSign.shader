Shader "Jigoku/Lab Sign"
{
    Properties { _MainTex ("Font atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Back
        ZWrite Off
        ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Glyph { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Vertex { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            Vertex vert(Glyph g)
            {
                Vertex v;
                v.pos = UnityObjectToClipPos(g.vertex);
                v.uv = g.uv;
                v.color = g.color;
                return v;
            }
            fixed4 frag(Vertex v) : SV_Target
            {
                return fixed4(v.color.rgb, v.color.a * tex2D(_MainTex, v.uv).a);
            }
            ENDCG
        }
    }
}
