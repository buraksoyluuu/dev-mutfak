"""App Store Connect: uygulama içi satın alma ürünlerini listele / oluştur (API anahtarıyla, tarayıcısız).

Kullanım (CI): python asc_iap.py list | create | screenshots <png>
Ortam: APPSTORE_KEY_ID, APPSTORE_ISSUER_ID, APPSTORE_P8 (base64 ya da düz PEM)
"""
import base64, json, os, sys, time, hashlib
import jwt, requests

BUNDLE = "com.kilimgames.devmutfak"
API = "https://api.appstoreconnect.apple.com"
LOC = ("en-US", "tr", "de-DE", "es-ES", "fr-FR", "pt-BR")
# anahtar: (kalıcı mı, USD, {dil: (ad ≤30, açıklama ≤45)})
PRODUCTS = {
    "starter": (True, "1.99", [("Starter pack", "1 Frenzy + 1 Giant bell every day"), ("Başlangıç paketi", "Her gün 1 Çılgın + 1 Dev zili"), ("Starterpaket", "Täglich 1 Turbo + 1 Glocke"), ("Paquete inicial", "1 Frenesí + 1 Campana al día"), ("Pack de départ", "1 Frénésie + 1 Cloche par jour"), ("Pacote inicial", "1 Frenesi + 1 Sino por dia")]),
    "noads": (True, "4.99", [("No ads", "No ads, rewards right away"), ("Reklamsız", "Reklam yok, ödüller hemen senin"), ("Ohne Werbung", "Keine Werbung, Belohnung sofort"), ("Sin anuncios", "Sin anuncios, premios al instante"), ("Sans pub", "Sans pub, récompenses directes"), ("Sem anúncios", "Sem anúncios, prêmios na hora")]),
    "skin": (True, "0.99", [("Dragon knife", "Fire bursts with every cut"), ("Ejder bıçağı", "Her kesikte ateş patlar"), ("Drachenmesser", "Feuer bei jedem Schnitt"), ("Cuchillo dragón", "Fuego en cada corte"), ("Couteau dragon", "Du feu à chaque coupe"), ("Faca de dragão", "Fogo a cada corte")]),
    "costume": (True, "2.99", [("Rival costumes", "Play as the Knight, the Mage or Swipe"), ("Rakip kostümleri", "Şövalye, Sihirbaz ve Kapkaç ol"), ("Rivalen-Kostüme", "Drei Kostüme deiner Rivalen"), ("Trajes de rivales", "Tres trajes de tus rivales"), ("Costumes des rivaux", "Trois costumes de tes rivaux"), ("Trajes dos rivais", "Três trajes dos seus rivais")]),
    "bag": (False, "0.99", [("Power pack", "5 Frenzy + 5 Giant bells"), ("Joker paketi", "5 Çılgın + 5 Dev zili"), ("Kraftpaket", "5 Turbo + 5 Glocken"), ("Paquete de poderes", "5 Frenesí + 5 Campanas"), ("Pack de pouvoirs", "5 Frénésie + 5 Cloches"), ("Pacote de poderes", "5 Frenesi + 5 Sinos")]),
    "piggy": (False, "2.99", [("Piggy bank", "Coins you saved while playing"), ("Kumbara", "Oynadıkça biriken jetonlar"), ("Sparschwein", "Beim Spielen gesparte Münzen"), ("Hucha", "Monedas ahorradas al jugar"), ("Tirelire", "Pièces gagnées en jouant"), ("Cofrinho", "Moedas guardadas ao jogar")]),
    "bagbig": (False, "2.99", [("Big power pack", "18 Frenzy + 18 Giant bells"), ("Büyük joker paketi", "18 Çılgın + 18 Dev zili"), ("Großes Kraftpaket", "18 Turbo + 18 Glocken"), ("Gran paquete de poderes", "18 Frenesí + 18 Campanas"), ("Grand pack de pouvoirs", "18 Frénésie + 18 Cloches"), ("Pacotão de poderes", "18 Frenesi + 18 Sinos")]),
    "deal": (False, "0.99", [("Daily deal", "3 Frenzy + 3 Giant bells + coins"), ("Günlük fırsat", "3 Çılgın + 3 Dev zili + jeton"), ("Tagesangebot", "3 Turbo + 3 Glocken + Münzen"), ("Oferta del día", "3 Frenesí + 3 Campanas + monedas"), ("Offre du jour", "3 Frénésie + 3 Cloches + pièces"), ("Oferta do dia", "3 Frenesi + 3 Sinos + moedas")]),
    "card": (False, "2.99", [("7-day card", "Powers and coins every day for 7 days"), ("7 günlük kart", "7 gün boyunca her gün güç ve jeton"), ("7-Tage-Karte", "7 Tage lang Kräfte und Münzen"), ("Tarjeta de 7 días", "Poderes y monedas durante 7 días"), ("Carte 7 jours", "Pouvoirs et pièces pendant 7 jours"), ("Cartão de 7 dias", "Poderes e moedas por 7 dias")]),
    "petwear": (True, "2.99", [("Friend outfits", "Hat, shades and cape for all 8 friends"), ("Dost kostümleri", "8 dosta şapka, gözlük ve pelerin"), ("Freunde-Outfits", "Hut, Brille, Umhang für 8 Freunde"), ("Trajes de amigos", "Gorro, gafas y capa para 8 amigos"), ("Tenues des amis", "Chapeau, lunettes, cape pour 8 amis"), ("Trajes dos amigos", "Chapéu, óculos e capa para 8 amigos")]),
    "cupknife": (True, "1.99", [("Champion knife", "Stars fly with every cut"), ("Kupa bıçağı", "Her kesikte yıldızlar saçılır"), ("Pokalmesser", "Sterne bei jedem Schnitt"), ("Cuchillo campeón", "Estrellas en cada corte"), ("Couteau champion", "Des étoiles à chaque coupe"), ("Faca campeã", "Estrelas a cada corte")]),
}
REVIEW_NOTE = "Open the shop with the button on the home screen and tap the item. Players under 13 pass a parental gate first and only see the permanent items."


