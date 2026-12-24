"""Google Play: uygulama içi ürünleri açar/listeler (servis hesabıyla). Var olana dokunmaz.
Ürün tablosu App Store betiğiyle ortaktır (Tools/asc/asc_iap.py)."""
import json, os, re, sys
from google.oauth2 import service_account
from google.auth.transport.requests import AuthorizedSession
src = open(os.path.join(os.path.dirname(__file__), "..", "asc", "asc_iap.py"), encoding="utf8").read()
ns = {}; exec(src[src.index("BUNDLE ="):src.index("REVIEW_NOTE")], ns)
PKG, LOC, PRODUCTS = ns["BUNDLE"], ("en-US", "tr-TR", "de-DE", "es-ES", "fr-FR", "pt-BR"), ns["PRODUCTS"]
s = AuthorizedSession(service_account.Credentials.from_service_account_info(json.loads(os.environ["GOOGLE_PLAY_JSON"]), scopes=["https://www.googleapis.com/auth/androidpublisher"]))
U = f"https://androidpublisher.googleapis.com/androidpublisher/v3/applications/{PKG}/inappproducts"
r = s.get(U); print("liste", r.status_code, "" if r.ok else r.text[:500])
have = {x["sku"] for x in r.json().get("inappproduct", [])} if r.ok else set()
bad = 0
for k, (_, usd, t) in PRODUCTS.items():
    sku = f"{PKG}.{k}"
    if sku in have: print("var:", sku); continue
    b = {"packageName": PKG, "sku": sku, "status": "active", "purchaseType": "managedUser", "defaultLanguage": "en-US",
         "defaultPrice": {"currency": "USD", "priceMicros": str(round(float(usd) * 1e6))},
         "listings": {l: {"title": a, "description": d} for l, (a, d) in zip(LOC, t)}}
    r = s.post(U, params={"autoConvertMissingPrices": "true"}, json=b); print(sku, r.status_code, "" if r.ok else r.text[:400]); bad += not r.ok
    if bad and not have: break
sys.exit(1 if bad else 0)
