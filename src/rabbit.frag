#version 330
// White Netherland Dwarf rabbit, ray-marched as one soft signed-distance shape.
// Model space: +x = nose, +y = up, +z = the rabbit's right side.
out vec4 frag;

uniform vec2  uRes;
uniform float uPxu;        // pixels per model unit
uniform vec2  uCenter;     // canvas centre in view units
uniform mat3  uM;          // model -> view
uniform vec3  uC;          // pivot (model)
uniform vec3  uB, uBR;     // body centre / radii
uniform float uBP;         // body pitch
uniform vec3  uH;          // head centre
uniform mat3  uHM;         // head -> model
uniform vec4  uEar;        // foldA, foldB, splayA, splayB
uniform vec3  uSh[2], uFp[2];   // shoulders, front paws
uniform vec3  uHip[2], uBp[2];  // hips, back paws
uniform float uOpen, uHappy, uChew;
uniform vec3  uEye;        // iris colour
uniform vec4  uCarrot;     // xyz, amount
uniform vec4  uShadow;     // view xy, half width, alpha
uniform float uOutline;    // outline width in pixels
uniform float uAlpha;

float ell(vec3 p, vec3 r){ float a=length(p/r), b=length(p/(r*r)); return a*(a-1.0)/max(b,1e-4); }
float smin(float a,float b,float k){ float h=max(k-abs(a-b),0.0)/k; return min(a,b)-h*h*k*0.25; }
float cone(vec3 p, vec3 a, vec3 b, float r1, float r2){
  vec3 ba=b-a; float h=clamp(dot(p-a,ba)/max(dot(ba,ba),1e-4),0.0,1.0);
  return length(p-a-ba*h)-mix(r1,r2,h);
}
vec3 rz(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(c*p.x-s*p.y, s*p.x+c*p.y, p.z); }
vec3 ry(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(c*p.x+s*p.z, p.y, -s*p.x+c*p.z); }
vec3 rx(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(p.x, c*p.y-s*p.z, s*p.y+c*p.z); }

vec3 earLocal(vec3 h, float side){
  float fold = side>0.0?uEar.x:uEar.y, splay = side>0.0?uEar.z:uEar.w;
  vec3 q = h - vec3(-0.07,0.47,0.22*side);
  q = rz(q,-fold);                 // fold > 0 lays the ear back
  q = rx(q,-splay*side);
  return ry(q, 0.55*side);
}
vec3 eyeLocal(vec3 h, float side){
  vec3 q = h - vec3(0.392,0.020,0.392*side);
  return ry(q, 0.80*side);         // +x = out of the eye
}
const vec3 EYE = vec3(0.050,0.152,0.132);

