#version 330
// A small child in a cotton-fluffy puppy suit, with a red bandana.
// A real 3D distance field, coloured flat, with ink lines and a white sticker edge.
// Model space: +x = nose, +y = up, +z = the child's right side.
out vec4 frag;

uniform vec2  uRes;
uniform float uPxu;
uniform vec2  uCenter;
uniform mat3  uM;
uniform vec3  uC;
uniform vec3  uB;              // middle of the belly
uniform vec3  uBR;             // x = how far the hood is pulled down
uniform float uBP;             // body pitch
uniform vec3  uH;
uniform mat3  uHM;
uniform vec4  uEar;            // x, y = how far each ear flies up; z = tail swing
uniform vec3  uSh[2], uFp[2];  // shoulders, hands
uniform vec3  uHip[2], uBp[2]; // hips, feet
uniform float uOpen, uHappy, uChew, uPulse;
uniform vec3  uEye;
uniform vec4  uCarrot;         // biscuit: xyz, amount
uniform vec4  uShadow;
uniform float uAlpha;

float ell(vec3 p, vec3 r){ float a=length(p/r), b=length(p/(r*r)); return a*(a-1.0)/max(b,1e-4); }
float smin(float a,float b,float k){ float h=max(k-abs(a-b),0.0)/k; return min(a,b)-h*h*k*0.25; }
float smax(float a,float b,float k){ return -smin(-a,-b,k); }
float cone(vec3 p, vec3 a, vec3 b, float r1, float r2){
  vec3 ba=b-a; float h=clamp(dot(p-a,ba)/max(dot(ba,ba),1e-4),0.0,1.0);
  return length(p-a-ba*h)-mix(r1,r2,h);
}
vec3 rz(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(c*p.x-s*p.y, s*p.x+c*p.y, p.z); }

const float HS = 1.17;                                  // head size
const vec3 HOOD = vec3(0.372,0.362,0.398);

float fluff(vec3 p){ return sin(p.x*10.5+0.6)*sin(p.y*10.0+1.9)*sin(p.z*10.5+1.57); }   // soft lumps, like cotton wool
float torso(vec3 q){ return smin(ell(q-vec3(0.02,-0.05,0.0),vec3(0.405,0.405,0.410)), ell(q-vec3(-0.02,0.33,0.0),vec3(0.245,0.310,0.265)), 0.30); }
float hem(vec3 q){ return max(abs(q.z)-(q.y-0.035)*1.22, 0.04-q.x); }                    // bandana triangle on the chest
float opening(vec3 h){ return max((length(vec2(h.z/0.292,(h.y+0.050)/0.255))-1.0)*0.255, h.y-mix(0.30,-0.085,uBR.x)); }

