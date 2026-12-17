Shader "Jack/Enamel" {
 Properties { _Color ("Lacquer", Color)=(1,1,1,1) _Metal("Brass",Float)=0 _Glow("Phosphor",Float)=0 }
 SubShader {
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Color;
 float _Metal,_Glow,_JackNeutral;
 struct V {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 wp:TEXCOORD1; float3 p:TEXCOORD2;};
 V vert(appdata_base v){
  V o;o.pos=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
  o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;o.p=v.vertex.xyz;return o;
 }
 float hash(float3 p){ p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z); }
 float4 frag(V i):SV_Target{
  float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.wp);
  float3 l=normalize(float3(.52,.8,.54)),r=normalize(float3(-.9,.52,-.65));
  float d=saturate(dot(n,l)*.68+.38);
  float rim=pow(1-saturate(dot(n,v)),2.3);
  float3 a=_Color.rgb;
  float grain=hash(floor(i.p*290));
  float2 cloth=float2(i.p.x+i.p.z,i.p.y);
  float weave=sin(565*cloth.x+3.5*sin(264*cloth.y))*cos(540*cloth.y);
  a*=1+.052*weave*(1-_Metal)*saturate(2.5-75*fwidth(cloth.y));
  float chip=hash(floor(i.p*float3(54,145,62)));
  a=lerp(a,float3(.91,.61,.34),step(.987,chip)*smoothstep(.46,.98,grain)*.32);
  float3 ambient=lerp(float3(.29,.23,.36),float3(.55,.55,.55),_JackNeutral);
  float3 c=a*(ambient+d*float3(.91,.82,.73))*(.95+grain*.08);
  c+=pow(saturate(dot(n,normalize(l+v))),lerp(32,65,_Metal))*lerp(.21,.86,_Metal)*float3(1,.87,.67);
  c+=pow(saturate(dot(n,r)),3)*float3(.14,.45,.66)*(.39+rim+.25*_Metal);
  c+=rim*(.06+.4*_Metal)*float3(.99,.56,.43);
  c+=a*_Metal*pow(saturate(1-abs(reflect(-v,n).y-.28)),12)*.7;
  c+=float3(.03,.19,.14)*saturate(-n.y)*saturate(1-abs(i.p.y-1.64)*1.7);
  return float4(lerp(c,float3(.3,2.12,.69),_Glow),1);
 }
 ENDCG
 }
 }
}
