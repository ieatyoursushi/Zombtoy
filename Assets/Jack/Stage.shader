Shader "Jack/Stage" {
 Properties { _Floor("Floor", Float)=0 }
 SubShader {
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Floor,_JackNeutral; float4 _JackFeet;
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 screen:TEXCOORD1; float3 world:TEXCOORD2;};
 V vert(appdata_base v){
  V o;o.pos=UnityObjectToClipPos(v.vertex);o.p=v.vertex.xyz;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.screen=ComputeScreenPos(o.pos);return o;
 }
 float hash(float2 p){return frac(sin(dot(p,float2(41.13,93.5)))*4251.83);}
 float4 frag(V i):SV_Target{
  float2 p=(i.screen.xy/i.screen.w-.5)*float2(_ScreenParams.x/_ScreenParams.y,1);
  float3 c;
  if(_Floor>.5){
    float r=length(i.p.xz)*2;
    float a=atan2(i.p.x,i.p.z);
    c=float3(.11,.069,.16)+float3(.04,.16,.16)*exp(-r*r*3);
    float g=step(abs(r-.936),.006)+step(abs(r-.802),.004);
    g+=step(.825,r)*step(r,.91)*smoothstep(.86,.97,cos(48*a));
    c+=float3(.78,.49,.21)*g;
    float2 foot=abs(i.world.xz-float2(_JackFeet.x,0));
    float box=max(foot.x,foot.y);
    float other=length(i.world.xz-float2(_JackFeet.y,0))/_JackFeet.z;
    c*=.28+.72*smoothstep(.25,.65,box)*smoothstep(.13,1.15,other);
    if (i.p.y<.498) c=float3(.065,.036,.098)+float3(.7,.42,.16)*(1-smoothstep(.02,.06,abs(i.p.y-.19)));
  }else{
    float d=length(p);
    c=float3(.033,.026,.079)+float3(.067,.19,.245)*exp(-d*d*8);
    c+=float3(.074,.024,.045)*exp(-abs(p.x)*3)*pow(.5+.5*cos(atan2(p.y,p.x)*24),3);
    float2 q=p*13;
    float h=hash(floor(q));
    float2 uv=abs(frac(q)-.25-.51*float2(h,frac(h*73)));
    float star=saturate(1-length(uv)*8-uv.x*uv.y*1300);
    c+=star*step(.69,h)*float3(.8,.67,.43)*(.78+.22*sin(_Time.y*2+h*40));
    c=lerp(c,float3(.39,.398,.43)-d*.16,_JackNeutral);
  }
  return float4(c,1);
 }
 ENDCG
 }
 }
}
