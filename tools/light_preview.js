// Pictures of the torches' and headlamps' light, old cards against the new volume, without Unity: the maths is the
// game's own (Assets/Resources/Fx/Light/LightBeam.cginc, turned into GLSL), over a stand-in night set.
//   node tools/light_preview.js OUT_DIR      (needs playwright's chromium)
// The numbers in LAMPS mirror LightBeam.cs (Torch, Headlamp): keep the two the same.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const out = process.argv[2] || '.';
let core = fs.readFileSync(path.join(__dirname, '../Assets/Resources/Fx/Light/LightBeam.cginc'), 'utf8');
core = core.replace(/\bfloat([234])\b/g, 'vec$1').replace(/\bsaturate\b/g, 'sat').replace(/\blerp\b/g, 'mix').replace(/\bfrac\b/g, 'fract');

const cs = fs.readFileSync(path.join(__dirname, '../Assets/Scripts/Level/LightBeam.cs'), 'utf8');
const num = n => { const m = cs.match(new RegExp('\\b' + n + '\\s*=\\s*(-?[\\d.]+)f')); if (!m) throw new Error(n); return +m[1]; };
const T = { lens: num('TorchLens'), k: num('TorchSpread'), flat: 1, len: num('TorchLength'), hot: num('TorchHot'), pow: num('TorchPower'), lift: num('TorchLift'), sheen: num('TorchSheen') };
const H = { lens: num('HeadLens'), k: num('HeadSpread'), flat: num('HeadFlat'), len: num('HeadLength'), hot: num('HeadHot'), pow: num('HeadPower'), lift: num('HeadLift'), sheen: num('HeadSheen') };
const HD = num('HeadDip'), TD = 14;

const dirOf = (yaw, dip) => { const y = yaw * Math.PI / 180, d = dip * Math.PI / 180; return [Math.cos(y) * Math.cos(d), -Math.sin(d), Math.sin(y) * Math.cos(d)]; };
const torch = (x, z, yaw) => ({ p: [x, 1.0, z], d: dirOf(yaw, TD), old: 0 });
const car = s => ({ p: [2.37, 0.645, 0.6 * s], d: dirOf(0, HD), old: 1 });
const spec = n => { const m = cs.match(new RegExp('Lamp ' + n + ' = new Lamp\\(([^)]*)\\)')); const [lens, k, len, hot, pow] = m[1].split(',').map(parseFloat); return { lens, k, flat: 1, len, hot, pow, lift: 0, sheen: 0 }; };
const HE = { ...spec('Heli'), lift: num('HeliLift'), sheen: num('HeliSheen') };
const at = (p, d, w0, w1, len, tint) => ({ p, d: d.map(v => v / Math.hypot(...d)), old: 1, card: [w0, w1, len, tint] });
const turn = (yaw, up) => { const y = yaw * Math.PI / 180, u = up * Math.PI / 180; return [Math.cos(y) * Math.cos(u), Math.sin(u), Math.sin(y) * Math.cos(u)]; };
const SHOTS = {
  flood: { L: spec('Flood'), lamps: [at([0, 6.2, -1], [0, -1, 0.25], 0.6, 6.5, 7, 0.32)], men: [[-1.2, 0], [1.6, 0]], cam: [-5, 1.8, 9], look: [0, 2.6, 0], fov: 46, wall: -5 },
  wall_floods: { L: spec('WallFlood'), lamps: [at([-12, 17, -20], [0, -16, 14], 0.5, 9, 24, 0.24), at([10, 17, -20], [0, -16, 14], 0.5, 9, 24, 0.24)], men: [], cam: [-30, 6, 60], look: [0, 9, -10], fov: 30, wall: -22 },
  search: { L: spec('Search'), lamps: [at([10, 27, -40], turn(60, 58), 0.8, 16, 140, 0.29), at([-20, 36, -50], turn(115, 64), 0.8, 16, 140, 0.29)], men: [], cam: [-60, 4, 130], look: [0, 60, -20], fov: 46, wall: -60 },
  skylight: { L: spec('Skylight'), lamps: [at([-3, 9.5, 1.7 - 2.4], [0.25, -1, 0], 2.2, 2.2, 9.5, 0.44), at([3.5, 9.5, 1.7 - 2.4], [-0.25, -1, 0], 2.2, 2.2, 9.5, 0.44)], men: [[-0.5, 0.8], [2, 0.8]], cam: [0, 2.4, 14], look: [0, 4, 0], fov: 42, wall: -1.4 },
  heli: { L: HE, lamps: [at([22, 28, -2], [-14, -28, -6], 0.6, 7, 40, 1)], men: [], cam: [-12, 20, 42], look: [0, 6, -20], fov: 44, wall: -40 },
  torch_side: { L: T, lamps: [torch(-1.6, 0, 0)], men: [[-2.0, 0], [2.0, 0]], cam: [0.6, 1.6, 7.2], look: [0.6, 0.9, 0], fov: 32, wall: -5 },
  torch_two: { L: T, lamps: [torch(3.6, 0.3, 180), torch(4.6, -0.4, 180)], men: [[4.0, 0.3], [5.0, -0.4], [0.2, 0]], cam: [-2.0, 1.5, 3.4], look: [3.2, 0.9, 0], fov: 42, wall: -5 },
  car_front: { L: H, lamps: [car(1), car(-1)], car: 1, men: [[9, 0.4]], cam: [17, 1.9, 9], look: [5, 0.5, 0], fov: 36, wall: -12 },
  car_above: { L: H, lamps: [car(1), car(-1)], car: 1, men: [], cam: [-6, 16, 22], look: [9, 0, 0], fov: 44, wall: -60 },
  car_behind: { L: H, lamps: [car(1), car(-1)], car: 1, men: [[10, 0.4]], cam: [-30, 1.7, -1.2], look: [40, 3, 0], fov: 15, wall: -60 },
  car_pov: { L: H, lamps: [car(1), car(-1)], men: [[16, 1.5]], cam: [-0.2, 1.16, -0.37], look: [12, 0.7, -0.37], fov: 50, wall: -9 },
};

