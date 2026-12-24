"""Google Play: uygulama içi ürünleri açar/listeler (servis hesabıyla). Var olana dokunmaz.
Ürün tablosu App Store betiğiyle ortaktır (Tools/asc/asc_iap.py)."""
import json, os, re, sys
from google.oauth2 import service_account
from google.auth.transport.requests import AuthorizedSession
src = open(os.path.join(os.path.dirname(__file__), "..", "asc", "asc_iap.py"), encoding="utf8").read()
ns = {}; exec(src[src.index("BUNDLE ="):src.index("REVIEW_NOTE")], ns)
PKG, LOC, PRODUCTS = ns["BUNDLE"], ("en-US", "tr-TR", "de-DE", "es-ES", "fr-FR", "pt-BR"), ns["PRODUCTS"]
s = AuthorizedSession(service_account.Credentials.from_service_account_info(json.loads(os.environ["GOOGLE_PLAY_JSON"]), scopes=["https://www.googleapis.com/auth/androidpublisher"]))
print("hesap mf mi:", json.loads(os.environ["GOOGLE_PLAY_JSON"])["client_email"].startswith("mf-"))
B = f"https://androidpublisher.googleapis.com/androidpublisher/v3/applications/{PKG}"
r = s.get(B + "/oneTimeProducts", params={"pageSize": 100}); print("liste", r.status_code, "" if r.ok else r.text[:500])
have = {x["productId"] for x in r.json().get("oneTimeProducts", [])} if r.ok and r.text else set()
def money(v, c): u, f = v.split("."); return {"currencyCode": c, "units": u, "nanos": int(f) * 10**7}
bad = 0
for k, (_, usd, t) in PRODUCTS.items():
    sku = f"{PKG}.{k}"
    if sku in have: print("var:", sku); continue
    c = s.post(B + "/pricing:convertRegionPrices", json={"price": money(usd, "USD")})
    if not c.ok:
        print("fiyat", c.status_code, c.text[:400]); bad = 1
        x = s.patch(f"{B}/onetimeproducts/{sku}", params={"allowMissing": "true", "updateMask": "listings", "regionsVersion.version": "2025/03"}, json={}); print("yazma denemesi (boş)", x.status_code, x.text[:300])
        x = s.get(f"{B}/subscriptions"); print("abonelik listesi", x.status_code, x.text[:200])
        break
    c = c.json(); other = c.get("convertedOtherRegionsPrice", {})
    b = {"packageName": PKG, "productId": sku, "listings": [{"languageCode": l, "title": a, "description": d} for l, (a, d) in zip(LOC, t)],
         "purchaseOptions": [{"purchaseOptionId": "satin-al", "buyOption": {"legacyCompatible": True},
             "regionalPricingAndAvailabilityConfigs": [{"regionCode": g, "price": v["price"], "availability": "AVAILABLE"} for g, v in c["convertedRegionPrices"].items()],
             "newRegionsConfig": {"usdPrice": other["usdPrice"], "eurPrice": other["eurPrice"], "availability": "AVAILABLE"}}]}
    r = s.patch(f"{B}/onetimeproducts/{sku}", params={"allowMissing": "true", "updateMask": "listings,purchaseOptions", "regionsVersion.version": c["regionVersion"]["version"]}, json=b)
    print(sku, r.status_code, "" if r.ok else r.text[:600]); bad += not r.ok
    if not r.ok: break
    a = s.post(f"{B}/oneTimeProducts/{sku}/purchaseOptions:batchUpdateStates", json={"requests": [{"activatePurchaseOptionRequest": {"packageName": PKG, "productId": sku, "purchaseOptionId": "satin-al"}}]})
    print("  satışa açıldı" if a.ok else f"  açılamadı {a.status_code} {a.text[:400]}"); bad += not a.ok
sys.exit(1 if bad else 0)