float fur(vec3 p){
  vec3 q = rz(p-uB,-uBP);
  float d = ell(q,uBR);
  d = smin(d, cone(p, uB+rz(vec3(0.22,0.05,0.0),uBP), uH+vec3(-0.05,-0.12,0.0), 0.34, 0.33), 0.16);
  for(int i=0;i<2;i++){
    float s = i==0?1.0:-1.0;
    d = smin(d, ell(rz(p-uHip[i],-uBP), vec3(0.30,0.29,0.17)), 0.10);
    float leg = cone(p,uHip[i]+vec3(-0.02,-0.08,0.0),uBp[i],0.14,0.10);
    leg = smin(leg, ell(p-uBp[i]-vec3(0.06,0.0,0.0), vec3(0.23,0.105,0.125)), 0.08);
    d = smin(d, leg, 0.07);
    d = smin(d, cone(p,uSh[i],uFp[i],0.155,0.135), 0.07);
  }
  vec3 tl = uB+rz(vec3(-uBR.x-0.04,0.12,0.0),uBP);
  d = smin(d, length(p-tl)-0.175, 0.03);
  vec3 h = transpose(uHM)*(p-uH);
  float hd = ell(h, vec3(0.575,0.545,0.60));
  hd = smin(hd, ell(h-vec3(0.42,-0.175,0.0), vec3(0.19,0.155,0.22)), 0.16);
  vec3 ck = vec3(h.xy, abs(h.z));
  hd = smin(hd, length(ck-vec3(0.20,-0.19,0.27))-(0.255+0.03*uChew), 0.14);
  for(int i=0;i<2;i++){
    float s = i==0?1.0:-1.0;
    vec3 e = earLocal(h,s);
    float ed = ell(e-vec3(0.0,0.17,0.0), vec3(0.088,0.275,0.155));
    ed = max(ed, -ell(e-vec3(0.108,0.20,0.0), vec3(0.070,0.19,0.095)));
    hd = smin(hd, ed, 0.06);
  }
  return smin(d, hd, 0.05);
}
// x = distance, y = material: 0 fur, 1 eye, 2 nose, 3 carrot, 4 leaves
vec2 map(vec3 p){
  vec2 r = vec2(fur(p),0.0);
  vec3 h = transpose(uHM)*(p-uH);
  float n = ell(h-vec3(0.605,-0.095,0.0), vec3(0.045,0.04,0.062));
  if(n<r.x) r=vec2(n,2.0);
  if(uCarrot.w>0.02){
    float k=uCarrot.w; vec3 c=(p-uCarrot.xyz)/k;
    float cd=cone(c,vec3(-0.14,0.10,0.0),vec3(0.26,-0.16,0.0),0.045,0.125)*k;
    if(cd<r.x) r=vec2(cd,3.0);
    float lf=min(cone(c,vec3(0.32,-0.2,0.0),vec3(0.52,-0.20,0.08),0.035,0.05),
                 cone(c,vec3(0.32,-0.2,0.0),vec3(0.44,-0.38,-0.06),0.035,0.05))*k;
    if(lf<r.x) r=vec2(lf,4.0);
  }
  return r;
}
vec3 normal(vec3 p){
  const vec2 e=vec2(1.0,-1.0)*0.006;
  return normalize(e.xyy*map(p+e.xyy).x+e.yyx*map(p+e.yyx).x+e.yxy*map(p+e.yxy).x+e.xxx*map(p+e.xxx).x);
}
float line(float d,float w){ return 1.0-smoothstep(w*0.5,w*0.5+0.022,abs(d)); }

