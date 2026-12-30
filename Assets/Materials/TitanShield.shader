Shader "Zombtoy/Titan Shield"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One One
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
                float3 n = UnityObjectToWorldNormal(input.normal);
                float3 world = mul(unity_ObjectToWorld, input.vertex).xyz;
                float3 local = world - unity_ObjectToWorld._m03_m13_m23;
                world += n * (.085 + .016*sin(_Time.y*5 + local.y*2));
                output.position = UnityWorldToClipPos(world);
                output.normal = n;
                output.view = lerp(UnityWorldSpaceViewDir(world), UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w);
                output.local = local;
                return output;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float edge = 1-saturate(dot(normalize(i.normal), normalize(i.view)));
                float3 p = i.local;
                float phase = p.y*3 - _Time.y*4 + .75*sin(p.x*4+p.z*3+_Time.y*2);
                float wave = pow(saturate(cos(phase)),14);
                float rim = pow(edge,2.5);
                float3 coating = float3(.04,.7,1)*(.025+.10*wave+.63*rim);
                coating += float3(.68,.96,1)*pow(edge,6)*(.55+wave);
                return half4(coating,0);
            }
            ENDCG
        }
    }
}
