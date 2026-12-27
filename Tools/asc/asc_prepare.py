"""App Store sayfasını doldurur (yeniden çalıştırılabilir). İNCELEMEYE GÖNDERMEZ.
Metinler, görseller, kategori, yaş beyanı, fiyat, ülkeler, inceleme notu, derleme. Ortam: APPSTORE_*, VERSION (1.0.0), STEPS (hepsi|metin|…)."""
import hashlib, os, re, sys, requests
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "store"))
from asc_iap import call, app_id, API, S, token
from listing import T, SITE
VERSION, SHOTS = os.environ.get("VERSION", "1.3.0"), os.environ.get("SHOTS", "/tmp/magaza"); BAD = []
NOTES = """Giant Juice is an offline arcade cooking game: slice falling fruit, stir the pot, serve the animals. No account or login.

AGES: a neutral age screen appears on first launch (no birthday is stored, only the band under 13 / 13-17 / 18+).
UNDER 13: every ad request is tagged child-directed and under the age of consent, max rating G, non-personalized. Purchases and outbound links are behind a parental gate and only permanent items are shown. Choose 18+ to see all eleven items; under 13 sees the six permanent ones.
ADS: Google AdMob. Rewarded ads are optional and always behind a button. Interstitials appear only between levels, never after a lost level. The app does not use the IDFA and does not track users.
IN-APP PURCHASES: finish level 1, close the egg screen, then tap the shop button on the right side of the evening screen. "Restore purchases" is at the bottom of the shop. Piggy bank holds coins saved while playing: it is listed from the start with a fill bar, and its price button turns on when the bank is three quarters full (1,125 coins, usually after about 10-13 levels). New in 1.3.0: Friend outfits and Champion knife, both permanent cosmetics in the same shop.
NOTIFICATIONS: local reminders only, asked when the first egg arrives, switchable in the pause menu. They only report things waiting in the game (an egg, a treat, the weekly league), never offers. Under 13: at most one a day and no league messages.
PRIVACY POLICY: also linked in the pause menu."""
def pages(path, params=None):
    out = []
    while path:
        d = call("GET", path, params=params); params = None; out += d["data"]; path = (d.get("links", {}).get("next") or "").replace(API, "") or None
    return out
def soft(method, path, body=None):
    r = S.request(method, API + path, headers={"Authorization": "Bearer " + token(), "Content-Type": "application/json"}, json=body, timeout=60)
    return r.status_code, (r.json() if r.text else {}), r.text
def step(name, fn):
    try: fn(); print("✓", name)
    except BaseException as e: BAD.append(name); print("!!", name, type(e).__name__, str(e)[:200])
aid = app_id(); app = call("GET", f"/v1/apps/{aid}")["data"]
EDIT = ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED", "INVALID_BINARY")
if not any(v["attributes"].get("appStoreState") in EDIT for v in pages(f"/v1/apps/{aid}/appStoreVersions")):
    call("POST", "/v1/appStoreVersions", {"data": {"type": "appStoreVersions", "attributes": {"platform": "IOS", "versionString": VERSION, "releaseType": "MANUAL", "copyright": "2026 Kilim Games"}, "relationships": {"app": {"data": {"type": "apps", "id": aid}}}}}); print("yeni sürüm açıldı", VERSION)
