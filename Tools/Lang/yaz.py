#!/usr/bin/env python3
"""metin.tsv -> Resources/lang/*.txt; koddaki her İngilizce metnin çevirisi var mı diye bakar."""
import re, glob, sys, os
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); U = R + '/Unity/DevMutfak/Assets/DevMutfak/'; rows = [l.rstrip('\n').split('|') for l in open(R + '/Tools/Lang/metin.tsv', encoding='utf8') if l.strip()]; bad = 0
for r in rows:
    if len(r) != 5: print('sütun', r); bad += 1; continue
    for t in r[1:]:
        if t.count('#') != r[0].count('#'): print('sayı', r[0], '->', t); bad += 1
for k, c in enumerate(('de', 'es', 'fr', 'pt'), 1): open(U + f'Resources/lang/{c}.txt', 'w', encoding='utf8').write(''.join(f'{r[0]} = {r[k]}\n' for r in rows))
keys = {r[0] for r in rows}; miss = set()
for f in glob.glob(U + 'Scripts/Runtime/*.cs'):
    s = open(f, encoding='utf8').read()
    for m in re.finditer(r'L\.T\((\$?)"((?:[^"\\]|\\.)*)", *(\$?)"((?:[^"\\]|\\.)*)"\)', s):
        k = re.sub(r'\{[^}]*\}', '#', m[4]); k = re.sub(r'\d+', '#', k)
        if k not in keys: miss.add(k)
try:
    from fontTools.ttLib import TTFont
    for n in ('Display', 'Body'):
        cm = TTFont(U + f'Resources/fonts/DM-{n}.ttf').getBestCmap(); g = {c for r in rows for t in r for c in t if ord(c) not in cm} | {c for c in '₺€▶×' if ord(c) not in cm}
        if g: print('yazı tipinde yok', n, sorted(g))
except ImportError: pass
print('eksik:', sorted(miss)); sys.exit(1 if bad or miss else 0)