def token():
    import re
    raw = os.environ["APPSTORE_P8"].strip()
    if "PRIVATE KEY" not in raw:
        raw = base64.b64decode(raw).decode()
    body = re.sub(r"\s+", "", re.sub(r"-----(BEGIN|END) PRIVATE KEY-----", "", raw))
    p8 = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(body[i:i + 64] for i in range(0, len(body), 64)) + "\n-----END PRIVATE KEY-----\n"
    now = int(time.time())
    return jwt.encode({"iss": os.environ["APPSTORE_ISSUER_ID"], "iat": now, "exp": now + 1100, "aud": "appstoreconnect-v1"},
                      p8, algorithm="ES256", headers={"kid": os.environ["APPSTORE_KEY_ID"], "typ": "JWT"})


S = requests.Session()


def call(method, path, body=None, params=None):
    r = S.request(method, API + path, headers={"Authorization": "Bearer " + token(), "Content-Type": "application/json"},
                  data=json.dumps(body) if body is not None else None, params=params, timeout=60)
    if r.status_code >= 400:
        print("HATA", method, path, r.status_code, r.text[:1500])
        r.raise_for_status()
    return r.json() if r.text else {}


def app_id():
    d = call("GET", "/v1/apps", params={"filter[bundleId]": BUNDLE})
    return d["data"][0]["id"]


def existing(aid):
    out = {}
    d = call("GET", f"/v1/apps/{aid}/inAppPurchasesV2", params={"limit": 200})
    for x in d["data"]:
        out[x["attributes"]["productId"]] = x
    return out


def list_():
    aid = app_id()
    for pid, x in existing(aid).items():
        a = x["attributes"]
        print(pid, a.get("state"), a.get("name"), x["id"])


def price_point(iap_id, usd):
    url = f"/v2/inAppPurchases/{iap_id}/pricePoints"
    params = {"filter[territory]": "USA", "limit": 200}
    while True:
        d = call("GET", url, params=params)
        for p in d["data"]:
            if p["attributes"]["customerPrice"] in (usd, usd + "0"):
                return p["id"]
        nxt = d.get("links", {}).get("next")
        if not nxt:
            break
        url, params = nxt.replace(API, ""), None
    raise SystemExit("fiyat noktası yok: " + usd)


