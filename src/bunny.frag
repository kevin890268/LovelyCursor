#version 330
// Snowball: a black and white Netherland Dwarf: big round head, tiny ears, short face, hardly any legs.
// A real 3D distance field, coloured flat, with ink lines and a white sticker edge.
// Model space: +x = nose, +y = up, +z = the rabbit's right side.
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
uniform vec4  uEar;            // x, y = how far each ear folds back; z = tail swing, w = tail height
uniform vec3  uSh[2], uFp[2];  // shoulders, hands
uniform vec3  uHip[2], uBp[2]; // hips, feet
uniform float uOpen, uHappy, uChew, uPulse;
uniform vec3  uEye;
uniform vec4  uCarrot;         // carrot: xyz, amount
uniform vec4  uShadow;
uniform float uAlpha;

float ell(vec3 p, vec3 r){ float a=length(p/r), b=length(p/(r*r)); return a*(a-1.0)/max(b,1e-4); }
float smin(float a,float b,float k){ float h=max(k-abs(a-b),0.0)/k; return min(a,b)-h*h*k*0.25; }
float smax(float a,float b,float k){ return -smin(-a,-b,k); }
float cone(vec3 p, vec3 a, vec3 b, float r1, float r2){
  vec3 ba=b-a; float h=clamp(dot(p-a,ba)/max(dot(ba,ba),1e-4),0.0,1.0);
  return length(p-a-ba*h)-mix(r1,r2,h);
}

const float HS = 1.13;                                  // head size
const vec3 SKULL = vec3(0.385,0.365,0.415);
float fluff(vec3 p){ return sin(p.x*10.5+0.6)*sin(p.y*10.0+1.9)*sin(p.z*10.5+1.57); }   // soft lumps of wool
float blade(vec3 p, vec2 a, vec2 b, float ra, float rb, float h){                       // flat, with a rounded rim and true distances
  float d=cone(vec3(p.xy,0.0),vec3(a,0.0),vec3(b,0.0),ra,rb);
  vec2 w=vec2(d+h,abs(p.z)); return length(max(w,0.0))+min(w.x,0.0)*step(w.y,0.0)-h;
}
// short upright ears: they lean back and a little apart, and fold down behind the head
vec3 earAt(vec3 h){
  float f=h.z>0.0?uEar.x:uEar.y, b=0.16+0.62*f, o=0.24+0.22*f;
  vec3 e=vec3(h.xy,abs(h.z))-vec3(-0.050,0.275,0.180);
  float c=cos(b), s=sin(b); e=vec3(c*e.x+s*e.y, -s*e.x+c*e.y, e.z);
  c=cos(o); s=sin(o); e=vec3(e.x, c*e.y+s*e.z, -s*e.y+c*e.z);
  return vec3(e.z,e.y,e.x);
}
float face(vec3 h){ return smin(ell(h,SKULL), ell(vec3(h.xy,abs(h.z))-vec3(0.250,-0.110,0.080),vec3(0.135,0.118,0.135)), 0.13); }

