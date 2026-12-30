#version 330
// Bobo: a round baby whale shark, pale lilac with a sky of cream stars.
// A real 3D distance field, coloured flat, with ink lines and a white sticker edge.
// Model space: +x = nose, +y = up, +z = the shark's right side.
out vec4 frag;

uniform vec2  uRes;
uniform float uPxu;
uniform vec2  uCenter;
uniform mat3  uM;
uniform vec3  uC;
uniform vec3  uB;              // middle of the body
uniform vec3  uBR;             // x = which snack, y = how full the cheeks are
uniform float uBP;             // body pitch
uniform vec3  uH;
uniform mat3  uHM;
uniform vec4  uEar;            // z = tail swing, w = curled up
uniform vec3  uSh[2], uFp[2];  // shoulders, hands
uniform vec3  uHip[2], uBp[2]; // hips, feet
uniform float uOpen, uHappy, uChew, uPulse;
uniform vec3  uEye;
uniform vec4  uCarrot;         // snack: xyz, amount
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

vec3 ry(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(c*p.x+s*p.z, p.y, -s*p.x+c*p.z); }
vec3 local(vec3 p){ return transpose(uHM)*rz(p-uB,-uBP); }

// a flat fin with a rounded rim; keeps true distances, so the outline around it stays smooth
float blade(vec3 p, vec2 a, vec2 b, float ra, float rb, float h){
  float d=cone(vec3(p.xy,0.0),vec3(a,0.0),vec3(b,0.0),ra,rb);
  vec2 w=vec2(d+h,abs(p.z)); return length(max(w,0.0))+min(w.x,0.0)*step(w.y,0.0)-h;
}

// one plump drop: wide flat face in front, heavy tummy
float body(vec3 q){ return smin(ell(q-vec3(0.02,0.03,0.0),vec3(0.560,0.440,0.530)), ell(q-vec3(0.01,-0.13,0.0),vec3(0.570,0.430,0.590)), 0.22); }

