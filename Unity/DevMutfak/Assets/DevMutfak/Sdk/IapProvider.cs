// Unity IAP. Verme işi App.OnBought'ta: kalıcı ürün zaten varsa, tükenen ürünün işlemi zaten işlendiyse ikinci kez verilmez.
#if DM_IAP
using System;
using DevMutfak.Core;
using DevMutfak.Game;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace DevMutfak.Sdk
{
    public sealed class IapProvider : Shopping.IProvider, IDetailedStoreListener
    {
        private const string Prefix = "com.kilimgames.devmutfak."; private IStoreController _c; private IExtensionProvider _x; private Action<BuyResult> _done; private static IapProvider _i;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] private static void Boot() { if (!Application.isEditor) Shopping.P = _i = new IapProvider(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Open() => _i?.Init();
        private void Init()
        {
            try { var b = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance()); for (int i = 0; i < Config.ItemKinds; i++) b.AddProduct(Prefix + Progress.Key((Item)i), (Item)i <= Progress.LastForever ? ProductType.NonConsumable : ProductType.Consumable); UnityPurchasing.Initialize(this, b); }
            catch (Exception e) { Debug.LogWarning("[Shop] açılamadı: " + e.Message); }
        }
        private static string KeyOf(Product p) { var id = p?.definition?.id ?? ""; return id.StartsWith(Prefix) ? id.Substring(Prefix.Length) : ""; }
        private Product Of(string key) => _c?.products.WithID(Prefix + key);
        public string Price(string key) { var p = Of(key); return p != null && p.availableToPurchase ? p.metadata?.localizedPriceString ?? "" : ""; }
        public void Buy(string key, Action<BuyResult> done) { var p = Of(key); if (p == null || !p.availableToPurchase) { done(BuyResult.Fail); return; } _done = done; _c.InitiatePurchase(p.definition.id); }
        private void Finish(BuyResult r) { var d = _done; _done = null; d?.Invoke(r); }
        /// <summary>Makbuzu olan kalıcı ürünler (yeni telefon, geri yükleme) verilir.</summary>
        private void Sync() { if (_c == null || App.I == null) return; foreach (var p in _c.products.all) if (p != null && p.hasReceipt && p.definition.type == ProductType.NonConsumable) App.I.OnBought(KeyOf(p), p.transactionID); }
        public void Restore(Action<bool> done)
        {
            if (_x == null) { done(false); return; } Action<bool, string> cb = (ok, _) => { Sync(); done(ok); };
            if (Application.platform == RuntimePlatform.IPhonePlayer) _x.GetExtension<IAppleExtensions>().RestoreTransactions(cb); else _x.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions(cb);
        }
        public void OnInitialized(IStoreController c, IExtensionProvider x) { _c = c; _x = x; try { if (Application.platform == RuntimePlatform.IPhonePlayer) x.GetExtension<IAppleExtensions>().RegisterPurchaseDeferredListener(_ => Finish(BuyResult.Pending)); } catch (Exception e) { Debug.LogWarning("[Shop] " + e.Message); } Sync(); }
        public void OnInitializeFailed(InitializationFailureReason e) => Debug.LogWarning("[Shop] " + e); public void OnInitializeFailed(InitializationFailureReason e, string m) => Debug.LogWarning("[Shop] " + e + " " + m);
        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            var p = e.purchasedProduct; if (App.I == null) return PurchaseProcessingResult.Pending; /* sonraki açılışta yine gelir */ if (_done != null) Track.Ev("iap_purchase", ("item", KeyOf(p)), ("value", (double)(p.metadata?.localizedPrice ?? 0)), ("currency", p.metadata?.isoCurrencyCode ?? "")); App.I.OnBought(KeyOf(p), p.transactionID); Finish(BuyResult.Ok); return PurchaseProcessingResult.Complete;
        }
        public void OnPurchaseFailed(Product p, PurchaseFailureReason r) => Failed(p, r); public void OnPurchaseFailed(Product p, PurchaseFailureDescription d) => Failed(p, d.reason);
        private void Failed(Product p, PurchaseFailureReason r)
        {
            Debug.LogWarning("[Shop] " + r); if (r == PurchaseFailureReason.DuplicateTransaction && p != null && p.definition.type == ProductType.NonConsumable) { App.I?.OnBought(KeyOf(p), p.transactionID); Finish(BuyResult.Ok); return; } Finish(r == PurchaseFailureReason.UserCancelled ? BuyResult.Cancel : BuyResult.Fail);
        }
    }
}
#endif