def create():
    aid = app_id()
    have = existing(aid)
    terr = [t["id"] for t in call("GET", "/v1/territories", params={"limit": 200})["data"]]
    for key, (forever, usd, texts) in PRODUCTS.items():
        pid = BUNDLE + "." + key; ref = texts[0][0]
        if pid in have:
            st = have[pid]["attributes"].get("state")
            print("var:", pid, st)
            if st in ("WAITING_FOR_REVIEW", "IN_REVIEW", "APPROVED", "PENDING_BINARY_APPROVAL"):
                continue   # incelemedeki ürün değiştirilemez
            iid = have[pid]["id"]
        else:
            d = call("POST", "/v2/inAppPurchases", {"data": {"type": "inAppPurchases", "attributes": {
                "name": ref, "productId": pid, "inAppPurchaseType": "NON_CONSUMABLE" if forever else "CONSUMABLE", "reviewNote": REVIEW_NOTE, "familySharable": False},
                "relationships": {"app": {"data": {"type": "apps", "id": aid}}}}})
            iid = d["data"]["id"]
            print("oluştu:", pid, iid)
        # yerelleştirmeler
        locs = {x["attributes"]["locale"] for x in call("GET", f"/v2/inAppPurchases/{iid}/inAppPurchaseLocalizations")["data"]}
        for loc, (n, dsc) in zip(LOC, texts):
            if loc in locs:
                continue
            call("POST", "/v1/inAppPurchaseLocalizations", {"data": {"type": "inAppPurchaseLocalizations",
                "attributes": {"locale": loc, "name": n, "description": dsc},
                "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": iid}}}}})
            print("  yerel:", loc)
        # fiyat (ABD tabanlı, diğer ülkeler otomatik eşdeğer)
        try:
            call("GET", f"/v2/inAppPurchases/{iid}/iapPriceSchedule")
            sched = True
        except Exception:
            sched = False
        if not sched:
            pp = price_point(iid, usd)
            call("POST", "/v1/inAppPurchasePriceSchedules", {
                "data": {"type": "inAppPurchasePriceSchedules",
                         "relationships": {"inAppPurchase": {"data": {"type": "inAppPurchases", "id": iid}},
                                           "baseTerritory": {"data": {"type": "territories", "id": "USA"}},
                                           "manualPrices": {"data": [{"type": "inAppPurchasePrices", "id": "${p0}"}]}}},
                "included": [{"type": "inAppPurchasePrices", "id": "${p0}",
                              "attributes": {"startDate": None},
                              "relationships": {"inAppPurchasePricePoint": {"data": {"type": "inAppPurchasePricePoints", "id": pp}}}}]})
            print("  fiyat:", usd)
        # tüm ülkelerde satış
        try:
            call("GET", f"/v2/inAppPurchases/{iid}/inAppPurchaseAvailability")
            avail = True
        except Exception:
            avail = False
        if not avail:
            call("POST", "/v1/inAppPurchaseAvailabilities", {"data": {"type": "inAppPurchaseAvailabilities",
                "attributes": {"availableInNewTerritories": True},
                "relationships": {"inAppPurchase": {"data": {"type": "inAppPurchases", "id": iid}},
                                  "availableTerritories": {"data": [{"type": "territories", "id": t} for t in terr]}}}})
            print("  ülkeler:", len(terr))


def screenshots(png):
    """İnceleme ekran görüntüsü (her ürüne aynı ebeveyn kartı görseli)."""
    data = open(png, "rb").read()
    aid = app_id()
    for pid, x in existing(aid).items():
        iid = x["id"]
        try:
            cur = call("GET", f"/v2/inAppPurchases/{iid}/appStoreReviewScreenshot")
            if cur.get("data"):
                print("ekran var:", pid); continue
        except Exception:
            pass
        r = call("POST", "/v1/inAppPurchaseAppStoreReviewScreenshots", {"data": {"type": "inAppPurchaseAppStoreReviewScreenshots",
            "attributes": {"fileName": "review.png", "fileSize": len(data)},
            "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": iid}}}}})
        sid = r["data"]["id"]
        for op in r["data"]["attributes"]["uploadOperations"]:
            chunk = data[op["offset"]:op["offset"] + op["length"]]
            requests.request(op["method"], op["url"], data=chunk, headers={h["name"]: h["value"] for h in op["requestHeaders"]}, timeout=120).raise_for_status()
        call("PATCH", f"/v1/inAppPurchaseAppStoreReviewScreenshots/{sid}", {"data": {"type": "inAppPurchaseAppStoreReviewScreenshots", "id": sid,
            "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
        print("ekran yüklendi:", pid)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "list"
    {"list": list_, "create": create}.get(cmd, lambda: screenshots(sys.argv[2]))()
    if cmd != "list":
        list_()