// 0 skin, 2 fins, 3 snack, 4 icing
vec2 map(vec3 p){
  vec3 q = local(p);
  float d = smin(body(q), ell(vec3(q.xy,abs(q.z))-vec3(0.36,-0.075,0.335),vec3(0.13+0.075*uBR.y)), 0.09);
  // tail: two joints and a leaf-shaped fluke
  float sw=uEar.z, cu=uEar.w;
  vec3 a=vec3(-0.34,0.00,0.0), b=vec3(-0.66+0.10*cu,0.06,0.12*sw), c=vec3(-0.90+0.34*cu,0.15+0.10*cu,0.36*sw+0.20*cu);
  d = smin(d, cone(q,a,b,0.300,0.170), 0.16);
  d = smin(d, cone(q,b,c,0.165,0.080), 0.08);
  vec3 f=ry(q-c,0.9*sw+1.2*cu);
  float fin = blade(f,vec2(0.0,0.0),vec2(-0.120,0.190),0.095,0.070,0.050);
  fin = smin(fin, blade(f,vec2(0.0,0.0),vec2(-0.100,-0.140),0.090,0.066,0.050), 0.05);
  fin = min(fin, blade(q,vec2(-0.09,0.400),vec2(-0.185,0.535),0.150,0.080,0.056));           // back fin
  for(int i=0;i<2;i++) fin = min(fin, cone(p,uSh[i],uFp[i],0.130,0.102));
  float all = smin(d,fin,0.045);
  vec2 r = vec2(all, fin<d?2.0:0.0);
  if(uCarrot.w>0.02){
    float k=uCarrot.w; vec3 e=(p-uCarrot.xyz)/k; vec2 g=vec2(length(e.yz)-0.125,e.x);
    float ring=length(g)-0.066, ice=1e3; vec2 w;
    if(uBR.x<0.5) ice=max(length(g)-0.076, 0.012-e.x+0.012*sin(atan(e.z,e.y)*7.0));       // doughnut
    else {
      if(uBR.x<1.5) w=vec2(smax(sqrt(e.z*e.z+0.0030)*0.866+e.y*0.5,-e.y,0.075)-0.088, abs(e.x)-0.030);         // rice ball
      else if(uBR.x<2.5) w=vec2(max(length(e.yz-vec2(0.085,0.0))-0.170, e.y-0.045), abs(e.x)-0.015); // melon slice
      else w=vec2((length(e.xz)-0.105+0.30*e.y)*0.95, abs(e.y)-0.070);                      // pudding
      ring=length(max(w,0.0))+min(max(w.x,w.y),0.0)-(uBR.x<1.5?0.060:0.032);
    }
    if(ring*k<r.x) r=vec2(ring*k,3.0);
    if(ice*k<r.x) r=vec2(ice*k,4.0);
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



const vec3 SKIN = vec3(0.790,0.715,0.945);
const vec3 BELLY = vec3(1.000,0.970,0.935);
const vec3 STAR = vec3(1.000,0.975,0.800);
const vec3 INK = vec3(0.335,0.255,0.445);

float star(vec2 p){            // five soft points, about 1 unit wide
  float a=atan(p.x,p.y), r=length(p); return r-(0.36+0.13*cos(a*5.0));
}
vec3 shade(vec3 p, float px){
  vec4 pr = probe(p); float id = pr.w;
  vec3 nv = uM*pr.xyz, q = local(p);
  vec3 c = SKIN; float ink=0.0, z=abs(q.z);
  float dif=dot(nv,normalize(vec3(-0.40,0.72,0.57)));
  if(id<0.5){
    float edge=q.y+0.030+0.050*smoothstep(0.15,-0.70,q.x)-0.020*cos(q.z*9.0);
    float belly=inside(edge,px);
    // stars on the back, in staggered rows
    vec3 s=normalize(q*vec3(0.95,1.15,1.0)); vec2 g=vec2(atan(s.z,-s.x)*4.4, asin(clamp(s.y,-1.0,1.0))*4.4);
    float row=floor(g.y); g.x*=max(cos((row+0.5)/4.4),0.35); g.x+=0.5*mod(row,2.0); vec2 cell=vec2(floor(g.x),row), u=fract(g)-0.5;
    float h1=fract(sin(dot(cell,vec2(12.9,78.2)))*43758.5), size=mix(0.20,0.36,h1);
    u+=0.16*vec2(fract(h1*7.3)-0.5,fract(h1*3.7)-0.5);
    float face=smoothstep(0.22,0.30,q.x)*(1.0-smoothstep(0.20,0.27,q.y));
    float dots=h1>0.62?star(u/(size*1.35))*size*1.35:length(u)-size*0.55;
    c=mix(c,STAR,inside(dots,px*4.0)*(1.0-face)*smoothstep(0.02,0.05,edge)*step(-0.62,q.x)*0.95);
    c=mix(c,BELLY,belly);
    // three little gill strokes
    float gx=(q.x+0.055)/0.062; float gl=max(abs(fract(gx)-0.5)*0.062-0.0065, max(abs(q.x+0.055-0.093)-0.093, abs(q.y-0.075+0.10*(q.x))-0.062));
    if(z>0.30) ink=inside(gl,px)*0.55;
    if(q.x>0.18){
      vec2 v=vec2(z-0.262,q.y-0.070)/vec2(0.041,0.052); float pe=px/0.046;
      if(uOpen>0.30){
        vec2 e=vec2(v.x,v.y/mix(0.35,1.0,uOpen));
        c=mix(c,INK*0.45,inside(length(e)-1.0,pe));
        c=mix(c,vec3(1.0),inside(length(e-vec2(q.z>0.0?0.30:-0.30,0.36))-0.32,pe));
        c=mix(c,vec3(1.0),inside(length(e-vec2(q.z>0.0?-0.30:0.30,-0.40))-0.14,pe)*0.8);
      } else {
        float s=uHappy>0.5?1.0:-1.0; vec2 e=vec2(v.x*0.62,v.y*0.62*s+0.55);
        ink=max(ink,inside(max(abs(length(e)-1.0)-0.19,0.30-e.y),pe*0.62));
      }
      c=mix(c,vec3(1.0,0.560,0.560),(1.0-smoothstep(0.35,1.15,length((vec2(z,q.y)-vec2(0.335,-0.035))/vec2(0.060,0.040))))*0.65);
      // wide whale-shark smile
      float open=smoothstep(0.35,0.6,uChew), my=-0.030-0.050*(1.0-pow(z/0.175,2.0));
      ink=max(ink,inside(max(abs(q.y-my)-0.0085,z-0.175),px));
      float hole=max(max(q.y-my, my-0.072*(1.0-pow(z/0.115,2.0))-q.y), z-0.115);
      c=mix(c,vec3(0.720,0.260,0.330),inside(hole,px)*open);
      c=mix(c,vec3(1.0,0.560,0.560),inside(max(hole,length(vec2(z,q.y-my+0.085))-0.055),px)*open);
    }
  } else if(id<2.5) c=SKIN*0.93;
  else if(id<3.5){
    vec3 e=(p-uCarrot.xyz)/max(uCarrot.w,0.01);
    if(uBR.x<0.5) c=vec3(0.900,0.660,0.400);
    else if(uBR.x<1.5) c=mix(vec3(1.0,0.995,0.970),vec3(0.200,0.290,0.270),inside(max(abs(e.z)-0.058,e.y+0.010),px));
    else if(uBR.x<2.5){
      float r=length(e.yz-vec2(0.085,0.0));
      c=mix(vec3(0.330,0.660,0.420),vec3(0.960,0.990,0.850),inside(r-0.178,px)); c=mix(c,vec3(0.980,0.440,0.430),inside(r-0.155,px));
      vec2 k=vec2(abs(abs(e.z)-0.045)-0.040*step(0.0,e.y+0.025),e.y+0.022); c=mix(c,INK*0.6,inside(length(k*vec2(1.5,1.0))-0.015,px)*step(r,0.150));
    } else c=mix(vec3(1.000,0.860,0.480),vec3(0.560,0.300,0.170),inside(0.048+0.014*sin(atan(e.z,e.x)*5.0)-e.y,px));
  }
  else {
    c=vec3(1.000,0.660,0.730); vec3 e=(p-uCarrot.xyz)/max(uCarrot.w,0.01); float a=atan(e.z,e.y)*2.2; vec2 g=vec2(fract(a)-0.5,(length(e.yz)-0.125)*7.0-0.18*sin(floor(a)*2.4));
    float sp=max(abs(g.x)-0.10,abs(g.y)-0.24); c=mix(c,mod(floor(a),2.0)<1.0?vec3(1.0,0.97,0.75):vec3(0.62,0.72,0.98),inside(sp,px*4.0));
  }

  c=mix(c,INK,ink);
  c*=mix(vec3(0.885,0.850,0.945),vec3(1.0),smoothstep(-0.20,0.22,dif));
  c=mix(c,c*vec3(1.08,1.08,1.05)+0.02,smoothstep(0.75,0.95,dif));
  if(id<0.5||id>3.5){ float g=pow(max(dot(nv,normalize(vec3(-0.35,0.60,0.80))),0.0),60.0); c=mix(c,vec3(1.0),g*0.35); }
  return clamp(c,0.0,1.0);
}

vec4 pixel(vec2 at){
  vec2 v=(at-0.5*uRes)/uPxu+uCenter;
  float px=1.0/uPxu;
  vec2 g=(v-uShadow.xy)/vec2(uShadow.z,uShadow.z*0.27);
  vec4 o=vec4(vec3(0.16,0.10,0.18),1.0)*uShadow.w*(1.0-smoothstep(0.35,1.15,length(g)));

  mat3 T=transpose(uM);
  vec3 ro=T*vec3(v,3.0)+uC, rd=T*vec3(0.0,0.0,-1.0);
  // Skip pixels that cannot reach the shark.
  vec3 mid=uB; float R=1.36;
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