// 0 suit, 1 bandana, 2 button nose, 3 biscuit, 4 face
vec2 map(vec3 p){
  vec3 q = rz(p-uB,-uBP);
  float to = torso(q);
  float fur = smin(to-0.022*fluff(q), length(q-vec3(-0.440,-0.12,0.10*uEar.z))-0.120, 0.05);
  for(int i=0;i<2;i++){
    float leg = smin(cone(p,uHip[i],uBp[i]+vec3(-0.02,0.04,0.0),0.180,0.135), ell(p-uBp[i]-vec3(0.045,0.0,0.0),vec3(0.180,0.112,0.135)), 0.08);
    fur = smin(fur, leg, 0.05);
    fur = smin(fur, min(cone(p,uSh[i],uFp[i],0.115,0.092), length(p-uFp[i])-0.112), 0.035);
  }
  vec3 h = transpose(uHM)*(p-uH)/HS;
  vec3 m = vec3(h.xy,abs(h.z));
  float hd = ell(h,HOOD)-0.012*fluff(h*0.95+vec3(0.0,0.35,0.0));
  // a little cloud on top of the hood
  hd = smin(hd, length(h-vec3(0.00,0.325,0.0))-0.118, 0.035);
  hd = smin(hd, length(m-vec3(-0.05,0.285,0.150))-0.112, 0.035);
  hd = smax(hd, -max(opening(h),0.02-h.x), 0.030);                                        // the face looks out here
  float a = 0.62+(h.z>0.0?uEar.x:uEar.y); vec3 e = m-vec3(-0.03,0.255,0.290);
  float ca=cos(a), sa=sin(a); e=vec3(e.x, ca*e.y-sa*e.z, sa*e.y+ca*e.z);
  hd = smin(hd, ell(e-vec3(0.0,-0.165,0.0),vec3(0.112,0.200,0.056)), 0.018);
  fur = smin(fur, hd*HS, 0.03);

  vec2 r = vec2(fur,0.0);
  float face = ell(h-vec3(0.000,-0.020,0.0),vec3(0.352,0.330,0.362))*HS;
  if(face<r.x) r=vec2(face,4.0);
  vec3 n=normalize(uH-uB); float u=dot(p-uB,n);
  float kn = max(to-0.034, min(abs(u-0.445)-0.050, max(hem(q), q.y-0.50)));
  if(kn<r.x) r=vec2(kn,1.0);
  float nb = ell(h-vec3(0.293,0.245,0.0),vec3(0.032,0.026,0.036))*HS;
  if(nb<r.x) r=vec2(nb,2.0);
  if(uCarrot.w>0.02){
    float k=uCarrot.w; vec3 c=(p-uCarrot.xyz)/k; float z=abs(c.z);
    float bn=length(vec3(c.xy,max(z-0.15,0.0)))-0.050;
    bn=smin(bn, length(vec3(c.x,abs(c.y)-0.050,z-0.180))-0.064, 0.03);
    if(bn*k<r.x) r=vec2(bn*k,3.0);
  }
  return r;
}
vec4 probe(vec3 p){             // surface direction, and which part it is
  vec3 n=vec3(0.0); float id=0.0;
  for(int i=min(0,int(uRes.x));i<5;i++){
    vec3 e=i<4?0.5773*(2.0*vec3(float(((i+3)>>1)&1),float((i>>1)&1),float(i&1))-1.0):vec3(0.0);
    vec2 m=map(p+e*0.005); n+=e*m.x; id=m.y;
  }
  return vec4(normalize(n),id);
}
float inside(float d,float px){ return 1.0-smoothstep(-px,px,d); }
float heart(vec2 p){           // negative inside; about 1 unit tall
  p.x=abs(p.x); p.y+=0.5;
  if(p.y+p.x>1.0) return length(p-vec2(0.25,0.75))-0.3536;
  vec2 a=p-vec2(0.0,1.0), b=p-0.5*max(p.x+p.y,0.0);
  return sqrt(min(dot(a,a),dot(b,b)))*sign(p.x-p.y);
}


float seg(vec2 p, vec2 a, vec2 b){ vec2 d=b-a; return length(p-a-d*clamp(dot(p-a,d)/dot(d,d),0.0,1.0)); }
float letters(vec2 p){         // J on the left, K on the right, as thick yarn
  vec2 j=p-vec2(-0.185,0.0), k=p-vec2(0.150,0.0);
  float dj=min(seg(j,vec2(0.030,0.075),vec2(0.030,-0.030)), j.y<-0.030?abs(length(j-vec2(-0.012,-0.030))-0.042):1.0);
  dj=min(dj,length(j-vec2(-0.054,-0.030)));
  float dk=min(seg(k,vec2(0.0,0.075),vec2(0.0,-0.072)), min(seg(k,vec2(0.004,-0.008),vec2(0.072,0.075)), seg(k,vec2(0.020,0.010),vec2(0.076,-0.072))));
  return min(dj,dk)-0.0205;
}

const vec3 FUR = vec3(1.000,0.992,0.975);
const vec3 EAR = vec3(0.690,0.830,0.955);
const vec3 SKIN = vec3(1.000,0.868,0.765);
const vec3 HAIR = vec3(0.520,0.325,0.215);
const vec3 RED = vec3(0.830,0.190,0.210);
const vec3 INK = vec3(0.265,0.185,0.165);

