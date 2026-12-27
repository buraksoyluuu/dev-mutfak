"""1.x sürümünü ve hazır yeni ürünleri App Store incelemesine gönderir. Yalnız Burak'ın açık onayıyla çalıştırılır. Yayın elle yapılır."""
import os
from asc_iap import call, app_id
VERSION = os.environ["VERSION"]; aid = app_id()
v = next(x for x in call("GET", f"/v1/apps/{aid}/appStoreVersions", params={"limit": 20})["data"] if x["attributes"]["versionString"] == VERSION)
print("sürüm", VERSION, v["attributes"]["appStoreState"], v["attributes"]["releaseType"]); assert v["attributes"]["releaseType"] == "MANUAL"
b = call("GET", f"/v1/appStoreVersions/{v['id']}/build")["data"]; print("derleme", b["attributes"]["version"])
for x in call("GET", f"/v1/apps/{aid}/inAppPurchasesV2", params={"limit": 50})["data"]:
    if x["attributes"]["state"] == "READY_TO_SUBMIT":
        call("POST", "/v1/inAppPurchaseSubmissions", {"data": {"type": "inAppPurchaseSubmissions", "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": x["id"]}}}}}); print("ürün gönderildi", x["attributes"]["productId"])
if v["attributes"]["appStoreState"] in ("PREPARE_FOR_SUBMISSION", "READY_FOR_REVIEW", "REJECTED", "DEVELOPER_REJECTED"):
    open_ = [s for s in call("GET", "/v1/reviewSubmissions", params={"filter[app]": aid, "filter[platform]": "IOS", "filter[state]": "READY_FOR_REVIEW"})["data"]]
    sid = open_[0]["id"] if open_ else call("POST", "/v1/reviewSubmissions", {"data": {"type": "reviewSubmissions", "attributes": {"platform": "IOS"}, "relationships": {"app": {"data": {"type": "apps", "id": aid}}}}})["data"]["id"]
    if not call("GET", f"/v1/reviewSubmissions/{sid}/items")["data"]:
        call("POST", "/v1/reviewSubmissionItems", {"data": {"type": "reviewSubmissionItems", "relationships": {"reviewSubmission": {"data": {"type": "reviewSubmissions", "id": sid}}, "appStoreVersion": {"data": {"type": "appStoreVersions", "id": v["id"]}}}}})
    print("inceleme", call("PATCH", f"/v1/reviewSubmissions/{sid}", {"data": {"type": "reviewSubmissions", "id": sid, "attributes": {"submitted": True}}})["data"]["attributes"]["state"])
print("son durum", call("GET", f"/v1/appStoreVersions/{v['id']}")["data"]["attributes"]["appStoreState"])
for x in call("GET", f"/v1/apps/{aid}/inAppPurchasesV2", params={"limit": 50})["data"]: print("ürün", x["attributes"]["productId"].split(".")[-1], x["attributes"]["state"])
