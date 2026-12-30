#version 330
// A little white dog, fluffy like cotton, with a red bandana.
// A real 3D distance field, coloured flat, with ink lines and a white sticker edge.
// Model space: +x = nose, +y = up, +z = the dog's right side.
out vec4 frag;

uniform vec2  uRes;
uniform float uPxu;
uniform vec2  uCenter;
uniform mat3  uM;
uniform vec3  uC;
uniform vec3  uB;              // chest
uniform vec3  uBR;             // rump
uniform vec3  uH;
uniform mat3  uHM;
uniform vec4  uEar;            // x, y = how far each ear flies up; z = tail swing, w = tail height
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

const vec3 SKULL = vec3(0.385,0.375,0.405);

// soft lumps, like cotton wool
float fluff(vec3 p){ return sin(p.x*10.5+0.6)*sin(p.y*10.0+1.9)*sin(p.z*10.5+1.57); }
float chest(vec3 p){ return ell(p-uB,vec3(0.300,0.305,0.290)); }
float knot(vec3 p){            // bandana: a ring round the neck and a triangle on the chest
  vec3 q=p-uB; vec3 n=normalize(uH-uB); float u=dot(q,n);
  float d=chest(p)-0.030;
  float ring=abs(u-0.205)-0.050;
  float tri=max(abs(q.z)-(q.y+0.175)*0.95, max(q.y-0.24,0.02-q.x));
  return max(d,min(ring,tri));
}