vec3 shade(vec3 p, float px){
  vec4 pr = probe(p); float id = pr.w;
  vec3 nv = uM*pr.xyz;
  vec3 h = transpose(uHM)*(p-uH)/HS, q = rz(p-uB,-uBP);
  vec3 c = FUR; float ink=0.0, z=abs(h.z), pf=px/HS;
  float dif=dot(nv,normalize(vec3(-0.40,0.72,0.57)));
  if(id<0.5){
    float a = 0.62+(h.z>0.0?uEar.x:uEar.y); vec3 e = vec3(h.xy,z)-vec3(-0.03,0.255,0.290); float ca=cos(a), sa=sin(a); e=vec3(e.x, ca*e.y-sa*e.z, sa*e.y+ca*e.z);
    if(ell(e-vec3(0.0,-0.165,0.0),vec3(0.112,0.200,0.056))<0.012) c=mix(c,EAR,smoothstep(-0.02,-0.15,e.y));
    else if(ell(h,HOOD)<0.06 && h.x>0.10 && h.y>0.18){
      // the suit has a sleepy little puppy face of its own
      vec2 g=vec2(z-0.112,h.y-0.268)/0.024; ink=inside(max(abs(length(g)-1.0)-0.24,g.y-0.1),pf/0.024);
    }
    float tum=(length(vec2(q.z/0.215,(q.y+0.105)/0.200))-1.0)*0.2;
    if(q.x>0.15 && torso(q)<0.030) c=mix(c,EAR,inside(tum,px)*0.75);
  } else if(id<1.5){
    c=RED; float d=1.0, l=1.0;
    if(q.x>0.05){
      float st=inside(abs(hem(q)+0.034)-0.0050,px)*step(0.0,sin(q.y*80.0))*step(q.y,0.40);
      c=mix(c,vec3(1.0,0.90,0.82),st*0.8);
      vec2 o=vec2(-q.z,q.y-0.290); float s=0.190*(1.0+0.22*uPulse);
      d=heart(o/s)*s; l=letters(o/1.02)*1.02;
    }
    c=mix(c,vec3(1.0,0.965,0.920),max(inside(d,px),inside(l,px)));
  } else if(id<2.5) c=INK*0.75;
  else if(id<3.5){ c=vec3(0.930,0.700,0.400); vec3 k=(p-uCarrot.xyz)/max(uCarrot.w,0.01); c=mix(c,c*0.80,inside(length(vec2(abs(k.z)-0.07,k.y))-0.014,px)); }
  else {
    c=SKIN;
    vec2 u=vec2(z-0.138,h.y+0.062)/vec2(0.033,0.046); float pe=pf/0.038;
    if(uOpen>0.30){
      vec2 g=vec2(u.x,u.y/mix(0.35,1.0,uOpen));
      c=mix(c,INK*0.55,inside(length(g)-1.0,pe));
      c=mix(c,vec3(1.0),inside(length(g-vec2(h.z>0.0?0.30:-0.30,0.38))-0.30,pe));
    } else {
      float s=uHappy>0.5?1.0:-1.0; vec2 g=vec2(u.x*0.62,u.y*0.62*s+0.55);
      ink=max(ink,inside(max(abs(length(g)-1.0)-0.19,0.30-g.y),pe*0.62));
    }
    c=mix(c,vec3(1.0,0.520,0.480),(1.0-smoothstep(0.35,1.15,length((vec2(z,h.y)-vec2(0.215,-0.135))/vec2(0.058,0.038))))*0.55);
    c=mix(c,vec3(0.930,0.640,0.540),inside(length((vec2(z,h.y)-vec2(0.0,-0.108))/vec2(1.5,1.0))-0.010,pf));   // tiny nose
    vec2 g=vec2(z,h.y+0.165)/vec2(0.042,0.034);
    float open=smoothstep(0.35,0.6,uChew);
    c=mix(c,vec3(0.800,0.330,0.330),inside(max((length(g)-1.0)*0.036,h.y+0.158),pf)*open);
    ink=max(ink,inside(max(abs(h.y+0.172-4.2*z*z)-0.0075,z-0.052),pf)*(1.0-open));
    // side-parted fringe in soft locks
    float part=h.z-0.075, fr=0.170-0.46*abs(part)+0.024*abs(sin(part*24.0));
    float hair=max(fr,-0.05)-h.y;
    ink*=1.0-inside(hair,pf);
    c=mix(c,HAIR,inside(hair,pf));
    c=mix(c,HAIR*1.35,inside(max(abs(h.y-fr-0.045)-0.008,abs(abs(part)-0.09)-0.035),pf)*0.8);
    ink=max(ink,inside(abs(hair)-0.0045,pf)*0.65);
  }

  c=mix(c,INK,ink);
  vec3 dark=id<0.5?vec3(0.835,0.850,0.925):id>3.5?vec3(0.955,0.830,0.820):vec3(0.860,0.800,0.790);
  c*=mix(dark,vec3(1.0),smoothstep(-0.10,0.24,dif));
  if(id>1.5 && id<3.5){ float g=pow(max(dot(nv,normalize(vec3(-0.35,0.60,0.80))),0.0),40.0); c=mix(c,vec3(1.0),g*0.6); }
  return clamp(c,0.0,1.0);
}

