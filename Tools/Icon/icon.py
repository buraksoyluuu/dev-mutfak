import asyncio,math,random
from playwright.async_api import async_playwright
random.seed(4)
rays=''.join(f'<path d="M512 600 L{512+1100*math.cos(a):.0f} {600+1100*math.sin(a):.0f} L{512+1100*math.cos(a+.2):.0f} {600+1100*math.sin(a+.2):.0f}Z" fill="#fff" opacity=".17"/>' for a in [i*math.pi/8 for i in range(16)])
def drop(x,y,s,r,c='#ff3b55'): return f'<g transform="translate({x} {y}) rotate({r}) scale({s})"><path d="M0-52C16-22 34-4 34 18A34 34 0 0 1-34 18C-34-4-16-22 0-52Z" fill="{c}"/><ellipse cx="-12" cy="14" rx="8" ry="13" fill="#fff" opacity=".75" transform="rotate(20 -12 14)"/></g>'
drops=''.join(drop(*d) for d in [(215,300,1.25,-38),(335,185,.95,-20),(120,440,.8,-60),(455,120,.62,-6),(890,335,.7,40),(250,150,.5,-30)])
def seed(x,y,r): return f'<g transform="translate({x} {y}) rotate({r})"><path d="M0-27C13-9 17 2 17 11A17 17 0 0 1-17 11C-17 2-13-9 0-27Z" fill="#3a1420"/><ellipse cx="-5" cy="6" rx="4" ry="7" fill="#fff" opacity=".5"/></g>'
seeds=''.join(seed(*s) for s in [(-265,62,20),(-185,185,14),(265,62,-20),(190,185,-14),(-60,262,5),(70,262,-5),(-330,20,28),(335,20,-28)])
eye=lambda x:f'<ellipse cx="{x}" cy="92" rx="47" ry="56" fill="#2a0f1a"/><circle cx="{x-15}" cy="68" r="20" fill="#fff"/><circle cx="{x+17}" cy="112" r="10" fill="#fff"/>'
melon=f'''<g transform="translate(500 500) rotate(-9)">
<path d="M-425 0A425 425 0 0 0 425 0Z" fill="#1d8a3f"/><path d="M-425 0A425 425 0 0 0 425 0Z" fill="url(#rd)"/>
<g clip-path="url(#h)">{''.join(f'<path d="M{425*math.cos(a)*.86:.0f} {425*math.sin(a)*.86:.0f}L{430*math.cos(a-.05):.0f} {430*math.sin(a-.05):.0f}L{430*math.cos(a+.07):.0f} {430*math.sin(a+.07):.0f}Z" fill="#0c5a2a"/>' for a in [.12+i*.262 for i in range(12)])}</g>
<path d="M-376 0A376 376 0 0 0 376 0Z" fill="#d9f7a6"/><path d="M-346 0A346 346 0 0 0 346 0Z" fill="url(#fl)"/>
<ellipse cx="0" cy="0" rx="425" ry="44" fill="#2aa552"/><ellipse cx="0" cy="-2" rx="384" ry="37" fill="#e6fbb8"/><ellipse cx="0" cy="-3" rx="354" ry="31" fill="#ff7383"/>
{seeds}{eye(-105)}{eye(105)}
<path d="M-62 158Q0 176 62 158Q56 236 0 236Q-56 236-62 158Z" fill="#6d0f25"/><path d="M-36 214Q0 186 36 214Q20 236 0 236Q-20 236-36 214Z" fill="#ff8fa3"/>
<ellipse cx="-190" cy="138" rx="38" ry="24" fill="#ff9db0" opacity=".85"/><ellipse cx="190" cy="138" rx="38" ry="24" fill="#ff9db0" opacity=".85"/></g>'''
st=''.join(f'<path d="M-46 {y}L46 {y-46}L46 {y+4}L-46 {y+50}Z" fill="#ff4f9a"/>' for y in range(-420,80,100))
st2=''.join(f'<path d="M{x} -46L{x+46} -46L{x+6} 46L{x-40} 46Z" fill="#ff4f9a"/>' for x in range(40,260,100))
knife=f'''<g transform="translate(610 500) rotate(14)"><clipPath id="k1"><rect x="-46" y="-372" width="92" height="420"/></clipPath><clipPath id="k2"><rect x="0" y="-46" width="236" height="92" rx="14"/></clipPath>
<g clip-path="url(#k1)"><rect x="-46" y="-400" width="92" height="460" fill="#fff"/>{st}<rect x="22" y="-400" width="24" height="460" fill="#5a2a7a" opacity=".16"/><rect x="-34" y="-400" width="12" height="460" fill="#fff" opacity=".8"/></g>
<g transform="translate(-10 -384) rotate(-2)"><g clip-path="url(#k2)"><rect width="240" height="92" y="-46" fill="#fff"/>{st2}<rect y="22" width="240" height="24" fill="#5a2a7a" opacity=".16"/></g><rect x="222" y="-46" width="20" height="92" rx="10" fill="#c22a6c"/></g>
<path d="M-50-352Q-58-436 26-434L34-338Q50-340 50-352Z" fill="#ff86bb"/><path d="M-48-376Q-10-392 40-352M-40-404Q0-410 40-376" stroke="#d93a80" stroke-width="8" fill="none"/></g>'''
splash='<g transform="translate(566 470)"><path d="M-170 26Q-150-60-196-120Q-110-84-92-30Q-84-120-30-160Q-34-70 10-20Q60-70 130-74Q80-30 96 30Z" fill="#ff3b55"/><path d="M-130 14Q-122-40-146-76Q-96-50-84-4Z" fill="#ff8a98"/></g>'
defs='''<defs><radialGradient id="bg" cx=".5" cy=".55" r=".8"><stop offset="0" stop-color="#ffe45c"/><stop offset=".55" stop-color="#ffb02e"/><stop offset="1" stop-color="#ff7a1a"/></radialGradient>
<linearGradient id="rd" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3cc463"/><stop offset="1" stop-color="#14702f"/></linearGradient><linearGradient id="fl" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ff5a6e"/><stop offset="1" stop-color="#f0203f"/></linearGradient>
<linearGradient id="bl" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#f4f9ff"/><stop offset="1" stop-color="#b9cbdd"/></linearGradient><clipPath id="h"><path d="M-425 0A425 425 0 0 0 425 0Z"/></clipPath><filter id="s" x="-20%" y="-20%" width="140%" height="150%"><feDropShadow dx="0" dy="22" stdDeviation="20" flood-color="#8a3000" flood-opacity=".42"/></filter></defs>'''
back=f'<rect width="1024" height="1024" fill="url(#bg)"/>{rays}'
fg=f'<g filter="url(#s)">{knife}{splash}{melon}</g>{drops}'
svg=lambda b:f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024" width="1024" height="1024">{defs}{b}</svg>'
async def m():
  async with async_playwright() as p:
    b=await p.chromium.launch();g=await b.new_page(viewport=dict(width=1024,height=1024))
    for n,x in [('icon',back+f'<g transform="translate(20 34)">{fg}</g>'),('icon_bg',back),('icon_fg',f'<g transform="translate(512 512) scale(.58) translate(-500 -500)">{fg}</g>')]:
      await g.set_content('<style>*{margin:0}body{background:transparent}svg{display:block}</style>'+svg(x)); await g.screenshot(path=n+'.png',omit_background=n=='icon_fg')
    await b.close()
asyncio.run(m())
from PIL import Image
for n in('icon','icon_bg'):Image.open(n+'.png').convert('RGB').save(n+'.png')
i=Image.open('icon.png');o=Image.new('RGB',(1500,700),'#ddd');o.paste(i.resize((640,640)),(20,20));o.paste(i.resize((120,120),3),(680,20));o.paste(i.resize((60,60),3),(820,20))
a=Image.open('icon_bg.png').convert('RGBA');a.alpha_composite(Image.open('icon_fg.png'));a=a.crop((171,171,853,853)).resize((480,480));from PIL import ImageDraw;k=Image.new('L',(480,480));ImageDraw.Draw(k).ellipse((0,0,479,479),fill=255);o.paste(a.convert('RGB'),(900,160),k);o.save('p.png')