vec3 shade(vec3 p){
  float id = map(p).y;
  vec3 n = normal(p), nv = uM*n;
  vec3 L = normalize(vec3(-0.42,0.80,0.58));
  float dif = clamp(dot(nv,L)*0.62+0.38,0.0,1.0);
  float ao = clamp(0.35+0.65*map(p+n*0.11).x/0.11,0.0,1.0)*clamp(0.5+0.5*map(p+n*0.26).x/0.26,0.0,1.0);
  vec3 h = transpose(uHM)*(p-uH);
  vec3 hn = transpose(uHM)*n;
  vec3 col = vec3(1.0,0.985,0.970);
  float ink = 0.0;

  if(id<0.5){
    // inner ears
    for(int i=0;i<2;i++){
      vec3 e = earLocal(h, i==0?1.0:-1.0);
      float in_ = 1.0-smoothstep(0.65,1.05,length((e.yz-vec2(0.19,0.0))/vec2(0.215,0.108)));
      in_ *= smoothstep(-0.03,0.02,e.x)*smoothstep(-0.04,0.05,e.y)*smoothstep(0.40,0.50,h.y);
      col = mix(col, vec3(1.0,0.70,0.735), in_*0.85);
    }
    // blush
    vec2 b = (vec2(h.y,abs(h.z))-vec2(-0.165,0.375))/vec2(0.085,0.125);
    col = mix(col, vec3(1.0,0.66,0.70), exp(-dot(b,b)*1.3)*0.62*step(0.05,h.x));
    // mouth: a small "w" under the nose
    if(h.x>0.35){
      float z=abs(h.z);
      float stem = line(h.z,0.012)*step(-0.205,h.y)*step(h.y,-0.10);
      float curve = line(h.y+0.205+0.045*sin(clamp(z/0.105,0.0,1.0)*3.1416),0.012)*step(z,0.115);
      ink = max(stem,curve)*0.75;
    }
    // toes
    for(int i=0;i<2;i++){
      vec3 q=p-uFp[i];
      if(length(q)<0.17 && q.x>0.055) ink=max(ink, line(abs(q.z)-0.045,0.004)*0.28*step(q.y,0.06));
    }
  }
  vec3 shadowTint = vec3(0.665,0.655,0.775);
  vec3 lit = mix(shadowTint, vec3(1.0), smoothstep(0.05,0.80,dif*mix(0.55,1.0,ao)));
  vec3 c = col*lit;
  c = mix(c, vec3(0.36,0.25,0.29), ink);
  c += vec3(0.05,0.05,0.07)*pow(1.0-clamp(nv.z,0.0,1.0),3.0);

  vec3 eq = eyeLocal(h, h.z>0.0?1.0:-1.0);
  float eyeR = length(eq.zy/EYE.zy);
  if(id<0.5 && h.x>0.0 && abs(eq.x)<0.16 && eyeR<1.35 && ell(h, vec3(0.575,0.545,0.60))<0.10){
    vec3 base = c;
    vec3 e = eyeLocal(h, h.z>0.0?1.0:-1.0);
    vec2 u = e.zy/EYE.zy;
    float r = length(u);
    vec3 dark = vec3(0.055,0.035,0.045);
    vec3 eye = mix(dark, uEye, (1.0-smoothstep(-0.95,0.25,u.y))*0.75+0.30);
    eye = mix(dark, eye, smoothstep(0.42,0.60,length(u-vec2(0.0,0.05))));
    eye = mix(eye, dark, smoothstep(0.80,0.98,r));
    // catch-lights stay on the viewer's upper left
    float g1 = 1.0-smoothstep(0.24,0.34,length(u-vec2(-0.22,0.36)));
    float g2 = 1.0-smoothstep(0.10,0.19,length(u-vec2(0.30,-0.34)));
    eye = mix(eye, vec3(1.0), max(g1,g2*0.8));
    float bend = mix(0.42,-0.75,uHappy);
    float lid = mix(-0.22,1.25,uOpen) + bend*(u.x*u.x-0.35)*pow(1.0-uOpen,3.0);
    float closed = smoothstep(-0.06,0.06,u.y-lid);
    vec3 skin = base;
    vec3 under = uOpen>0.12 ? eye : skin;
    c = mix(under, skin, closed);
    float edge = 1.0-smoothstep(0.10,0.22,abs(u.y-lid));
    c = mix(c, vec3(0.20,0.12,0.15), edge*smoothstep(0.98,0.80,abs(u.x))*(1.0-smoothstep(0.85,1.0,uOpen)));
    c = mix(c, base, smoothstep(0.95,1.08,r));
  } else if(id>1.5 && id<2.5){
    c = vec3(1.0,0.56,0.62)*mix(0.80,1.08,dif);
  } else if(id>2.5 && id<3.5){
    vec3 q=(p-uCarrot.xyz)/max(uCarrot.w,0.01);
    float a=dot(q,normalize(vec3(0.40,-0.26,0.0)));
    c = vec3(1.0,0.55,0.20)*mix(0.72,1.08,dif)*(1.0-0.13*smoothstep(0.6,0.95,sin(a*42.0)));
  } else if(id>3.5){
    c = vec3(0.45,0.74,0.36)*mix(0.70,1.12,dif);
  }
  return clamp(c,0.0,1.0);
}

void main(){
  vec2 v = (gl_FragCoord.xy-0.5*uRes)/uPxu + uCenter;
  mat3 T = transpose(uM);
  vec3 ro = T*vec3(v,3.0)+uC, rd = T*vec3(0.0,0.0,-1.0);
  float px = 1.0/uPxu, t=0.0, best=1e3, bt=0.0;
  bool hit=false;
  for(int i=0;i<56;i++){
    float d=map(ro+rd*t).x;
    if(d<best){ best=d; bt=t; }
    if(d<0.0025){ hit=true; break; }
    t+=d*0.88;
    if(t>6.0) break;
  }
  vec4 o=vec4(0.0);
  // contact shadow
  vec2 g=(v-uShadow.xy)/vec2(uShadow.z,uShadow.z*0.24);
  o = vec4(vec3(0.16,0.12,0.24),1.0)*uShadow.w*exp(-dot(g,g)*1.7);
  // soft outline keeps a white rabbit readable on white pages
  float w=uOutline*px;
  float ol = hit?1.0:(1.0-smoothstep(w-px*0.5,w+px*0.7,best));
  vec4 oc=vec4(0.43,0.36,0.44,1.0)*ol*0.88;
  o = oc+o*(1.0-oc.a);
  float cov = hit?1.0:(1.0-smoothstep(0.0,px,best));
  if(cov>0.0){ vec4 b=vec4(shade(ro+rd*bt),1.0)*cov; o=b+o*(1.0-cov); }
  frag = o*uAlpha;
}
