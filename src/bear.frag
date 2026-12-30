#version 330
// An old stuffed bear in the spirit of 1920s pen-and-ink book illustration, with a red heart sewn on.
// A real 3D distance field, coloured flat, with ink lines and a white sticker edge.
// Model space: +x = nose, +y = up, +z = the bear's right side.
out vec4 frag;

uniform vec2  uRes;
uniform float uPxu;
uniform vec2  uCenter;
uniform mat3  uM;
uniform vec3  uC;
uniform vec3  uB;              // middle of the belly
uniform float uBP;             // body pitch
uniform vec3  uH;
uniform mat3  uHM;
uniform vec4  uEar;            // x, y = twitch of each ear
uniform vec3  uSh[2], uFp[2];  // shoulders, hands
uniform vec3  uHip[2], uBp[2]; // hips, feet
uniform float uOpen, uHappy, uChew, uPulse;
uniform vec3  uEye;
uniform vec4  uCarrot;         // honey pot: xyz, amount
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
const vec3 SKULL = vec3(0.350,0.340,0.375);

// pear: big low tummy, narrow shoulders
float torso(vec3 q){ return smin(ell(q-vec3(0.03,-0.03,0.0),vec3(0.455,0.440,0.450)), ell(q-vec3(-0.02,0.36,0.0),vec3(0.255,0.330,0.275)), 0.30); }

const float HEM = -0.145;
float neckline(vec3 q){ return q.y - (q.x>0.0 ? 0.405+abs(q.z)*1.15 : 0.60); }     // V-neck in front
float vest(vec3 q, float t){
  float rib=0.012*(1.0-smoothstep(HEM+0.060,HEM+0.075,q.y));
  return smax(smax(t-0.026-rib, HEM-q.y, 0.025), neckline(q), 0.025);
}

// 0 fur, 1 vest, 2 nose, 3 pot, 4 honey
vec2 map(vec3 p){
  vec3 q = rz(p-uB,-uBP);
  float to = torso(q), kn = vest(q,to);
  float fur = smin(to, length(q-vec3(-0.445,-0.20,0.0))-0.070, 0.05);
  for(int i=0;i<2;i++){
    float leg = smin(cone(p,uHip[i],uBp[i]+vec3(-0.02,0.04,0.0),0.185,0.140), ell(p-uBp[i]-vec3(0.045,0.0,0.0),vec3(0.185,0.112,0.135)), 0.08);
    fur = smin(fur, leg, 0.05);
    fur = smin(fur, cone(p,uSh[i],uFp[i],0.120,0.108), 0.035);
  }
  vec3 h = transpose(uHM)*(p-uH)/HS;
  vec3 m = vec3(h.xy,abs(h.z));
  float hd = ell(h,SKULL);
  hd = smin(hd, length(m-vec3(0.08,-0.13,0.150))-0.232, 0.12);
  hd = smin(hd, cone(h,vec3(0.14,-0.075,0.0),vec3(0.400,-0.105,0.0),0.205,0.127), 0.13);
  float side = h.z>0.0?uEar.x:uEar.y;
  vec3 e = rz(m-vec3(-0.055,0.285,0.245),side*0.35);
  float er = ell(e,vec3(0.070,0.118,0.118));
  er = smax(er, -ell(e-vec3(0.080,0.0,0.0),vec3(0.055,0.076,0.076)), 0.02);
  hd = smin(hd, er, 0.035);
  fur = smin(fur, hd*HS, 0.03);

  vec2 r = vec2(fur,0.0);
  if(kn<r.x) r=vec2(kn,1.0);
  float n = ell(h-vec3(0.515,-0.055,0.0),vec3(0.044,0.041,0.056))*HS;
  if(n<r.x) r=vec2(n,2.0);
  if(uCarrot.w>0.02){
    float k=uCarrot.w; vec3 c=(p-uCarrot.xyz)/k;
    float rad=length(c.xz);
    float jar=smax(ell(c,vec3(0.245,0.235,0.245)), abs(c.y)-0.185, 0.05);
    jar=min(jar, length(vec2(rad-0.185,c.y-0.185))-0.040);
    if(jar*k<r.x) r=vec2(jar*k,3.0);
    float a=atan(c.z,c.x);
    float drip=0.10+0.055*sin(a*4.0+0.6)+0.035*sin(a*7.0);
    float hon=max(ell(c,vec3(0.262,0.255,0.262)), 0.185-drip-c.y);
    hon=smax(hon, c.y-0.20, 0.02);
    hon=min(hon, ell(c-vec3(0.0,0.20,0.0),vec3(0.190,0.060,0.190)));
    if(hon*k<r.x) r=vec2(hon*k,4.0);
  }
  return r;
}
// Loops instead of repeated calls: the driver would otherwise copy the whole bear into the program again and again.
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

