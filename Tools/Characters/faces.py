#!/usr/bin/env python3
"""Pişmiş karakterlerden yuvarlak yüz resmi. kullanım: faces.py <chars klasörü> <ui klasörü> ad:renk:merkezY:yarıçap ..."""
import sys, struct
import numpy as np
from PIL import Image, ImageDraw
for a in sys.argv[3:]:
    n, bg, cy, rad = a.split(':'); cy, rad = float(cy), float(rad); b = open(f'{sys.argv[1]}/{n}.bytes', 'rb').read(); V, T, C = struct.unpack('<HHH', b[4:10]); lo = np.array(struct.unpack('<3f', b[10:22])); hi = np.array(struct.unpack('<3f', b[22:34])); o = 34
    tri = np.frombuffer(b, '<u2', T * 3, o).reshape(-1, 3); o += T * 6; col = np.frombuffer(b, 'u1', V * 3, o).reshape(-1, 3) / 255; o += V * 3; o += 1 + b[o] + 7
    p = np.frombuffer(b, '<u2', V * 3, o).reshape(-1, 3) / 65535 * (hi - lo) + lo; nn = np.frombuffer(b, 'i1', V * 3, o + V * 6).reshape(-1, 3) / 127
    y = np.radians(18); R = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]]); p = p @ R.T; nn = nn @ R.T; S = 640; xy = np.stack([(p[:, 0] / rad + 1) * S / 2, (1 - (p[:, 1] - cy) / rad) * S / 2], 1); L = np.array([-.35, .6, .72]); L /= np.linalg.norm(L)
    im = Image.new('RGB', (S, S), bg); d = ImageDraw.Draw(im); face = nn[tri].mean(1); z = p[tri][:, :, 2].mean(1)
    for k in np.argsort(z):
        if face[k, 2] < -.05: continue
        c = col[tri[k]].mean(0) * (.62 + .5 * max(0, face[k] @ L)); f = tuple((c.clip(0, 1) * 255).astype(int)); d.polygon([tuple(q) for q in xy[tri[k]]], fill=f, outline=f)
    m = Image.new('L', (S, S), 0); ImageDraw.Draw(m).ellipse((8, 8, S - 8, S - 8), fill=255); r = Image.new('RGBA', (S, S)); r.paste(im, (0, 0), m); ImageDraw.Draw(r).ellipse((8, 8, S - 8, S - 8), outline=(64, 39, 44, 255), width=22); r.resize((160, 160), Image.LANCZOS).save(f'{sys.argv[2]}/face_{n}.png')
