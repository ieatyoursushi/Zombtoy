Shader "Jack/Knitted" {
 Properties { _EmissionColor ("Entrance", Color)=(0,0,0,0)  _Color ("Wool", Color)=(1,1,1,1) _Patch("Seams",Float)=0 }
 SubShader {
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _Color, _EmissionColor;
 float _Patch,_JackNeutral;
 struct V {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 wp:TEXCOORD1; float3 p:TEXCOORD2; float3 local:TEXCOORD3;};
 V vert(appdata_base v){
  V o;o.pos=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);o.local=v.normal;
  o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;o.p=v.vertex.xyz;return o;
 }
 float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
 // Each column has two interlocking strands, with finer fibres twisting across each ridge.
 float knit(float2 uv){
   float2 q=uv*float2(16,23);
   float aa=saturate(1.28-1.3*max(fwidth(q.x),fwidth(q.y)));
   float x=frac(q.x)-.5;
   float y=q.y-abs(x)*1.28;
   float t=frac(y)-.5;
   float ridge=sqrt(saturate(1-4*t*t));
   float glint=sin(6.283*(3*y+abs(x)*4))*.08*saturate(1-4*fwidth(q.y));
   float lift=ridge*(.84-.42*t+glint)*smoothstep(0,.074,.5-abs(x));
   return lerp(1,.52+.73*lift,aa);
 }
 float stitches(float x,float y){
   float dy=abs(frac(y*18+x*4)-.5);
   return (1-smoothstep(.011,.023,abs(x)))*(1-smoothstep(.09,.19,dy));
 }
 float4 frag(V i):SV_Target{
   float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.wp);
   float3 w=pow(abs(normalize(i.local)),5); w/=max(.001,w.x+w.y+w.z);
   float3 p=i.p;
   float stitch=dot(w,float3(knit(p.zy),knit(p.xz),knit(p.xy)));
   float grain=hash(floor(p*345));
   float3 a=_Color.rgb*.86;
   float seam=0;
   if(_Patch==1 && p.y>1.84 && p.z>0){
     float x=p.x+.344+.09*sin(5*p.y);
     seam=stitches(x,p.y);
     a*=1-.46*(1-smoothstep(.002,.01,abs(x)));
   }
   if(_Patch==2 && p.y<1 && p.z>.57){
     seam=stitches(abs(p.x)-.456,p.y);
   }
   a=lerp(a,float3(.83,.6,.48),seam);
   float3 l=normalize(float3(.52,.8,.54));
   float rim=pow(1-saturate(dot(n,v)),2.8);
   float d=saturate(dot(n,l)*.67+.4);
   float3 c=a*(float3(.32,.32,.42)+.18*_JackNeutral+d*float3(.84,.78,.73));
   c+=rim*float3(.18,.19,.26);
   c+=pow(saturate(dot(n,normalize(float3(-1,.54,-.52)))),3)*float3(.05,.17,.21);
   c+=float3(.01,.15,.085)*saturate(-n.y)*saturate(1-abs(p.y-1.66)*2);
   c*=stitch*(.93+.14*grain);
   return float4(c + _EmissionColor.rgb,1);
 }
 ENDCG
 }
 }
}
