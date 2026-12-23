#!/usr/bin/env python3
"""UnityShim dökümlerini tarayıcıda çizer. Gölgeleyiciler Unity dosyalarından okunup GLSL'e çevrilir; böylece onlar da sınanır.
kullanım: render.py <döküm klasörü> <three.min.js> [ad süzgeci]"""
import asyncio, glob, json, os, re, sys
from playwright.async_api import async_playwright
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Unity/DevMutfak/Assets/DevMutfak/Resources')
rd = lambda p: open(os.path.join(ROOT, p), encoding='utf8').read()

def glsl(s):
    s = re.sub(r'\b(?:float|half|fixed)([234])\b', r'vec\1', s); s = re.sub(r'\b(?:half|fixed)\b', 'float', s)
    for a, b in (('frac', 'fract'), ('lerp', 'mix'), ('atan2', 'atan')): s = re.sub(r'\b%s\b' % a, b, s)
    out = []
    for ln in s.split('\n'):
        if '#' not in ln and 'for (' not in ln: ln = re.sub(r'(?<![\w.])(\d+)(?![\w.])', r'\1.', ln)
        ln = ln.replace('float k = i;', 'float k = float(i);').replace('i * .5)', 'float(i) * .5)').replace('i * 7.)', 'float(i) * 7.)')
        out.append(ln)
    s = '\n'.join(out); s = re.sub(r'(\w+)\.xxx\b', r'vec3(\1)', s)
    s = re.sub(r'mix\(c, 1\., ', 'mix(c, vec3(1.), ', s); return s

common = glsl(re.sub(r'#.*', '', rd('Shaders/DMCommon.cginc')))
def surface(name, inp):
    src = rd(f'Shaders/{name}.shader'); body = src[src.index('#include "DMCommon.cginc"') + 26:src.index('ENDCG')]
    body = re.sub(r'struct Input \{.*?\};', '', body, flags=re.S); body = re.sub(r'void vert\(.*?\n', '\n', body); body = re.sub(r'(?m)^\s*(?:(?:fixed4|half|float4) _[^;]*;\s*)+$', '', body)
    un = {'DMLit': 'uniform vec4 _Color,_GrainScale;uniform float _Rim,_Grain;', 'DMFood': 'uniform vec4 _A,_B,_C,_F1,_F2,_W,_S,_P,_Q;'}[name]
    return un + '\nstruct SurfaceOutput{vec3 Albedo,Normal,Emission;float Specular,Gloss,Alpha;};struct Input{vec4 col;vec3 op,worldNormal,viewDir;};uniform vec3 uL,_LightColor0i;vec4 _LightColor0;\n' + common + glsl(body).replace('void tone(Input i, SurfaceOutput o, inout vec4 c)', 'void tone(Input i,SurfaceOutput o,inout vec4 c)')