const vec3 FUR = vec3(0.905,0.695,0.410);
const vec3 WOOL = vec3(0.985,0.945,0.860);
const vec3 RED = vec3(0.820,0.180,0.200);
const vec3 INK = vec3(0.255,0.160,0.110);

vec3 shade(vec3 p, float px){
  vec4 pr = probe(p); float id = pr.w;
  vec3 nv = uM*pr.xyz;
  vec3 h = transpose(uHM)*(p-uH)/HS;
  vec3 q = rz(p-uB,-uBP);
  vec3 c = FUR; float ink=0.0;
  float dif=dot(nv,normalize(vec3(-0.40,0.72,0.57)));
  if(id<0.5){
    float dHead=min(ell(h,SKULL), cone(h,vec3(0.14,-0.075,0.0),vec3(0.400,-0.105,0.0),0.205,0.127));
    if(dHead<0.09 && h.y>-0.36){
      float z=abs(h.z);
      vec2 e=(vec2(z,h.y)-vec2(0.243,0.288))/0.074;
      if(h.x>-0.08 && h.x<0.12 && h.y>0.19) c=mix(c,FUR*vec3(0.80,0.70,0.62),inside((length(e)-1.0)*0.074,px)*smoothstep(0.004,0.016,ell(h,SKULL)));
      if(h.x>0.12 && dHead<0.050){
        // eyes: plain black beads, low and close to the snout
        vec2 u=vec2(z-0.158,h.y-0.062)/vec2(0.036,0.044); float pe=px/0.040;
        if(uOpen>0.30){
          vec2 g=vec2(u.x,u.y/mix(0.35,1.0,uOpen));
          c=mix(c,INK*0.45,inside(length(g)-1.0,pe));
          c=mix(c,vec3(1.0),inside(length(g-vec2(h.z>0.0?0.32:-0.32,0.36))-0.26,pe)*0.9);
        } else {
          float s=uHappy>0.5?1.0:-1.0; vec2 g=vec2(u.x*0.62,u.y*0.62*s+0.55);
          ink=max(ink,inside(max(abs(length(g)-1.0)-0.20,0.30-g.y),pe*0.62));
        }
        vec2 bl=(vec2(z,h.y)-vec2(0.235,-0.045))/vec2(0.062,0.042);
        c=mix(c,vec3(0.930,0.480,0.340),(1.0-smoothstep(0.35,1.15,length(bl)))*0.45);
        // eyebrow: one short stroke
        vec2 b=vec2(z-0.165,h.y-0.170+0.42*(z-0.165));
        ink=max(ink,inside(max(abs(b.y)-0.0065,abs(b.x)-0.024),px)*0.55);
      }
      if(h.x>0.30 && h.y<-0.08){
        float stem=max(z-0.0075,-0.158-h.y)+step(h.x,0.42);
        float smile=max(abs(h.y+0.168-3.0*z*z)-0.0080, z-0.088);
        ink=max(ink,max(inside(stem,px),inside(smile,px)));
        vec2 g=vec2(z,h.y+0.185)/vec2(0.045,0.032);
        c=mix(c,vec3(0.80,0.36,0.34),inside((length(g)-1.0)*0.035,px)*smoothstep(0.35,0.6,uChew));
      }
    }
    // loose pen hatching on the shadow side
    float w=(p.y*0.75+p.x*0.55-p.z*0.55)*9.5, n=sin(p.y*17.0+floor(w)*2.4)*sin(p.x*9.0+p.z*11.0+floor(w)*1.7);
    float hatch=(1.0-smoothstep(0.055,0.055+px*9.5,abs(fract(w)-0.5)))*smoothstep(0.10,0.30,n+0.25);
    c=mix(c,INK,hatch*0.30*(1.0-smoothstep(-0.10,0.35,dif)));
  } else if(id<1.5){
    // cream hand-knit: rows of little V stitches, ribbed edges
    c=WOOL;
    float a=atan(q.z,q.x)*0.44;
    vec2 k=vec2(a/0.052, q.y/0.043); k.y+=abs(fract(k.x)-0.5)*1.1;
    float st=1.0-smoothstep(0.08,0.08+px*20.0,abs(fract(k.y)-0.5));
    float edge=max(1.0-smoothstep(HEM+0.062,HEM+0.070,q.y), smoothstep(-0.052,-0.044,neckline(q)));
    float ribs=1.0-smoothstep(0.10,0.10+px*20.0,abs(fract(a/0.034)-0.5));
    c=mix(c,c*vec3(0.86,0.80,0.72),mix(st*0.55,0.30+ribs*0.55,edge));
    vec2 o=vec2(-a,q.y-0.180); float s=0.200*(1.0+0.22*uPulse), d=q.x>0.0?heart(o/s)*s:1.0;
    c=mix(c,RED,inside(d,px));
    ink=inside(abs(d)-0.0065,px)*0.60;
    c=mix(c,vec3(1.0,0.90,0.80),inside(abs(d+0.022)-0.0048,px)*step(0.0,sin(atan(o.y,o.x)*16.0))*0.9);
    float lt=q.x>0.0?letters(o/1.14)*1.14:1.0;
    c=mix(c,RED,inside(lt,px)); ink=max(ink,inside(abs(lt)-0.0045,px)*0.45);
  } else if(id<2.5) c=INK*0.8;
  else if(id<3.5){ c=vec3(0.780,0.560,0.400)*1.05; vec3 k=(p-uCarrot.xyz)/max(uCarrot.w,0.01); c=mix(c,vec3(0.96,0.92,0.82),inside(abs(k.y+0.065)-0.052,px)); }
  else c=vec3(1.0,0.760,0.200);

  c=mix(c,INK,ink);
  c*=mix(vec3(0.880,0.810,0.770),vec3(1.0),smoothstep(-0.12,0.20,dif));      // one step of watercolour shade
  c=mix(c,c*vec3(1.06,1.07,1.12),smoothstep(0.75,0.95,dif));
  if(id>1.5){ float g=pow(max(dot(nv,normalize(vec3(-0.35,0.60,0.80))),0.0),40.0); c=mix(c,vec3(1.0),g*0.6); }
  return clamp(c,0.0,1.0);
}

vec4 pixel(vec2 at){
  vec2 v=(at-0.5*uRes)/uPxu+uCenter;
  float px=1.0/uPxu;
  vec2 g=(v-uShadow.xy)/vec2(uShadow.z,uShadow.z*0.27);
  vec4 o=vec4(vec3(0.16,0.10,0.18),1.0)*uShadow.w*(1.0-smoothstep(0.35,1.15,length(g)));

  mat3 T=transpose(uM);
  vec3 ro=T*vec3(v,3.0)+uC, rd=T*vec3(0.0,0.0,-1.0);
  // Skip pixels that cannot reach the bear.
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
