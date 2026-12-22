#!/usr/bin/env python3
"""KayKit (CC0, Kay Lousberg) karakterlerini oyunun kendi biçimine pişirir: seçilen animasyonların her karesi köşe konumu olarak yazılır,
doku köşe rengine çevrilir. Böylece Unity tarafında iskelet, doku ve içe aktarma ayarı gerekmez.
kullanım: bake.py <Characters/gltf klasörü> <çıktı klasörü>"""
import json, struct, sys, io, os
import numpy as np
from PIL import Image
SRC, OUT = sys.argv[1], sys.argv[2]; FPS = int(os.environ.get('FPS', 12))
def load(p):
    b = open(p, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); return j, b[28 + n:]
CT = {5120: 'i1', 5121: 'u1', 5122: 'i2', 5123: 'u2', 5125: 'u4', 5126: 'f4'}; NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
def acc(j, B, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; c = NC[a['type']]; t = np.dtype('<' + CT[a['componentType']]); o = v.get('byteOffset', 0) + a.get('byteOffset', 0); st = v.get('byteStride', 0) or t.itemsize * c
    r = np.stack([np.frombuffer(B, t, c, o + k * st) for k in range(a['count'])]) if st != t.itemsize * c else np.frombuffer(B, t, a['count'] * c, o).reshape(-1, c)
    return r / np.iinfo(t).max if a.get('normalized') else r
def qm(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def trs(t, r, s): m = np.eye(4); m[:3, :3] = qm(r) * np.array(s); m[:3, 3] = t; return m
def hexc(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)]) / 255
def ball(c, col, r, seg=12):
    u = np.linspace(0, 2 * np.pi, seg + 1); v = np.linspace(0, np.pi, seg * 3 // 4 + 1); U, V = np.meshgrid(u, v); n = np.stack([np.sin(V) * np.cos(U), np.cos(V), np.sin(V) * np.sin(U)], -1).reshape(-1, 3); r = np.array(r) * np.ones(3); p = n * r + c; nn = n / r; nn /= np.linalg.norm(nn, axis=1)[:, None]
    w = seg + 1; t = [[a, a + 1, a + w + 1, a, a + w + 1, a + w] for q in range(len(v) - 1) for a in range(q * w, q * w + seg)]; return p, nn, np.tile(hexc(col), (len(p), 1)), np.array(t).reshape(-1, 3)
def tube(c, col, r0, r1, h, seg=20):
    u = np.linspace(0, 2 * np.pi, seg + 1); d = np.stack([np.cos(u), 0 * u, np.sin(u)], -1); P = [d * r0 + [0, -h / 2, 0], d * r1 + [0, h / 2, 0], d * r1 + [0, h / 2, 0], np.array([[0, h / 2, 0]] * (seg + 1)), d * r0 + [0, -h / 2, 0], np.array([[0, -h / 2, 0]] * (seg + 1))]; up = np.array([[0, 1., 0]] * (seg + 1)); N = [d, d, up, up, -up, -up]; w = seg + 1; t = [[k * w + a, k * w + a + 1, (k + 1) * w + a + 1, k * w + a, (k + 1) * w + a + 1, (k + 1) * w + a] for k in (0, 2, 4) for a in range(seg)]
    p = np.concatenate(P) + c; return p, np.concatenate(N), np.tile(hexc(col), (len(p), 1)), np.array(t).reshape(-1, 3)
def bake(src, out, skip, recolor, extra, clips):
    j, B = load(os.path.join(SRC, src)); im = j['images'][0]; bv = j['bufferViews'][im['bufferView']]; o = bv.get('byteOffset', 0); T = np.asarray(Image.open(io.BytesIO(B[o:o + bv['byteLength']])).convert('RGB')) / 255.
    N = j['nodes']; par = {c: i for i, n in enumerate(N) for c in n.get('children', [])}; sk = j['skins'][0]; J = sk['joints']; IB = acc(j, B, sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1); name = {n.get('name'): i for i, n in enumerate(N)}
    parts = []  # p,n,col,tri, joints(k,4), weights(k,4), rigid düğüm
    for i, n in enumerate(N):
        if 'mesh' not in n or n['name'] in skip: continue
        for q in j['meshes'][n['mesh']]['primitives']:
            A = q['attributes']; p = acc(j, B, A['POSITION']).astype(float); nn = acc(j, B, A['NORMAL']).astype(float); uv = acc(j, B, A['TEXCOORD_0']); t = acc(j, B, q['indices']).reshape(-1, 3).astype(int); h, w = T.shape[:2]; col = T[np.clip((uv[:, 1] * h).astype(int), 0, h - 1), np.clip((uv[:, 0] * w).astype(int), 0, w - 1)].copy(); col = recolor(n['name'], col, p)
            if 'skin' in n: parts.append((p, nn, col, t, acc(j, B, A['JOINTS_0']).astype(int), acc(j, B, A['WEIGHTS_0']).astype(float), None))
            else: parts.append((p, nn, col, t, None, None, i))
    hb = J.index(name['head']); rest = np.linalg.inv(IB[hb]) # baş kemiğinin dünya duruşu
    for p, nn, col, t in extra: parts.append((p, nn, col, t, np.tile([hb, 0, 0, 0], (len(p), 1)), np.tile([1., 0, 0, 0], (len(p), 1)), None))
    def pose(an, time):
        L = {i: [np.array(n.get('translation', [0, 0, 0]), float), np.array(n.get('rotation', [0, 0, 0, 1]), float), np.array(n.get('scale', [1, 1, 1]), float)] for i, n in enumerate(N)}
        for c in an['channels']:
            s = an['samplers'][c['sampler']]; tt = acc(j, B, s['input'])[:, 0]; v = acc(j, B, s['output']); k = min(max(np.searchsorted(tt, time) - 1, 0), len(tt) - 1); k2 = min(k + 1, len(tt) - 1); f = 0 if k2 == k else np.clip((time - tt[k]) / (tt[k2] - tt[k]), 0, 1); a, b = v[k].astype(float), v[k2].astype(float); w = {'translation': 0, 'rotation': 1, 'scale': 2}.get(c['target']['path'])
            if w is None: continue
            if w == 1 and a @ b < 0: b = -b
            r = a * (1 - f) + b * f; L[c['target']['node']][w] = r / np.linalg.norm(r) if w == 1 else r
        G = {}
        def g(i):
            if i not in G: m = trs(*L[i]); G[i] = g(par[i]) @ m if i in par else m
            return G[i]
        return [g(i) for i in range(len(N))]
    def frame(G):
        P, M = [], []; S = np.stack([G[J[k]] @ IB[k] for k in range(len(J))])
        for p, nn, col, t, jo, we, rg in parts:
            m = np.einsum('vk,vkab->vab', we, S[jo]) if jo is not None else np.tile(G[rg], (len(p), 1, 1)); P.append(np.einsum('vab,vb->va', m[:, :3, :3], p) + m[:, :3, 3]); q = np.einsum('vab,vb->va', m[:, :3, :3], nn); M.append(q / np.maximum(1e-9, np.linalg.norm(q, axis=1))[:, None])
        return np.concatenate(P), np.concatenate(M)
    col = np.concatenate([x[2] for x in parts]); tri = []; o = 0
    for x in parts: tri.append(x[3] + o); o += len(x[0])
    tri = np.concatenate(tri); an = {a['name']: a for a in j['animations']}; cl = []
    for nm, loop, speed in clips:
        a = an[nm]; T1 = max(acc(j, B, s['input']).max() for s in a['samplers']); n = max(2, int(round(T1 * FPS))); cl.append((nm, loop, speed, [frame(pose(a, T1 * k / (n if loop else n - 1))) for k in range(n)]))
    # aynı köşeleri birleştir (konum+normal+renk, ilk ve orta kareye göre)
    key = np.concatenate([np.round(cl[0][3][0][0], 4), np.round(cl[0][3][0][1], 2), np.round(col, 2), np.round(cl[1][3][len(cl[1][3]) // 2][0], 4)], 1); _, idx, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); tri = inv[tri]; tri = tri[(tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2])]; col = col[idx]; p0, n0 = cl[0][3][0][0][idx], cl[0][3][0][1][idx]; fl = np.einsum('ij,ij->i', np.cross(p0[tri[:, 1]] - p0[tri[:, 0]], p0[tri[:, 2]] - p0[tri[:, 0]]), n0[tri].sum(1)) < 0; tri[fl] = tri[fl][:, ::-1]
    allp = np.concatenate([f[0][idx] for c in cl for f in c[3]]); lo, hi = allp.min(0), allp.max(0); d = io.BytesIO(); d.write(b'DMC1' + struct.pack('<HHH', len(idx), len(tri), len(cl)) + struct.pack('<6f', *lo, *hi)); d.write(tri.astype('<u2').tobytes()); d.write((col * 255).round().astype('u1').tobytes())
    for nm, loop, sp, fr in cl:
        nb = nm.encode(); d.write(struct.pack('<B', len(nb)) + nb + struct.pack('<BHf', loop, len(fr), FPS * sp))
        for p, n in fr: d.write(((p[idx] - lo) / (hi - lo) * 65535).round().astype('<u2').tobytes()); d.write((n[idx] * 127).round().astype('i1').tobytes())
    open(os.path.join(OUT, out), 'wb').write(d.getvalue()); print(out, 'köşe', len(idx), 'üçgen', len(tri), 'kare', sum(len(c[3]) for c in cl), len(d.getvalue()) // 1024, 'KB', lo.round(2), hi.round(2), 'baş', rest[:3, 3].round(2))
def hsv(c):
    mx, mn = c.max(1), c.min(1); d = mx - mn + 1e-9; r, g, b = c.T; h = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) / 6; return h, d / (mx + 1e-9), mx
def shade(col, base): v = col.max(1); return hexc(base) * (.72 + .28 * (v / max(1e-6, np.percentile(v, 95))))[:, None].clip(0, 1.05)
def rival(n, c, p):
    h, s, v = hsv(c)
    if n == 'Barbarian_Head': return c
    cloth = (h > .5) & (h < .72); c = c.copy()
    if n in ('Barbarian_Body', 'Barbarian_ArmLeft', 'Barbarian_ArmRight'): c[cloth] = shade(c, '#ffffff')[cloth]; gr = (s < .25) & ~cloth; c[gr] = shade(c, '#e4473c')[gr]
    if n.startswith('Barbarian_Leg'): c[cloth | (s < .25)] = shade(c, '#3b3550')[cloth | (s < .25)]
    return c.clip(0, 1)
def hero(n, c, p):
    h, s, v = hsv(c); c = c.copy(); g = (h > .25) & (h < .55) & (s > .2)
    if n != 'Rogue_Head': c[g] = shade(c, '#ffc93c' if 'Leg' not in n else '#2f6fd0')[g]
    return c.clip(0, 1)
if __name__ == '__main__':
    H = float(os.environ.get('HY', 1.25)); top = H + .78
    hat = [tube([0, top - .02, -.02], '#ffffff', .46, .44, .26)] + [ball([np.cos(a) * .27, top + .28, np.sin(a) * .27 - .02], '#fdfdfd', [.3, .27, .3]) for a in np.arange(5) * 2 * np.pi / 5] + [ball([0, top + .36, -.02], '#ffffff', [.34, .28, .34])] + [tube([0, top - .13, -.02], '#e4473c', .47, .47, .07)]
    mus = [ball([s * .16, H + .2, .53], '#2c1d18', [.17, .065, .07]) for s in (-1, 1)] + [ball([s * .32, H + .25, .47], '#2c1d18', [.06, .1, .05]) for s in (-1, 1)]
    straw = [tube([0, H + .74, 0], '#e8c069', .78, .74, .05, 26), tube([0, H + .86, 0], '#efcb79', .47, .4, .26, 24), tube([0, H + .78, 0], '#e4473c', .485, .475, .08, 24)]
    W = {'1H_Axe_Offhand', 'Barbarian_Round_Shield', '1H_Axe', '2H_Axe', 'Mug', 'Barbarian_Hat', 'Barbarian_Cape'}; R = {'Knife_Offhand', '1H_Crossbow', '2H_Crossbow', 'Knife', 'Throwable', 'Rogue_Cape'}
    bake('Barbarian.glb', 'rival.bytes', W, rival, hat + mus, [('Idle', 1, 1), ('Interact', 1, 1.1), ('Cheer', 1, 1.1), ('Hit_A', 0, 1), ('Sit_Floor_Down', 0, 1.2), ('Sit_Floor_Idle', 1, 1), ('Running_A', 1, 1), ('Throw', 0, 1)])
    bake('Rogue.glb', 'hero.bytes', R, hero, straw, [('Idle', 1, 1), ('Cheer', 1, 1.1), ('Hit_A', 0, 1), ('Sit_Floor_Down', 0, 1.2), ('Sit_Floor_Idle', 1, 1), ('Jump_Full_Short', 1, 1), ('Walking_A', 1, 1), ('Interact', 1, 1)])
    V = [('Idle', 1, 1), ('Interact', 1, 1.1), ('Cheer', 1, 1.1), ('Hit_A', 0, 1), ('Sit_Floor_Down', 0, 1.2), ('Sit_Floor_Idle', 1, 1), ('Running_A', 1, 1)]; keep = lambda n, c, p: c
    if FPS == 8:
        bake('Mage.glb', 'mage.bytes', {'Spellbook', 'Spellbook_open', '1H_Wand', 'Mage_Cape'}, keep, [], V + [('Spellcast_Raise', 0, 1)])
        bake('Knight.glb', 'knight.bytes', {'1H_Sword_Offhand', 'Badge_Shield', 'Rectangle_Shield', 'Round_Shield', 'Spike_Shield', '1H_Sword', '2H_Sword', 'Knight_Cape'}, keep, [], V + [('Throw', 0, 1)])
        bake('Rogue_Hooded.glb', 'pirate.bytes', R, keep, [], V)