// 0 fur, 1 bandana, 2 nose, 3 biscuit
vec2 map(vec3 p){
  float body = smin(chest(p), ell(p-uBR,vec3(0.300,0.290,0.285)), 0.24);
  float fl = fluff(p-uBR);
  vec3 tb=uBR+vec3(-0.21,0.12,0.0), tm=tb+vec3(-0.15,0.05+0.16*uEar.w,0.10*uEar.z), tt=tb+vec3(-0.10-0.04*(1.0-uEar.w),0.02+0.36*uEar.w,0.24*uEar.z);
  float tail = smin(cone(p,tb,tm,0.075,0.105), length(p-tt)-0.125, 0.09);
  float fur = smin(body,tail,0.05)-0.032*fl;
  for(int i=0;i<2;i++){
    fur = smin(fur, smin(cone(p,uSh[i],uFp[i]+vec3(-0.02,0.03,0.0),0.120,0.098), ell(p-uFp[i]-vec3(0.030,0.0,0.0),vec3(0.128,0.088,0.105)), 0.05), 0.045);
    fur = smin(fur, smin(cone(p,uHip[i],uBp[i]+vec3(-0.02,0.03,0.0),0.165,0.100), ell(p-uBp[i]-vec3(0.035,0.0,0.0),vec3(0.138,0.088,0.108)), 0.05), 0.045);
  }
  vec3 h = transpose(uHM)*(p-uH);
  vec3 m = vec3(h.xy,abs(h.z));
  float hd = ell(h,SKULL)-0.018*fluff(h*0.95+vec3(0.0,0.35,0.0))*(1.0-smoothstep(0.02,0.16,h.x));
  hd = smin(hd, length(m-vec3(0.13,-0.150,0.170))-0.210, 0.12);
  hd = smin(hd, cone(h,vec3(0.16,-0.095,0.0),vec3(0.400,-0.120,0.0),0.190,0.112), 0.11);
  // a cotton cloud on top
  hd = smin(hd, length(h-vec3(0.09,0.325,0.0))-0.125, 0.035);
  hd = smin(hd, length(m-vec3(0.03,0.285,0.165))-0.125, 0.035);
  hd = smin(hd, length(m-vec3(-0.17,0.270,0.095))-0.135, 0.035);
  // ears hang from the top corners and swing outwards
  float a = 0.60+(h.z>0.0?uEar.x:uEar.y); vec3 e = m-vec3(-0.02,0.250,0.315);
  float ca=cos(a), sa=sin(a); e=vec3(e.x, ca*e.y-sa*e.z, sa*e.y+ca*e.z);
  float er = ell(e-vec3(0.0,-0.175,0.0),vec3(0.132,0.220,0.064));
  hd = min(smin(hd, er, 0.020), hd);
  fur = smin(fur, hd, 0.03);

  vec2 r = vec2(fur,0.0);
  float kn = knot(p); if(kn<r.x) r=vec2(kn,1.0);
  float n = ell(h-vec3(0.508,-0.062,0.0),vec3(0.046,0.043,0.060));
  if(n<r.x) r=vec2(n,2.0);
  if(uCarrot.w>0.02){
    float k=uCarrot.w; vec3 c=(p-uCarrot.xyz)/k; float z=abs(c.z);
    float bn=length(vec3(c.xy,max(z-0.17,0.0)))-0.050;
    bn=smin(bn, length(vec3(c.x,abs(c.y)-0.050,z-0.200))-0.064, 0.03);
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


const vec3 FUR = vec3(1.000,0.992,0.975);
const vec3 EAR = vec3(0.965,0.875,0.760);
const vec3 RED = vec3(0.830,0.190,0.210);
const vec3 INK = vec3(0.265,0.185,0.165);

vec3 shade(vec3 p, float px){
  vec4 pr = probe(p); float id = pr.w;
  vec3 nv = uM*pr.xyz;
  vec3 h = transpose(uHM)*(p-uH), q = p-uB;
  vec3 c = FUR; float ink=0.0;
  float dif=dot(nv,normalize(vec3(-0.40,0.72,0.57)));
  if(id<0.5){
    float dHead=min(ell(h,SKULL), cone(h,vec3(0.16,-0.095,0.0),vec3(0.400,-0.120,0.0),0.190,0.112)), z=abs(h.z);
    // ears are dipped in cream
    float a = 0.60+(h.z>0.0?uEar.x:uEar.y); vec3 e = vec3(h.xy,z)-vec3(-0.02,0.250,0.315); float ca=cos(a), sa=sin(a); e=vec3(e.x, ca*e.y-sa*e.z, sa*e.y+ca*e.z);
    if(ell(e-vec3(0.0,-0.175,0.0),vec3(0.132,0.220,0.064))<0.012) c=mix(c,EAR,smoothstep(-0.02,-0.16,e.y));
    else if(h.x>0.10 && dHead<0.055){
      vec2 u=vec2(z-0.180,h.y-0.045)/vec2(0.050,0.064); float pe=px/0.056;
      if(uOpen>0.30){
        vec2 g=vec2(u.x,u.y/mix(0.35,1.0,uOpen));
        c=mix(c,INK*0.40,inside(length(g)-1.0,pe));
        c=mix(c,vec3(1.0),inside(length(g-vec2(h.z>0.0?0.30:-0.30,0.36))-0.30,pe));
        c=mix(c,vec3(1.0),inside(length(g-vec2(h.z>0.0?-0.30:0.30,-0.40))-0.13,pe)*0.8);
      } else {
        float s=uHappy>0.5?1.0:-1.0; vec2 g=vec2(u.x*0.62,u.y*0.62*s+0.55);
        ink=max(ink,inside(max(abs(length(g)-1.0)-0.18,0.30-g.y),pe*0.62));
      }
      vec2 bl=(vec2(z,h.y)-vec2(0.265,-0.075))/vec2(0.066,0.043);
      c=mix(c,vec3(1.0,0.600,0.590),(1.0-smoothstep(0.35,1.15,length(bl)))*0.55);
    }
    if(h.x>0.30 && h.y<-0.09 && dHead<0.055){
      float stem=max(z-0.0070,-0.158-h.y)+step(h.x,0.40);
      float smile=max(abs(h.y+0.158+0.027*sin(z*35.0))-0.0085, z-0.088);        // a soft "w"
      ink=max(ink,max(inside(stem,px),inside(smile,px)));
      vec2 g=vec2(z,h.y+0.205)/vec2(0.040,0.042);
      c=mix(c,vec3(0.960,0.500,0.510),inside((length(g)-1.0)*0.038,px)*smoothstep(0.35,0.6,uChew)*(1.0-ink));
    }
    // a few pen curls in the wool, on the shadow side
    if(dHead>0.12){
      float w=fluff(p-uBR); float curl=(1.0-smoothstep(0.05,0.05+px*9.0,abs(w-0.42)))*step(0.0,sin(p.x*13.0+p.y*9.0));
      ink=max(ink,curl*0.22*(1.0-smoothstep(0.10,0.55,dif)));
    }
  } else if(id<1.5){
    c=RED; float t=chest(p);
    float hem=max(abs(q.z)-(q.y+0.175)*0.95,-1.0);
    float st=inside(abs(hem+0.040)-0.0055,px)*step(0.0,sin(q.y*75.0))*step(q.y,0.12);
    c=mix(c,vec3(1.0,0.90,0.82),st*0.85);
    float s=0.135*(1.0+0.25*uPulse); float d=q.x>0.0?heart(vec2(-q.z,q.y-0.015)/s)*s:1.0;
    c=mix(c,vec3(1.0,0.965,0.920),inside(d,px));
  } else if(id<2.5) c=INK*0.75;
  else { c=vec3(0.930,0.700,0.400); vec3 k=(p-uCarrot.xyz)/max(uCarrot.w,0.01); c=mix(c,c*0.80,inside(length(vec2(abs(k.z)-0.07,k.y))-0.014,px)); }

  c=mix(c,INK,ink);
  c*=mix(id<0.5?vec3(0.835,0.850,0.925):vec3(0.860,0.800,0.790),vec3(1.0),smoothstep(-0.10,0.24,dif));   // cool shade keeps the white clean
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
  // Skip pixels that cannot reach the dog.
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