// 0 fur, 2 nose, 3 carrot, 4 leaves
vec2 map(vec3 p){
  float fur = smin(ell(p-uB,vec3(0.369,0.352,0.391)), ell(p-uBR,vec3(0.413,0.363,0.424)), 0.28);
  fur = smin(fur, length(p-uB-vec3(0.187,0.082,0.0))-0.193, 0.12);                        // chest wool
  fur = smin(fur, length(p-uBR-vec3(-0.408,0.094+0.05*uEar.w,0.05*uEar.z))-0.136, 0.035)-0.016*fluff(p-uBR);
  // head and body are one soft shape; the paws are added after, so they stay apart from the face
  vec3 h = transpose(uHM)*(p-uH)/HS, m = vec3(h.xy,abs(h.z));
  float hd = smin(face(h), length(m-vec3(0.10,-0.140,0.200))-0.205, 0.12);
  hd = smin(hd, blade(earAt(h),vec2(0.0),vec2(0.0,0.205),0.088,0.076,0.050), 0.050);
  hd = smin(hd, length(h-vec3(0.080,0.330,0.0))-0.065, 0.060);                            // a tuft between the ears
  fur = smin(fur, hd*HS, 0.30);
  for(int i=0;i<2;i++){
    fur = smin(fur, smin(cone(p,uSh[i],uFp[i]+vec3(-0.02,0.03,0.0),0.105,0.078), ell(p-uFp[i]-vec3(0.020,0.0,0.0),vec3(0.100,0.074,0.088)), 0.05), 0.045);
    fur = smin(fur, smin(cone(p,uHip[i],uBp[i]+vec3(-0.04,0.05,0.0),0.170,0.095), ell(p-uBp[i]-vec3(0.055,0.0,0.0),vec3(0.150,0.076,0.100)), 0.05), 0.11);
  }

  vec2 r = vec2(fur,0.0);
  float n = ell(h-vec3(0.392,-0.055+0.010*uPulse,0.0),vec3(0.028,0.024,0.036))*HS;
  if(n<r.x) r=vec2(n,2.0);
  if(uCarrot.w>0.02){
    float k=uCarrot.w; vec3 c=(p-uCarrot.xyz)/k;
    float ca=cone(c,vec3(0.0,0.075,0.0),vec3(0.0,-0.170,0.0),0.080,0.034);
    if(ca*k<r.x) r=vec2(ca*k,3.0);
    vec3 l=vec3(c.x,c.y,abs(c.z)); float lf=min(cone(l,vec3(0.0,0.140,0.0),vec3(0.0,0.225,0.085),0.026,0.040), cone(c,vec3(0.0,0.140,0.0),vec3(-0.02,0.265,0.0),0.026,0.040));
    if(lf*k<r.x) r=vec2(lf*k,4.0);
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
const vec3 FUR = vec3(1.000,0.994,0.982);
const vec3 CREAM = vec3(1.000,0.950,0.865);
const vec3 BLACK = vec3(0.265,0.245,0.285);              // charcoal, so the black outline still shows
const vec3 PINK = vec3(0.985,0.735,0.690);
const vec3 INK = vec3(0.085,0.070,0.085);

// how black the coat is here: ears, a patch round each eye, and the back; blaze, chest, paws and tail stay white
float coat(vec3 p, vec3 h, vec3 e, float dHead){
  float s=0.018, z=abs(h.z);
  float wob=0.012*sin(h.y*19.0+1.0)+0.010*sin(h.x*23.0);
  float eye=smax(0.158-z+wob, -0.050-0.30*max(0.30-h.x,0.0)-h.y+wob, 0.06);
  float ear=max(cone(vec3(e.xy,0.0),vec3(0.0,0.02,0.0),vec3(0.0,0.205,0.0),0.100,0.090),max(abs(e.z)-0.10,0.012-e.y));
  float head=(1.0-smoothstep(-s,s,eye))*(1.0-smoothstep(0.05,0.09,dHead));
  vec3 r=p-uBR; float back=r.x+0.28*r.y-0.050+0.018*sin(r.y*17.0)+0.014*sin(r.z*15.0);
  float paws=min(min(length(p-uBp[0]),length(p-uBp[1])),min(length(p-uFp[0]),length(p-uFp[1])))-0.175;
  float tail=length(r-vec3(-0.408,0.094+0.05*uEar.w,0.05*uEar.z))-0.165;
  float body=(1.0-smoothstep(-s,s,back))*smoothstep(-s,s,min(paws,tail))*smoothstep(0.07,0.11,dHead);
  return max(max(head,body),1.0-smoothstep(-0.012,0.012,ear));
}

vec3 shade(vec3 p, float px){
  vec4 pr = probe(p); float id = pr.w;
  vec3 nv = uM*pr.xyz, h = transpose(uHM)*(p-uH)/HS, q = p-uB;
  vec3 c = FUR; float ink=0.0, z=abs(h.z);
  float dif=dot(nv,normalize(vec3(-0.40,0.72,0.57)));
  if(id<0.5){
    float dHead=face(h); vec3 e=earAt(h);
    c=mix(c,CREAM,(1.0-smoothstep(0.05,0.36,length((q-vec3(0.30,0.03,0.0))*vec3(0.8,0.9,1.0))))*0.75*smoothstep(0.0,0.14,dHead));
    float dark=coat(p,h,e,dHead); c=mix(c,BLACK,dark);
    float in2=cone(vec3(e.xy,0.0),vec3(0.0,0.02,0.0),vec3(0.0,0.198,0.0),0.048,0.043);
    if(e.y>0.02 && dHead>0.02 && e.z>0.0) c=mix(c,PINK,inside(in2,px*1.5)*0.92);
    else if(h.x>0.10 && dHead<0.030){
      vec2 u=vec2(z-0.228,h.y-0.020)/vec2(0.051,0.060); float pe=px/0.056;
      if(uOpen>0.30){
        vec2 g=vec2(u.x,u.y/mix(0.35,1.0,uOpen));
        vec3 iris=mix(vec3(0.060,0.045,0.060),vec3(0.270,0.170,0.160),smoothstep(0.10,-0.95,g.y));   // black, with a faint warm glow
        c=mix(c,vec3(0.800,0.690,0.650),inside(length(g)-1.24,pe)*dark);                    // a pale rim, so the eye reads on black
        c=mix(c,iris,inside(length(g)-1.0,pe));
        c=mix(c,vec3(1.0),inside(length(g-vec2(h.z>0.0?0.30:-0.30,0.36))-0.30,pe));
        c=mix(c,vec3(1.0),inside(length(g-vec2(h.z>0.0?-0.30:0.30,-0.40))-0.12,pe)*0.8);
      } else {
        float s=uHappy>0.5?1.0:-1.0; vec2 g=vec2(u.x*0.62,u.y*0.62*s+0.55);
        float lid=inside(max(abs(length(g)-1.0)-0.18,0.30-g.y),pe*0.62);
        ink=max(ink,lid*(1.0-dark)); c=mix(c,vec3(0.960,0.900,0.880),lid*dark);
      }
      c=mix(c,vec3(1.0,0.620,0.610),(1.0-smoothstep(0.35,1.15,length((vec2(z,h.y)-vec2(0.280,-0.100))/vec2(0.060,0.038))))*0.60);
      if(h.x>0.25){
        float stem=max(z-0.0060,max(-0.118-h.y,h.y+0.060));
        float smile=max(abs(h.y+0.118+0.024*sin(min(z,0.075)*42.0))-0.0075, z-0.072);
        ink=max(ink,max(inside(stem,px),inside(smile,px)));
        vec2 g=vec2(z,h.y+0.158)/vec2(0.030,0.032);
        c=mix(c,vec3(0.950,0.500,0.510),inside((length(g)-1.0)*0.030,px)*smoothstep(0.35,0.6,uChew)*(1.0-ink));
      }
    }
  } else if(id<2.5) c=vec3(0.950,0.560,0.555);
  else if(id<3.5){
    c=vec3(0.990,0.590,0.240); vec3 k=(p-uCarrot.xyz)/max(uCarrot.w,0.01);
    float r=fract(k.y*11.0+0.3)-0.5; c=mix(c,c*0.84,inside(max(abs(r)*0.09-0.007,abs(k.z+0.03*sign(sin(floor(k.y*11.0+0.3)*2.0)))-0.026),px));
  } else c=vec3(0.480,0.720,0.380);

  c=mix(c,INK,ink);
  c*=id<0.5?mix(vec3(0.905,0.905,0.950),vec3(1.0),smoothstep(-0.55,0.20,dif)):mix(vec3(0.860,0.800,0.790),vec3(1.0),smoothstep(-0.10,0.24,dif));   // cool shade keeps the white clean
  if(id>1.5){ float g=pow(max(dot(nv,normalize(vec3(-0.35,0.60,0.80))),0.0),40.0); c=mix(c,vec3(1.0),g*0.5); }
  return clamp(c,0.0,1.0);
}

vec4 pixel(vec2 at){
  vec2 v=(at-0.5*uRes)/uPxu+uCenter;
  float px=1.0/uPxu;
  vec2 g=(v-uShadow.xy)/vec2(uShadow.z,uShadow.z*0.27);
  vec4 o=vec4(vec3(0.16,0.10,0.18),1.0)*uShadow.w*(1.0-smoothstep(0.35,1.15,length(g)));

  mat3 T=transpose(uM);
  vec3 ro=T*vec3(v,3.0)+uC, rd=T*vec3(0.0,0.0,-1.0);
  // Skip pixels that cannot reach the rabbit.
  vec3 mid=mix(uB,uH,0.45); float R=1.36;
  vec3 oc=ro-mid; float b=dot(oc,rd), disc=b*b-dot(oc,oc)+R*R;
  if(disc<0.0) return o*uAlpha;
  float t=max(-b-sqrt(disc),0.0), tEnd=-b+sqrt(disc);
  float best=1e3, bt=t, lastD=1e3, nearD=1e3, nearT=0.0, line=0.0; bool hit=false;
  float lw=max(0.028,px*1.0);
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
  if(hit && nearD<1.0) line=(1.0-smoothstep(lw*0.55,lw*0.55+px,nearD))*smoothstep(0.030,0.110,t-nearT);

  // white sticker edge with a thin soft rim, so it also reads on white pages
  float iw=max(0.050,px*1.7), w=iw+max(0.046,px*1.7);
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
