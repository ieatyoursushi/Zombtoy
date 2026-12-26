Shader "Zombtoy/Ember Dome" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct data { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 eye:TEXCOORD1; float3 local:TEXCOORD2; };
   data vert(appdata_base v) {
     data o; o.pos=UnityObjectToClipPos(v.vertex);
     o.n=UnityObjectToWorldNormal(v.normal);
     o.eye=WorldSpaceViewDir(v.vertex);
     o.local=v.vertex.xyz;
     return o;
   }
   fixed4 frag(data i):SV_Target {
     clip(i.local.y + .115);
     float rim=pow(1-saturate(abs(dot(normalize(i.eye),normalize(i.n)))),2);
     float band=sin(i.local.y*27-_Time.y*5 + sin(i.local.x*14+_Time.y*3) + cos(i.local.z*16));
     float edge=max(rim,1-smoothstep(-.115,-.065,i.local.y));
     return float4(1,.28+.49*edge,.035+.18*edge,.105+.64*edge+.035*band);
   }
   ENDCG
  }
 }
}