info = next(i for i in pages(f"/v1/apps/{aid}/appInfos") if (i["attributes"].get("state") or i["attributes"].get("appStoreState")) not in ("READY_FOR_DISTRIBUTION", "READY_FOR_SALE", "REPLACED_WITH_NEW_INFO"))
ver = next(v for v in pages(f"/v1/apps/{aid}/appStoreVersions") if v["attributes"].get("appStoreState") in ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED", "INVALID_BINARY")); vid = ver["id"]
print("ana dil", app["attributes"].get("primaryLocale"), "| sürüm", ver["attributes"]["versionString"])

def base():
    call("PATCH", f"/v1/appStoreVersions/{vid}", {"data": {"type": "appStoreVersions", "id": vid, "attributes": {"versionString": VERSION, "copyright": "2026 Kilim Games", "releaseType": "MANUAL"}}})
    call("PATCH", f"/v1/apps/{aid}", {"data": {"type": "apps", "id": aid, "attributes": {"contentRightsDeclaration": "USES_THIRD_PARTY_CONTENT"}}})
def names():
    have = {l["attributes"]["locale"]: l["id"] for l in pages(f"/v1/appInfos/{info['id']}/appInfoLocalizations")}; bad = []
    for l, t in T.items():
        a = {"name": t["name"], "subtitle": t["subtitle"], "privacyPolicyUrl": SITE + ("/gizlilik/" if l == "tr" else "/privacy/")}
        b = {"data": {"type": "appInfoLocalizations", "attributes": a}}
        if l in have: b["data"]["id"] = have[l]; c, _, x = soft("PATCH", f"/v1/appInfoLocalizations/{have[l]}", b)
        else: a["locale"] = l; b["data"]["relationships"] = {"appInfo": {"data": {"type": "appInfos", "id": info["id"]}}}; c, _, x = soft("POST", "/v1/appInfoLocalizations", b)
        print("  ad", l, c, "" if c < 300 else x[:400]); bad += [l] * (c >= 300)
    if bad: raise Exception("ad olmadı: " + ",".join(bad))
def texts():
    have = {l["attributes"]["locale"]: l["id"] for l in pages(f"/v1/appStoreVersions/{vid}/appStoreVersionLocalizations")}
    for l, t in T.items():
        a = {"description": t["desc"], "keywords": t["keywords"], "promotionalText": t["promo"], "supportUrl": SITE + ("/destek/" if l == "tr" else "/support/"), "marketingUrl": SITE + "/"}
        if t.get("new") and VERSION != "1.0.0": a["whatsNew"] = t["new"]
        b = {"data": {"type": "appStoreVersionLocalizations", "attributes": a}}
        if l in have: b["data"]["id"] = have[l]; call("PATCH", f"/v1/appStoreVersionLocalizations/{have[l]}", b)
        else: a["locale"] = l; b["data"]["relationships"] = {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": vid}}}; call("POST", "/v1/appStoreVersionLocalizations", b)
def shots():
    for l in pages(f"/v1/appStoreVersions/{vid}/appStoreVersionLocalizations"):
        loc = l["attributes"]["locale"]
        if loc not in T: continue
        sets = {s["attributes"]["screenshotDisplayType"]: s["id"] for s in pages(f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets")}
        sid = sets.get("APP_IPHONE_67") or call("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets", "attributes": {"screenshotDisplayType": "APP_IPHONE_67"}, "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": l["id"]}}}}})["data"]["id"]
        files = [open(f"{SHOTS}/{loc}/{i}.png", "rb").read() for i in range(1, 7)]; md = [hashlib.md5(d).hexdigest() for d in files]
        cur = pages(f"/v1/appScreenshotSets/{sid}/appScreenshots")
        if [c["attributes"].get("sourceFileChecksum") for c in cur] == md: print("  görseller aynı", loc); continue
        for c in cur: call("DELETE", f"/v1/appScreenshots/{c['id']}")
        for i, d in enumerate(files):
            r = call("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots", "attributes": {"fileName": f"{i + 1}.png", "fileSize": len(d)}, "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": sid}}}}})["data"]
            for o in r["attributes"]["uploadOperations"]: requests.request(o["method"], o["url"], data=d[o["offset"]:o["offset"] + o["length"]], headers={h["name"]: h["value"] for h in o["requestHeaders"]}, timeout=180).raise_for_status()
            call("PATCH", f"/v1/appScreenshots/{r['id']}", {"data": {"type": "appScreenshots", "id": r["id"], "attributes": {"uploaded": True, "sourceFileChecksum": md[i]}}})
        print("  görseller", loc)
def category():
    g = lambda i: {"data": {"type": "appCategories", "id": i}}
    call("PATCH", f"/v1/appInfos/{info['id']}", {"data": {"type": "appInfos", "id": info["id"], "relationships": {"primaryCategory": g("GAMES"), "primarySubcategoryOne": g("GAMES_CASUAL"), "primarySubcategoryTwo": g("GAMES_ACTION")}}})
def age():
    d = call("GET", f"/v1/appInfos/{info['id']}/ageRatingDeclaration")["data"]
    enum = {"alcoholTobaccoOrDrugUseOrReferences", "contests", "gamblingSimulated", "gunsOrOtherWeapons", "horrorOrFearThemes", "matureOrSuggestiveThemes", "medicalOrTreatmentInformation", "profanityOrCrudeHumor", "sexualContentGraphicAndNudity", "sexualContentOrNudity", "violenceCartoonOrFantasy", "violenceRealistic", "violenceRealisticProlongedGraphicOrSadistic"}
    skip = {"kidsAgeBand", "ageRatingOverride", "ageRatingOverrideV2", "koreaAgeRatingOverride", "developerAgeRatingInfoUrl", "gracRatingClassificationNumber"}
    a = {k: ("NONE" if k in enum else k == "advertising") for k in d["attributes"] if k not in skip}
    for _ in range(12):
        c, _x, t = soft("PATCH", f"/v1/ageRatingDeclarations/{d['id']}", {"data": {"type": "ageRatingDeclarations", "id": d["id"], "attributes": a}})
        if c == 200: print("  beyan", a); return
        m = re.search(r"attribute '(\w+)'\. Expected a (\w+)", t); n = re.search(r"attribute '(\w+)' cannot be set", t)
        if m: a[m.group(1)] = False if m.group(2) == "BOOLEAN" else "NONE"
        elif n: a.pop(n.group(1), None)
        else: raise Exception(t[:300])
    raise Exception("yaş beyanı kabul edilmedi")
