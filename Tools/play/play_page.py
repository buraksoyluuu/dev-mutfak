"""Google Play mağaza sayfası: 6 dilde metin, ikon, tanıtım görseli, 6 ekran görüntüsü, iletişim. Yayına ya da incelemeye göndermez.
python play_page.py gorsel <çıktı>  → yalnız görselleri çizer ·  python play_page.py yaz → Play'e yazar"""
import json, os, sys
R = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, R + "/../store")
from PIL import Image, ImageDraw, ImageFont
from listing import T, SITE
import gorsel
LANG = {"en-US": "en-US", "tr": "tr-TR", "de-DE": "de-DE", "es-ES": "es-ES", "fr-FR": "fr-FR", "pt-BR": "pt-BR"}
SHORT = {"en-US": "Slice giant fruit, stir the pot, serve the animals and beat four rival chefs!",
 "tr": "Dev meyveleri kes, kazanı karıştır, hayvanlara servis et, rakip aşçıları geç!",
 "de-DE": "Schneide Riesenobst, rühr den Topf, bediene Tiere, besiege die Rivalen!",
 "es-ES": "¡Corta fruta gigante, remueve la olla, sirve a los animales y gana a los chefs!",
 "fr-FR": "Coupe des fruits géants, remue la marmite, sers les animaux, bats les chefs !",
 "pt-BR": "Corte frutas gigantes, mexa a panela, sirva os bichos e vença os chefs rivais!"}
assert all(len(x) <= 80 for x in SHORT.values())
ICON = R + "/../../Unity/DevMutfak/Assets/DevMutfak/Icon/icon.png"
def feature(l):
    a, b = gorsel.h2("#ffb23f"), gorsel.h2("#e8622c"); g = Image.new("RGB", (1, 500)); [g.putpixel((0, y), tuple(int(p + (q - p) * y / 500) for p, q in zip(a, b))) for y in range(500)]; im = g.resize((1024, 500))
    o = Image.new("RGBA", im.size); d = ImageDraw.Draw(o); [d.ellipse((x - r, y - r, x + r, y + r), fill=(255, 255, 255, 34)) for x, y, r in ((90, 70, 110), (520, 470, 150), (980, 40, 120))]; im.paste(o, (0, 0), o)
    for i, (x, y, w) in ((0, (610, 60, 190)), (3, (815, 110, 190))):
        s = Image.open(f"{R}/../store/ham/{i + 1}.png").convert("RGB"); h = round(s.height * w / s.width); s = s.resize((w, h), Image.LANCZOS); m = Image.new("L", (w * 4, h * 4)); ImageDraw.Draw(m).rounded_rectangle((0, 0, w * 4 - 1, h * 4 - 1), 88, fill=255)
        ImageDraw.Draw(im).rounded_rectangle((x - 7, y - 7, x + w + 7, y + h + 7), 28, fill="#fffaf0"); im.paste(s, (x, y), m.resize((w, h)))
    name = T[l]["name"].split(":")[0]; d = ImageDraw.Draw(im); size = 108
    while d.textlength(name, font=ImageFont.truetype(gorsel.F, size)) > 500: size -= 2
    f = ImageFont.truetype(gorsel.F, size); d.text((50, 206), name, font=f, fill="#8a2f12", anchor="lm"); d.text((50, 200), name, font=f, fill="white", anchor="lm")
    sub = T[l]["subtitle"]; size = 40
    while d.textlength(sub, font=ImageFont.truetype(gorsel.F, size)) > 500: size -= 1
    d.text((52, 292), sub, font=ImageFont.truetype(gorsel.F, size), fill="#fff3d6", anchor="lm"); return im
def draw(out):
    for l in LANG:
        p = f"{out}/{l}"; os.makedirs(p, exist_ok=True); feature(l).save(p + "/feature.png")
        for i, t in enumerate(gorsel.CAP[l]): gorsel.one(i, t).crop((0, 0, 1290, 2580)).save(f"{p}/{i + 1}.png")   # Play: uzun kenar en çok 2 kat
    Image.open(ICON).convert("RGB").resize((512, 512), Image.LANCZOS).save(out + "/icon.png")
def write(out):
    from google.oauth2 import service_account
    from google.auth.transport.requests import AuthorizedSession
    s = AuthorizedSession(service_account.Credentials.from_service_account_info(json.loads(os.environ["GOOGLE_PLAY_JSON"]), scopes=["https://www.googleapis.com/auth/androidpublisher"]))
    A = "androidpublisher/v3/applications/com.kilimgames.devmutfak/edits"; H = "https://androidpublisher.googleapis.com/"
    def call(m, u, **k):
        r = s.request(m, H + u, timeout=120, **k)
        if not r.ok: sys.exit(f"HATA {m} {u.split('edits')[-1]} {r.status_code} {r.text[:600]}")
        return r.json() if r.text else {}
    e = f"{A}/{call('POST', A, json={})['id']}"
    for l, g in LANG.items():
        call("PUT", f"{e}/listings/{g}", json={"language": g, "title": T[l]["name"], "shortDescription": SHORT[l], "fullDescription": T[l]["desc"]})
        for kind, files in (("icon", ["icon.png"]), ("featureGraphic", [l + "/feature.png"]), ("phoneScreenshots", [f"{l}/{i}.png" for i in range(1, 7)])):
            call("DELETE", f"{e}/listings/{g}/{kind}")
            for f in files: call("POST", f"upload/{e}/listings/{g}/{kind}?uploadType=media", data=open(f"{out}/{f}", "rb").read(), headers={"Content-Type": "image/png"})
        print("yazıldı", g)
    call("PATCH", e + "/details", json={"defaultLanguage": "en-US", "contactEmail": "minikfabrika.destek@gmail.com", "contactWebsite": SITE + "/"})
    r = s.post(f"{H}{e}:commit", params={"changesNotSentForReview": "true"})
    if not r.ok and "changesNotSentForReview" in r.text: r = s.post(f"{H}{e}:commit")
    print("kaydedildi" if r.ok else f"HATA kayıt {r.status_code} {r.text[:600]}"); sys.exit(0 if r.ok else 1)
def probe():
    from google.oauth2 import service_account
    from google.auth.transport.requests import AuthorizedSession
    s = AuthorizedSession(service_account.Credentials.from_service_account_info(json.loads(os.environ["GOOGLE_PLAY_JSON"]), scopes=["https://www.googleapis.com/auth/androidpublisher"]))
    U = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/com.kilimgames.devmutfak/edits"
    for name, f in (("bos", None), ("iletisim", lambda e: s.patch(e + "/details", json={"defaultLanguage": "en-US", "contactEmail": "minikfabrika.destek@gmail.com"})), ("metin", lambda e: s.put(e + "/listings/en-US", json={"language": "en-US", "title": T["en-US"]["name"], "shortDescription": SHORT["en-US"], "fullDescription": T["en-US"]["desc"]}))):
        for q in ({}, {"changesNotSentForReview": "true"}):
            e = f"{U}/{s.post(U, json={}).json()['id']}"; a = f(e).status_code if f else "-"; c = s.post(e + ":commit", params=q); print("DENEME", name, q, a, c.status_code, "" if c.ok else c.json()["error"]["message"][:300])
            if c.ok: break
if __name__ == "__main__":
    if sys.argv[1] == "dene": probe(); sys.exit()
    out = sys.argv[2] if len(sys.argv) > 2 else "/tmp/play"; os.makedirs(out, exist_ok=True); draw(out)
    if sys.argv[1] == "yaz": write(out)