const frag = `#version 300 es
precision highp float; precision highp int; out vec4 O;
float sat(float x){return clamp(x,0.,1.);}
${core}
uniform vec2 R; uniform vec3 cam, look; uniform float fov, wallZ, isNew, isCar;
uniform vec3 lp[2], ld[2]; uniform int nl; uniform vec2 men[3]; uniform int nm;
uniform vec4 card; uniform vec4 shape; uniform float flatY, power, lift, sheen; uniform int oldKind;
float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5);}
float ns(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
float cap(vec3 ro,vec3 rd,vec3 a,vec3 b,float r){vec3 ba=b-a,oa=ro-a;float x=dot(ba,ba),y=dot(ba,rd),z=dot(ba,oa),w=dot(rd,oa),q=dot(oa,oa);
 float A=x-y*y,B=x*w-z*y,C=x*q-z*z-r*r*x,H=B*B-A*C;if(H>=0.){float t=(-B-sqrt(H))/A,s=z+t*y;if(s>0.&&s<x)return t;vec3 oc=s<=0.?oa:ro-b;B=dot(rd,oc);C=dot(oc,oc)-r*r;H=B*B-C;if(H>0.)return -B-sqrt(H);}return 1e9;}
float box(vec3 ro,vec3 rd,vec3 c,vec3 e){vec3 m=1./rd,n=m*(ro-c),k=abs(m)*e,a=-n-k,b=-n+k;float N=max(max(a.x,a.y),a.z),F=min(min(b.x,b.y),b.z);return N>F||F<0.?1e9:N;}
vec3 toLamp(vec3 v,vec3 f){vec3 r=normalize(cross(vec3(0,1,0),f)),u=cross(f,r);return vec3(dot(v,r),dot(v,u)/flatY,dot(v,f));}
float oldTex(vec2 uv){ // the old painted triangle
 if(oldKind==0){float v=uv.y,e=sat(1.-abs(uv.x-.5)/(.035+.43*v));return e*e*pow(1.-v,1.6);}
 float v=uv.y,hf=mix(.08,.5,v);return sat((hf-abs(uv.x-.5))/(hf*.6))*mix(1.,.15,v)*sat(v*8.);}
void main(){
 vec2 s=(gl_FragCoord.xy*2.-R)/R.y;vec3 f=normalize(look-cam),r=normalize(cross(f,vec3(0,1,0))),u=cross(r,f);
 vec3 rd=normalize(f+tan(fov*.5)*(s.x*r+s.y*u));float t=1e9;vec3 c=vec3(.035,.037,.042)*(1.+.6*max(rd.y,0.));
 float tf=-cam.y/rd.y;bool gnd=false;
 float tw=(wallZ-cam.z)/rd.z;if(tw>0.){vec3 p=cam+rd*tw;if(p.y<2.2+.1*ns(p.xx)){t=tw;float br=.07+.05*ns(p.xy*3.);if(fract(p.x*.8)<.04)br*=.5;c=vec3(br);}}
 if(tf>0.&&tf<t){t=tf;gnd=true;vec3 p=cam+rd*tf;float br=.085+.06*ns(p.xz*2.)+.05*ns(p.xz*9.)+.03*ns(p.xz*31.);
  if(oldKind==1&&abs(p.z)<4.){br*=.8;if(abs(p.z)<.07&&fract(p.x/3.)<.5)br=.34;if(abs(abs(p.z)-3.6)<.06)br=.3;}c=vec3(br)*exp(-tf*.012);}
 for(int i=0;i<nm;i++){vec3 m=vec3(men[i].x,0.,men[i].y);float q=min(cap(cam,rd,m+vec3(0,.6,0),m+vec3(0,1.05,0),.07),min(cap(cam,rd,m+vec3(0,1.3,0),m+vec3(0,1.31,0),.14),min(cap(cam,rd,m+vec3(-.14,.03,0),m+vec3(0,.6,0),.05),cap(cam,rd,m+vec3(.14,.03,0),m+vec3(0,.6,0),.05))));if(q<t){t=q;gnd=false;c=vec3(.012);}}
 if(isCar>.5){float q=min(box(cam,rd,vec3(0,.6,0),vec3(2.36,.36,.89)),box(cam,rd,vec3(-.4,1.15,0),vec3(1.2,.27,.75)));if(q<t){t=q;gnd=false;c=vec3(.05);}}
 vec3 col=vec3(.96,.96,.92);
 if(isNew>.5){
  if(gnd){vec3 p=cam+rd*t;float l=0.;for(int i=0;i<nl;i++){vec3 q=toLamp(p-lp[i],ld[i]);q.y*=flatY;vec3 n=toLamp(vec3(0,1,0),ld[i]);n.y*=flatY;l+=PoolLight(q,n,vec2(shape.y,shape.y*flatY),shape.z,shape.w);}
   c+=c*col*LightShoulder(l*lift);c+=(1.-c)*col*LightShoulder(l*sheen);}
  for(int i=0;i<nl;i++){vec3 o=toLamp(cam-lp[i],ld[i]),d=toLamp(rd,ld[i]);float L=length(d);vec3 n=toLamp(vec3(0,1,0),ld[i]);n.y*=flatY*flatY;
   // (the scene in front of the volume hides it: found by the depth test in the game)
   float lo=0.;vec3 dn=d/L;float full=BeamScatter(o,dn,shape,vec4(n,lp[i].y),-1.);
   if(full>0.){vec3 oe=o+dn*(t*L);bool hid=BeamScatter(oe,dn,shape,vec4(n,lp[i].y),-1.)>=full*.995&&!gnd;if(!hid)c+=(1.-c)*max(col*LightShoulder(full*power)+LightDither(gl_FragCoord.xy),0.);}}
 }else{
  for(int i=0;i<nl;i++){vec3 F=ld[i],Rr=normalize(cross(vec3(0,1,0),F)),U=cross(F,Rr);
   int np=oldKind==0?2:3;float len=oldKind==0?2.8:card.z;
   for(int k=0;k<np;k++){float a=oldKind==0?float(k)*1.5708:3.14159*float(k)/3.;vec3 ax=cos(a)*U+sin(a)*Rr,n=cross(ax,F);float q=dot(lp[i]-cam,n)/dot(rd,n);if(q>0.&&q<t){vec3 p=cam+rd*q-lp[i];float v=dot(p,F)/len,x=dot(p,ax);
     float w=oldKind==0?1.1:mix(card.x,card.y,v);if(v>0.&&v<1.&&abs(x)<w*.5)c+=(oldKind==0?.32:card.w)*oldTex(vec2(x/w+.5,v));}}}
  if(oldKind==1&&gnd&&card.z==22.){vec3 p=cam+rd*t;vec2 e=vec2((p.x-14.)/13.,p.z/4.);c+=.46*pow(sat(1.-length(e)),2.2);}
 }
 // the lens and its glare
 for(int i=0;i<nl;i++){vec3 d=lp[i]+ld[i]*.02-cam;float q=length(d);if(q<t+.1&&(dot(ld[i],-d/q)>-.2)){float g=length(cross(d,rd))/(oldKind==0?.12:.35);c+=(1.-c)*.8*pow(sat(1.-g),2.2);}}
 O=vec4(c,1);}`;