def price():
    if soft("GET", f"/v1/apps/{aid}/appPriceSchedule")[0] == 200 and soft("GET", f"/v1/apps/{aid}/appPriceSchedule?include=manualPrices")[1].get("included"): return
    p = next(x["id"] for x in pages(f"/v1/apps/{aid}/appPricePoints", {"filter[territory]": "USA", "limit": 200}) if float(x["attributes"]["customerPrice"]) == 0)
    call("POST", "/v1/appPriceSchedules", {"data": {"type": "appPriceSchedules", "relationships": {"app": {"data": {"type": "apps", "id": aid}}, "baseTerritory": {"data": {"type": "territories", "id": "USA"}}, "manualPrices": {"data": [{"type": "appPrices", "id": "${f}"}]}}}, "included": [{"type": "appPrices", "id": "${f}", "attributes": {"startDate": None}, "relationships": {"appPricePoint": {"data": {"type": "appPricePoints", "id": p}}}}]})
def lands():
    c, d, _ = soft("GET", f"/v1/apps/{aid}/appAvailabilityV2"); off = ("CHN", "VNM")   # oyun lisansı ister
    if c != 200:
        t = [x["id"] for x in pages("/v1/territories", {"limit": 200})]
        call("POST", "/v2/appAvailabilities", {"data": {"type": "appAvailabilities", "attributes": {"availableInNewTerritories": True}, "relationships": {"app": {"data": {"type": "apps", "id": aid}}, "territoryAvailabilities": {"data": [{"type": "territoryAvailabilities", "id": "${%s}" % x} for x in t]}}},
             "included": [{"type": "territoryAvailabilities", "id": "${%s}" % x, "attributes": {"available": x not in off}, "relationships": {"territory": {"data": {"type": "territories", "id": x}}}} for x in t]}); return
    for t in pages(f"/v2/appAvailabilities/{d['data']['id']}/territoryAvailabilities", {"include": "territory", "limit": 200}):
        if t["relationships"]["territory"]["data"]["id"] in off and t["attributes"].get("available"): call("PATCH", f"/v1/territoryAvailabilities/{t['id']}", {"data": {"type": "territoryAvailabilities", "id": t["id"], "attributes": {"available": False}}})
def review():
    a = {"demoAccountRequired": False, "notes": NOTES}; cur = soft("GET", f"/v1/appStoreVersions/{vid}/appStoreReviewDetail")[1].get("data")
    if not (cur and cur["attributes"].get("contactPhone")):   # iletişim: aynı hesaptaki öbür oyunun inceleme kaydından; ekrana yazılmaz
        for o in pages("/v1/apps", {"limit": 50}):
            if o["id"] == aid: continue
            for v in call("GET", f"/v1/apps/{o['id']}/appStoreVersions", params={"limit": 3})["data"]:
                x = (soft("GET", f"/v1/appStoreVersions/{v['id']}/appStoreReviewDetail")[1].get("data") or {}).get("attributes") or {}
                if x.get("contactPhone"): a.update({k: x[k] for k in ("contactFirstName", "contactLastName", "contactPhone", "contactEmail") if x.get(k)}); break
            if "contactPhone" in a: break
        print("  iletişim bilgisi", "bulundu" if "contactPhone" in a else "YOK")
        if "contactPhone" not in a: BAD.append("inceleme iletişim telefonu")
    if cur: call("PATCH", f"/v1/appStoreReviewDetails/{cur['id']}", {"data": {"type": "appStoreReviewDetails", "id": cur["id"], "attributes": a}})
    else: call("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": a, "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": vid}}}}})
def build():
    b = call("GET", "/v1/builds", params={"filter[app]": aid, "filter[preReleaseVersion.version]": VERSION, "filter[processingState]": "VALID", "sort": "-uploadedDate", "limit": 1})["data"]
    if not b: raise Exception(VERSION + " derlemesi henüz yok")
    call("PATCH", f"/v1/appStoreVersions/{vid}/relationships/build", {"data": {"type": "builds", "id": b[0]["id"]}}); print("  derleme", b[0]["attributes"]["version"])
ALL = {"surum": base, "ad": names, "metin": texts, "gorsel": shots, "kategori": category, "yas": age, "fiyat": price, "ulke": lands, "inceleme": review, "derleme": build}
want = os.environ.get("STEPS", "hepsi")
for k, f in ALL.items():
    if want == "hepsi" or k in want.split(","): step(k, f)
for x in pages(f"/v1/apps/{aid}/inAppPurchasesV2", {"limit": 50}): print("ürün", x["attributes"]["productId"].split(".")[-1], x["attributes"]["state"])
print("EKSİK:", BAD or "yok (App Privacy beyanı API dışında)")
