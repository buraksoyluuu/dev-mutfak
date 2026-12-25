"""1.1 simgeleri: kupalar, mama, maymun, kupa bıçağı, dost kostümü ve gece karartması -> Resources/ui"""
import asyncio, os
from playwright.async_api import async_playwright
O = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Unity/DevMutfak/Assets/DevMutfak/Resources/ui/'); K = '#40272c'
def cup(a, b, d, gem):
    return f'''<g stroke="{K}" stroke-width="10" stroke-linejoin="round" stroke-linecap="round"><path d="M72 62C20 52 22 128 88 132M184 62C236 52 234 128 168 132" fill="none" stroke-width="26"/><path d="M72 62C20 52 22 128 88 132M184 62C236 52 234 128 168 132" fill="none" stroke="{b}" stroke-width="9"/>
<path d="M112 150h32v36h-32z" fill="{d}"/><path d="M78 184h100l12 40H66z" fill="{b}"/><path d="M62 34H194C196 108 176 160 128 162C80 160 60 108 62 34Z" fill="{a}"/><path d="M54 26h148v22H54z" fill="{b}"/></g><path d="M80 60C82 100 90 124 106 140" stroke="#fff" stroke-width="11" stroke-linecap="round" fill="none" opacity=".75"/><g transform="translate(-8 0)">{gem}</g>'''
star = lambda c, y=96, s=1: f'<path transform="translate(136 {y}) scale({s})" d="M0-32L9-11L32-9L15 6L20 29L0 17L-20 29L-15 6L-32-9L-9-11Z" fill="{c}" stroke="{K}" stroke-width="7" stroke-linejoin="round"/>'
dia = f'<path d="M136 66L166 94L136 134L106 94Z" fill="#fff" stroke="{K}" stroke-width="7" stroke-linejoin="round"/>'
melon = f'<path d="M98 84H174A38 38 0 0 1 98 84Z" fill="#ff4a62" stroke="{K}" stroke-width="7" stroke-linejoin="round"/><path d="M104 92A34 34 0 0 0 168 92" fill="none" stroke="#3fae49" stroke-width="8" transform="translate(0 14)"/>' + ''.join(f'<circle cx="{x}" cy="97" r="4" fill="{K}"/>' for x in (120, 136, 152))
I = {'cup0': cup('#d98a4e', '#b86a34', '#99532a', star('#ffe0bd')), 'cup1': cup('#dfe7f2', '#b4c2d6', '#93a4bd', star('#ffffff')), 'cup2': cup('#ffd04a', '#f0a81e', '#cf8712', star('#fff3b8')), 'cup3': cup('#7fe3f5', '#3fb6dd', '#2a8fbe', dia), 'cup4': cup('#b58bff', '#ffc93c', '#e09a18', melon),
 'treat': f'<g stroke="{K}" stroke-width="10" stroke-linejoin="round"><path d="M40 122H216L196 208H60Z" fill="#ff6f9f"/><circle cx="90" cy="96" r="30" fill="#ffb347"/><circle cx="166" cy="96" r="30" fill="#ffb347"/><circle cx="128" cy="78" r="34" fill="#ffd166"/><path d="M28 112H228V138H28Z" fill="#ff94ba"/></g><path d="M128 192C96 172 100 150 116 152C124 153 128 162 128 162C128 162 132 153 140 152C156 150 160 172 128 192Z" fill="#fff"/><circle cx="118" cy="66" r="8" fill="#fff" opacity=".8"/>',
 'monkey': f'<g stroke="{K}" stroke-width="10"><circle cx="44" cy="128" r="32" fill="#a8693a"/><circle cx="212" cy="128" r="32" fill="#a8693a"/><circle cx="44" cy="128" r="13" fill="#f7cfa3" stroke="none"/><circle cx="212" cy="128" r="13" fill="#f7cfa3" stroke="none"/><path d="M116 34C104 6 150 6 142 34" fill="#a8693a"/><circle cx="128" cy="124" r="90" fill="#a8693a"/></g><path d="M128 86C108 56 58 76 66 116C70 136 72 142 66 158C64 196 192 196 190 158C184 142 186 136 190 116C198 76 148 56 128 86Z" fill="#f7cfa3"/><circle cx="98" cy="116" r="15" fill="{K}"/><circle cx="158" cy="116" r="15" fill="{K}"/><circle cx="93" cy="110" r="5" fill="#fff"/><circle cx="153" cy="110" r="5" fill="#fff"/><path d="M92 158Q128 192 164 158" fill="#fff" stroke="{K}" stroke-width="8" stroke-linejoin="round"/><path d="M78 92L112 100M178 92L144 100" stroke="{K}" stroke-width="8" stroke-linecap="round"/>',
 'cupknife': f'<g transform="rotate(38 128 128)" stroke="{K}" stroke-width="10" stroke-linejoin="round"><path d="M96 12C160 24 170 90 164 150H96Z" fill="#ffd04a"/><path d="M88 146H172V166H88Z" fill="#b58bff"/><path d="M106 166H154V238Q130 252 106 238Z" fill="#6b3fd1"/></g><g transform="translate(-4 -6)">{star("#fff3b8", 96, .95)}</g><g fill="#fff27a" stroke="{K}" stroke-width="6"><path d="M206 36L212 56L232 62L212 68L206 88L200 68L180 62L200 56Z"/><path d="M44 170L49 184L63 189L49 194L44 208L39 194L25 189L39 184Z"/></g>',
 'petwear': f'<g stroke="{K}" stroke-width="10" stroke-linejoin="round"><path d="M128 20L196 172H60Z" fill="#6bc8ff"/><path d="M104 74L160 92M86 116L178 134" stroke="#fff" stroke-width="16" fill="none"/><path d="M128 20L196 172H60Z" fill="none"/><path d="M46 158H210V184H46Z" fill="#ffd04a"/><circle cx="128" cy="28" r="20" fill="#ff6f9f"/><circle cx="84" cy="206" r="32" fill="{K}"/><circle cx="172" cy="206" r="32" fill="{K}"/><path d="M112 200Q128 190 144 200" fill="none"/></g><path d="M66 196L84 186M154 196L172 186" stroke="#fff" stroke-width="9" stroke-linecap="round"/>'}
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(); g = await b.new_page(viewport={'width': 256, 'height': 256})
        for n, s in I.items():
            await g.set_content(f'<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">{s}</svg>'); await g.screenshot(path=O + n + '.png', omit_background=True)
        await b.close()
asyncio.run(main())
from PIL import Image
import math
d = Image.new('RGBA', (256, 256)); q = d.load()  # ortası açık karartma: fener ışığı
for y in range(256):
    for x in range(256):
        r = math.hypot(x - 127.5, y - 127.5) / 127.5; t = min(1, max(0, (r - .11) / .2)); q[x, y] = (10, 14, 48, int(215 * t * t * (3 - 2 * t)))
d.save(O + 'dark.png')