(async () => {
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const pg = await b.newPage({ viewport: { width: 1200, height: 1084 } });
  for (const [name, s] of Object.entries(SHOTS)) {
    const err = await pg.evaluate(({ frag, s }) => {
      document.body.style.margin = 0; document.body.innerHTML = '<canvas width=1200 height=540 style="display:block;margin-bottom:4px"></canvas><canvas width=1200 height=540 style="display:block"></canvas>';
      for (const [i, cv] of [...document.querySelectorAll('canvas')].entries()) {
        const g = cv.getContext('webgl2', { preserveDrawingBuffer: true }), p = g.createProgram();
        for (const [ty, src] of [[g.VERTEX_SHADER, '#version 300 es\nvoid main(){gl_Position=vec4(gl_VertexID==1?3.:-1.,gl_VertexID==2?3.:-1.,0,1);}'], [g.FRAGMENT_SHADER, frag]]) {
          const sh = g.createShader(ty); g.shaderSource(sh, src); g.compileShader(sh); if (!g.getShaderParameter(sh, g.COMPILE_STATUS)) return g.getShaderInfoLog(sh); g.attachShader(p, sh);
        }
        g.linkProgram(p); g.useProgram(p); const U = n => g.getUniformLocation(p, n), L = s.L;
        g.uniform2f(U('R'), 1200, 540); g.uniform3fv(U('cam'), s.cam); g.uniform3fv(U('look'), s.look); g.uniform1f(U('fov'), s.fov * Math.PI / 180);
        g.uniform1f(U('wallZ'), s.wall); g.uniform1f(U('isNew'), i); g.uniform1f(U('isCar'), s.car || 0);
        g.uniform3fv(U('lp'), s.lamps.flatMap(l => l.p)); g.uniform3fv(U('ld'), s.lamps.flatMap(l => l.d)); g.uniform1i(U('nl'), s.lamps.length);
        if (s.men.length) g.uniform2fv(U('men'), s.men.flat()); g.uniform1i(U('nm'), s.men.length);
        g.uniform4f(U('shape'), L.lens / L.k, L.k, L.len, L.hot); g.uniform1f(U('flatY'), L.flat); g.uniform1f(U('power'), L.pow);
        g.uniform1f(U('lift'), L.lift); g.uniform1f(U('sheen'), L.sheen); g.uniform1i(U('oldKind'), s.lamps[0].old); g.uniform4fv(U('card'), s.lamps[0].card || [0.25, 6.5, 22, 0.26]);
        g.drawArrays(g.TRIANGLES, 0, 3);
      }
    }, { frag, s });
    if (err) { console.error(err); process.exit(1); }
    await pg.screenshot({ path: path.join(out, name + '.png') });
  }
  await b.close();
})();
