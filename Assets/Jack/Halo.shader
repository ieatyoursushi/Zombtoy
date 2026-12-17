Shader "Jack/Halo" {
 Properties { _MainTex("Input",2D)="white"{} }
 SubShader {
 Pass {
 ZWrite Off ZTest Always Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 frag(v2f_img i):SV_Target{
   float3 color=tex2D(_MainTex,i.uv).rgb;
   float3 bloom=0;
   for(int k=0;k<20;k++){
     float a=k*2.4;
     float2 v=float2(cos(a)*_ScreenParams.y/_ScreenParams.x,sin(a));
     float3 t=tex2D(_MainTex,i.uv+v*(.001+.00093*k)).rgb;
     bloom+=max(0,t-1)*float3(.01,.044,.06);
   }
   return float4(color+bloom+bloom.g*float3(.045,0,.43),1);
 }
 ENDCG
 }
 }
}
