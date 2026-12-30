Shader "Zombtoy/Titan Sight"
{
    Properties
    {
        _Color ("Signal", Color) = (1, .12, .32, 1)
        _Lock ("Lock progress", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(appdata_base v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }

            float4 _Color;
            float _Lock;
            fixed4 frag(Output i) : SV_Target
            {
                float2 p = abs(i.uv);
                float r = length(p);
                float aa = max(fwidth(r), .002);
                float ring = lerp(.86, .47, _Lock);
                float edge = abs(r - ring) - .036;
                float arm = max(p.x, p.y);
                float cross = max(min(p.x, p.y) - .052, abs(arm - .68) - .28);
                float arc = max(edge, .15 - min(p.x, p.y));
                float a = 1 - smoothstep(-aa, aa, min(arc, cross));
                return fixed4(lerp(_Color.rgb, 1, _Lock * .48), a);
            }
            ENDCG
        }
    }
}
