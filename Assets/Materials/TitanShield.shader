Shader "Zombtoy/Titan Shield"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                float3 local : TEXCOORD2;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.view = WorldSpaceViewDir(input.vertex);
                output.local = input.vertex.xyz;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float rim = pow(1 - saturate(dot(normalize(input.normal), normalize(input.view))), 3);
                float bands = sin(input.local.y * 37 + sin(input.local.x * 24) * 1.3 - _Time.y * 7);
                float scan = smoothstep(.74, .99, bands);
                return fixed4(.16 + .32 * scan, .72, 1, rim * .56 + scan * .16);
            }
            ENDCG
        }
    }
}