vec4 pixel(vec2 at){
  vec2 v=(at-0.5*uRes)/uPxu+uCenter;
  float px=1.0/uPxu;
  vec2 g=(v-uShadow.xy)/vec2(uShadow.z,uShadow.z*0.27);
  vec4 o=vec4(vec3(0.16,0.10,0.18),1.0)*uShadow.w*(1.0-smoothstep(0.35,1.15,length(g)));

  mat3 T=transpose(uM);
  vec3 ro=T*vec3(v,3.0)+uC, rd=T*vec3(0.0,0.0,-1.0);
  // Skip pixels that cannot reach the child.
  vec3 mid=mix(uB,uH,0.45); float R=1.36;
  vec3 oc=ro-mid; float b=dot(oc,rd), disc=b*b-dot(oc,oc)+R*R;
  if(disc<0.0) return o*uAlpha;
  float t=max(-b-sqrt(disc),0.0), tEnd=-b+sqrt(disc);
  float best=1e3, bt=t, lastD=1e3, nearD=1e3, nearT=0.0, line=0.0; bool hit=false;
  float lw=max(0.017,px*0.75);
  for(int i=0;i<64;i++){
    float d=map(ro+rd*t).x;
    if(d<best){ best=d; bt=t; }
    // The ray just slipped past a nearer part: remember it, it becomes a drawn line if something is behind.
    if(d>lastD && lastD<lw*2.0 && lastD<nearD){ nearD=lastD; nearT=t; }
    lastD=d;
    if(d<0.0022){ hit=true; break; }
    t+=max(d*0.90,0.004);
    if(t>tEnd) break;
  }
  if(hit && nearD<1.0 && t-nearT>0.045) line=1.0-smoothstep(lw*0.55,lw*0.55+px,nearD);

  // white sticker edge with a thin soft rim, so it also reads on white pages
  float iw=max(0.021,px*0.95), w=iw+max(0.050,px*1.9);
  float dd=hit?0.0:best;
  float halo=0.34*(1.0-smoothstep(w,w+max(0.050,px*2.0),dd));
  o=vec4(vec3(0.30,0.20,0.24),1.0)*halo+o*(1.0-halo);
  float rim=1.0-smoothstep(w-px*0.6,w+px*0.6,dd);
  o=vec4(vec3(1.0,0.995,0.985),1.0)*rim+o*(1.0-rim);
  float il=1.0-smoothstep(iw-px*0.6,iw+px*0.6,dd);                          // ink outline
  o=vec4(INK,1.0)*il+o*(1.0-il);
  float cov=hit?1.0:(1.0-smoothstep(0.0,px,best));
  if(cov>0.0){
    vec3 s=shade(ro+rd*(hit?t:bt),px*0.8);
    s=mix(s,INK,line*0.85);
    o=vec4(s,1.0)*cov+o*(1.0-cov);
  }
  return o*uAlpha;
}
void main(){
  vec4 c=pixel(gl_FragCoord.xy);
  // Smooth only the pixels where colours change.
  vec3 e=fwidth(c.rgb);
  if(max(e.x,max(e.y,e.z))>0.07){
    vec4 s=vec4(0.0);
    for(int i=min(0,int(uRes.x));i<4;i++){
      vec2 o=i==0?vec2(-0.125,-0.375):i==1?vec2(0.375,-0.125):i==2?vec2(-0.375,0.125):vec2(0.125,0.375);
      s+=pixel(gl_FragCoord.xy+o);
    }
    c=s*0.25;
  }
  frag=c;
}
