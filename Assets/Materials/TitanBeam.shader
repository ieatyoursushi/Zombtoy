Shader "Zombtoy/Titan Beam"
{
    Properties { _Flare ("Radial burst", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend One One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 tint : COLOR; };
            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }

            float _Flare;
            half4 frag(Output i) : SV_Target
            {
                float2 p = 2 * i.uv - 1;
                float t = _Time.y;
                float3 color = i.tint.rgb;
                if (_Flare > .5)
                {
                    float d = length(p);
                    float rays = exp(-abs(p.y)*38) + .55*exp(-abs(p.x)*35);
                    float shell = exp(-abs(d-.42-.04*sin(t*31))*60);
                    float3 light = color * (1.4*exp(-d*4) + rays + .45*shell) + exp(-d*d*24);
                    return half4(light * saturate(1-d) * i.tint.a, 0);
                }

                // Flowing, asymmetric wisps outside the bright continuous core.
                float x = i.uv.x;
                float strand = sin(x*31-t*25) * .033 + sin(x*74-t*39)*.019;
                float d = abs(p.y+strand);
                float core = 1-smoothstep(.105,.17,d);
                float corona = exp(-d*4.2) * (1.6 + .23*sin(x*21-t*33));
                float turbulence = sin(x*18-t*19+p.y*6) + .45*sin(x*47-t*29+p.y*12);
                float ribbon = exp(-32*abs(d-.34-turbulence*.105));
                float sparks = pow(saturate(sin(x*69-t*57 + p.y*10)),10)*exp(-35*abs(d-.57+strand*3));
                float3 light = core + color*(corona+.74*ribbon+.9*sparks);
                return half4(light * (1-smoothstep(.72,1,d)) * i.tint.a,0);
            }
            ENDCG
        }
    }
}
