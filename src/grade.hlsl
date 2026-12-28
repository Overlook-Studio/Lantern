cbuffer Params : register(b0) {
 float mixAll, lutMix, ev, contrast;
 float sat, warmth, tint, shadows;
 float mids, highs, vignette, grain;
 float size, glow, halo, soft;
 float sepia, fringe, lines, tape;
 float pixel, custom, mono, unused;
 float2 stepUV; float time, side;
};
Texture2D screenTex : register(t0);
Texture3D grade : register(t1);
SamplerState linearClamp : register(s0);
float4 VS(uint id:SV_VertexID):SV_POSITION {
 return float4(id==2 ? 3:-1,id==1 ? 3:-1,0,1);
}
float noise(float2 p) {
 float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
 q+=dot(q,q.yzx+19.19);
 return frac((q.x+q.y)*q.z);
}
float3 readScreen(float2 uv){return screenTex.SampleLevel(linearClamp,uv,0).rgb;}
float lum(float3 c){return dot(c,float3(.2126,.7152,.0722));}
float film(float2 p) {
 float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(noise(i),noise(i+float2(1,0)),f.x),
             lerp(noise(i+float2(0,1)),noise(i+1),f.x),f.y)-.5;
}
// INSERT_EFFECT
float4 PS(float4 pos:SV_POSITION):SV_TARGET {
 float2 uv=pos.xy*stepUV;
 float3 raw=readScreen(uv);
 float2 v=uv*2-1;
 float r=dot(v,v);
 float frame=floor(time*24);
 float2 p=uv;
 if(pixel>.01) {
  float k=round(1+pixel*15);
  p=(floor(pos.xy/k)+.5)*k*stepUV;
 }
 if(tape>0){
  float jitter=noise(float2(floor(pos.y*.5),frame))-.5;
  p.x+=stepUV.x*tape*(jitter*3+sin(uv.y*28+time*6)*2+exp(-abs(frac(time*.22)-uv.y)*45)*13);
 }
 float3 c=readScreen(p);
 if(fringe>0||tape>0){
  float2 d=stepUV*(fringe*5*v*r+float2(3*tape,0));
  c.r=readScreen(p+d).r;c.b=readScreen(p-d).b;
 }
 if(glow+halo+soft>0){
  float3 blur=0,shine=0;
  float2 delta=stepUV*(.00092593/stepUV.y);
  [unroll] for(int i=0;i<12;i++){
   float a=i*2.39996;
   float2 dir=float2(cos(a),sin(a))*delta;
   float3 s=readScreen(p+dir*(1.3+i*.9));
   shine+=s*smoothstep(.52,.98,lum(s));
   blur+=readScreen(p+dir*(.6+i*.24));
  }
  c=lerp(c,blur/12,soft*.86);
  c+=(1-c)*shine/12*(glow*1.12+halo*float3(1,.26,.065));
 }
 if(side>1&&lutMix>0){
  float3 coord=(saturate(c)*(side-1)+.5)/side;
  c=lerp(c,grade.SampleLevel(linearClamp,coord,0).rgb,lutMix);
 }
 c*=exp2(ev*.5);
 float l=saturate(lum(c));
 c+=(shadows*(1-l)*(1-l)+mids*4*l*(1-l)+highs*l*l)*.23;
 c=(c-.46)*(1+contrast*.72)+.46;
 c=lerp(lum(c).xxx,c,1+sat);
 c+=float3(.15*warmth+.04*tint,-.1*tint+.02*warmth,-.18*warmth+.05*tint)*saturate(4*l*(1-l)+.2);
 c=lerp(c,lum(c).xxx,mono);
 c=lerp(c,lum(c)*float3(1.17,1,.73),sepia);
 c=lerp(c,Effect(c,uv,time),custom);
 c*=1-vignette*smoothstep(.11,2,r)*.85;
 if(lines>0)c*=1-lines*(.23+.22*cos(pos.y*3.14159265+1.57));
 if(grain+tape>0){
  float2 seed=float2(fmod(frame*47,937),fmod(frame*97,953));
  float2 coord=pos.xy/(.78+size*2.8);
  float g=film(coord+seed)+.55*film(coord*1.83-seed);
  float y=saturate(lum(c));
  c+=g*(.22*grain+.10*tape)*(.12+.88*sqrt(saturate(4*y*(1-y))));
 }
 return float4(lerp(raw,saturate(c),mixAll),1);
}