w = rd('Shaders/DMWater.shader'); w = w[w.index('float h(float2 p)'):w.index('ENDCG')]; w = glsl(w).replace('vec4 frag(v2f v) : SV_Target', 'vec4 frag(vec3 vw)').replace('v.w;', 'vw;').replace('_Time.y', 'uTime').replace('clip(d + .03);', 'if(d<-.03)discard;')
SH = {'C': common, 'DMLit': surface('DMLit', 0), 'DMFood': surface('DMFood', 0), 'DMWater': 'uniform vec4 _Sh,_Md,_Dp;uniform float _Ice,uTime;\n#define saturate(x) clamp(x,0.,1.)\n' + common + w}
JS = r'''(D,SH,IMG)=>{const T=THREE,W=D.w/2,H=D.h/2;document.body.innerHTML='';document.body.style.cssText='margin:0;overflow:hidden;width:'+W+'px;height:'+H+'px;position:relative';
const ren=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});ren.setPixelRatio(devicePixelRatio);ren.setSize(W,H);ren.shadowMap.enabled=true;ren.shadowMap.type=T.PCFSoftShadowMap;document.body.append(ren.domElement);window.ERR=[];ren.debug.onShaderError=(g,p,v,f)=>ERR.push(g.getShaderInfoLog(f)+g.getShaderInfoLog(v)+g.getProgramInfoLog(p));
const lin=c=>new T.Color().setRGB(c[0],c[1],c[2],T.SRGBColorSpace),L4=c=>new T.Vector4(...c);const S=new T.Scene();S.background=lin(D.bg);const G=new T.Group();G.scale.z=-1;S.add(G);
const c=D.cam,cam=new T.PerspectiveCamera(c[6],W/H,.5,80);cam.position.set(c[0],c[1],-c[2]);cam.lookAt(c[3],c[4],-c[5]);
const sun=new T.DirectionalLight('#fff',1);sun.position.set(-D.light[0]*18,-D.light[1]*18,D.light[2]*18);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);Object.assign(sun.shadow.camera,{left:-9,right:9,top:11,bottom:-9,near:1,far:40});sun.shadow.bias=-.001;sun.shadow.normalBias=.04;S.add(sun);
const VS='#include <common>\n#include <shadowmap_pars_vertex>\nattribute vec4 vc;varying vec4 vC;varying vec3 vO,vN,vW;void main(){vC=vc;vO=position;vec3 transformed=position,objectNormal=normal;vec3 transformedNormal=normalMatrix*normal;vN=normalize(mat3(transpose(inverse(modelMatrix)))*normal);vec4 worldPosition=modelMatrix*vec4(position,1.);vW=worldPosition.xyz;gl_Position=projectionMatrix*viewMatrix*worldPosition;\n#include <shadowmap_vertex>\n}';
const FS=k=>'#include <common>\n#include <packing>\n#include <lights_pars_begin>\n#include <shadowmap_pars_fragment>\n#include <shadowmask_pars_fragment>\nvarying vec4 vC;varying vec3 vO,vN,vW;vec3 saturate3(vec3 x){return clamp(x,0.,1.);}\n'+SH[k]+'\nvoid main(){vec3 N=normalize(vN);vec3 V=normalize(cameraPosition-vW);if(dot(N,V)<0.&&'+(k=='DMLit'?'uTwo>.5':'false')+')N=N;vec3 M=vec3(1.,1.,-1.);Input i;i.col=vC;i.op='+(k=='DMFood'?'vO*M':'vO')+';i.worldNormal=N*M;i.viewDir=V*M;SurfaceOutput o;o.Normal=N*M;o.Emission=vec3(0.);o.Alpha=1.;surf(i,o);_LightColor0=vec4(_LightColor0i,1.);float at=mix(.38,1.,getShadowMask());vec4 c=LightingDM(o,normalize(uL),V*M,at);c.rgb+=o.Emission;tone(i,o,c);gl_FragColor=vec4(c.rgb,1.);}';
const dotT=(()=>{const c=document.createElement('canvas');c.width=c.height=64;const x=c.getContext('2d'),d=x.createImageData(64,64);for(let i=0;i<4096;i++){const a=Math.max(0,1-Math.hypot(i%64-31.5,(i>>6)-31.5)/31.5);d.data.set([255,255,255,255*a*a*(3-2*a)],i*4)}x.putImageData(d,0,0);return new T.CanvasTexture(c)})();
const LC=new T.Color(D.lc[0],D.lc[1],D.lc[2]).multiplyScalar(D.li),uL=new T.Vector3(-D.light[0],-D.light[1],-D.light[2]);const M={};for(const id in D.mat){const m=D.mat[id];let r;if(m.s=='DMLit'||m.s=='DMFood'){const u={...T.UniformsUtils.clone(T.UniformsLib.lights),uL:{value:uL},_LightColor0i:{value:LC},uTwo:{value:m._Cull===0?1:0}};if(m.s=='DMLit')Object.assign(u,{_Color:{value:L4(m._Color||[1,1,1,1])},_Rim:{value:m._Rim??.22},_Grain:{value:m._Grain??.08},_GrainScale:{value:new T.Vector4(...(m._GrainScale||[7,7,7,0]))}});else for(const k of['_A','_B','_C','_F1','_F2','_W','_S'])u[k]={value:L4(m[k])};if(m._P){u._P={value:new T.Vector4(...m._P)};u._Q={value:new T.Vector4(...m._Q)}}
r=new T.ShaderMaterial({uniforms:u,lights:true,vertexShader:VS,fragmentShader:`uniform float uTwo;\n`+FS(m.s),side:m._Cull===0?T.DoubleSide:T.FrontSide})}
else if(m.s=='DMWater')r=new T.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{_Sh:{value:L4(m._Sh)},_Md:{value:L4(m._Md)},_Dp:{value:L4(m._Dp)},_Ice:{value:m._Ice},uTime:{value:D.time}},vertexShader:'varying vec3 w;void main(){vec4 p=modelMatrix*vec4(position,1.);w=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}',fragmentShader:'varying vec3 w;\n'+SH.DMWater+'\nvoid main(){gl_FragColor=frag(w);}'});
else r=new T.ShaderMaterial({transparent:true,depthWrite:false,side:T.DoubleSide,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-1,uniforms:{tx:{value:dotT},ht:{value:m.tex},c:{value:L4(m._Color||[1,1,1,1])}},vertexShader:'attribute vec4 vc;varying vec4 vC;varying vec2 U;void main(){vC=vc;U=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',fragmentShader:'#define saturate(x) clamp(x,0.,1.)\n'+SH.C+'uniform sampler2D tx;uniform float ht;uniform vec4 c;varying vec4 vC;varying vec2 U;void main(){vec4 t=ht>.5?texture2D(tx,U):vec4(1.);vec4 k=t*vC*c;gl_FragColor=vec4(dmEncode(k.rgb),k.a);}'});M[id]=r}
const E={};for(const id in D.mesh){const m=D.mesh[id],g=new T.BufferGeometry(),n=m.p.length/3;g.setAttribute('position',new T.Float32BufferAttribute(m.p,3));if(m.n)g.setAttribute('normal',new T.Float32BufferAttribute(m.n,3));g.setAttribute('vc',new T.Float32BufferAttribute(m.c||new Float32Array(n*4).fill(1),4));if(m.u)g.setAttribute('uv',new T.Float32BufferAttribute(m.u,2));g.setIndex(m.t);E[id]=g}
for(const d of D.draw){const o=new T.Mesh(E[d[0]],M[d[1]]);o.matrixAutoUpdate=false;o.matrix.fromArray(d,3);o.frustumCulled=false;o.castShadow=!!d[2];o.receiveShadow=true;const q=D.mat[d[1]].q;o.renderOrder=q>0?q:D.mat[d[1]].s=='DMWater'?2900:D.mat[d[1]].s=='DMGlow'?3010:0;G.add(o)}
ren.render(S,cam);
const css=c=>`rgba(${c.slice(0,3).map(v=>Math.round(v*255))},${c[3]})`;const add=(p,l)=>{for(const e of l){const d=document.createElement('div');d.style.cssText=`position:absolute;left:${e.x}px;top:${e.y}px;width:${e.w}px;height:${e.h}px;transform-origin:${e.px*100}% ${e.py*100}%;transform:rotate(${e.rot}rad) scale(${e.sx},${e.sy});`;if(e.r!==undefined){d.style.background=css(e.c);d.style.borderRadius=e.r+'px'}if(e.img){d.style.backgroundImage=`url(${IMG[e.img]})`;d.style.backgroundSize='100% 100%';const br=Math.max(e.c[0],e.c[1],e.c[2]);if(e.c[3]<1)d.style.opacity=e.c[3];if(br<.95)d.style.filter=`brightness(${br.toFixed(2)})`}if(e.t!==undefined){d.style.cssText+=`display:flex;white-space:${e.wrap?'pre-wrap':'pre'};color:${css(e.ol?[...e.c.slice(0,3),1]:e.c)};${e.ol?`opacity:${e.c[3]};`:''}font:${e.fs}px ${e.f};line-height:1.15;justify-content:${['flex-start','center','flex-end'][e.al%3]};align-items:${['flex-start','center','flex-end'][Math.floor(e.al/3)]};text-align:${['left','center','right'][e.al%3]}`;if(e.ol)d.style.textShadow='2 2,-2 2,2 -2,-2 -2,0 2,0 -2'.split(',').map(q=>{const[a,b]=q.split(' ');return `${a}px ${b}px 0 rgb(64,39,44)`}).join(',');d.textContent=e.t}p.append(d);add(d,e.k)}};
if(D.ui.length||1){const u=document.createElement('div'),z=(D.ui[0]?.z||2)/2;u.style.cssText=`position:absolute;left:0;top:0;width:${W/z}px;height:${H/z}px;transform-origin:0 0;transform:scale(${z})`;document.body.append(u);add(u,D.ui)}
return ERR.slice(0,2)}'''
SC = float(os.environ.get('SC', 1.5))
async def main():
    import base64
    b64 = lambda p: base64.b64encode(open(os.path.join(ROOT, p), 'rb').read()).decode()
    img = {os.path.basename(p)[:-4]: 'data:image/png;base64,' + b64('ui/' + os.path.basename(p)) for p in glob.glob(ROOT + '/ui/*.png')}
    async with async_playwright() as p:
        b = await p.chromium.launch(args=['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist']); pg = await b.new_page(viewport={'width': 390, 'height': 844}, device_scale_factor=SC); pg.on('pageerror', lambda e: print('HATA', e))
        bad = 0
        for f in sorted(glob.glob(sys.argv[1] + '/*.json')):
            if len(sys.argv) > 3 and not re.search(sys.argv[3], os.path.basename(f)[:-5]): continue
            await pg.set_content('<style>@font-face{font-family:DM-Display;src:url(data:font/ttf;base64,%s)}@font-face{font-family:DM-Body;src:url(data:font/ttf;base64,%s)}</style><b style="font-family:DM-Display">a</b><i style="font-family:DM-Body">b</i>' % (b64('fonts/DM-Display.ttf'), b64('fonts/DM-Body.ttf')))
            await pg.add_script_tag(path=sys.argv[2]); await pg.evaluate('document.fonts.ready.then(()=>1)'); D = json.load(open(f)); e = await pg.evaluate('([a,b,c])=>(' + JS + ')(a,b,c)', [D, SH, img]); await pg.screenshot(path=f[:-5] + '.png'); print(os.path.basename(f), 'gölgeleyici hatası: ' + e[0][:900] if e else 'tamam'); bad += bool(e)
        await b.close(); sys.exit(bad > 0)
asyncio.run(main())
