// AdMob. Oyun derlemesi eklentiye bağımlı olmasın diye Assembly-CSharp'ta durur ve sahne açılmadan Ads.P'ye takılır.
// 13 altı: çocuk etiketi, rıza yaşı altı, "G" içerik, kişiselleştirme yok. 13-17: kişiselleştirme yok. 18+: Avrupa'da Google'ın izin penceresi (UMP); iOS'ta yine kişiselleştirme yok.
#if DM_ADMOB
using System;
using System.Collections;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using DevMutfak.Core;
using DevMutfak.Game;
using UnityEngine;

namespace DevMutfak.Sdk
{
    public sealed class AdMobProvider : Ads.IProvider
    {
#if UNITY_ANDROID
        private const string TestInter = "ca-app-pub-3940256099942544/1033173712", TestReward = "ca-app-pub-3940256099942544/5224354917", Plat = "android_";
#else
        private const string TestInter = "ca-app-pub-3940256099942544/4411468910", TestReward = "ca-app-pub-3940256099942544/1712485313", Plat = "ios_";
#endif
        private InterstitialAd _inter; private RewardedAd _reward; private bool _begun, _inited, _loadI, _loadR; private int _failI, _failR; private AgeBand _band;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot() { if (!Application.isEditor) Ads.P = new AdMobProvider(); }

        /// <summary>Kendi gerçek reklamına dokunmak politikaya aykırı: test sürümlerinde ve ads.json "live" değilken Google'ın test birimleri.</summary>
        private static bool Live => !App.TestBuild && Cfg("live") == "true" && Remote.AdsLive;
        private static string Cfg(string key) { var t = Resources.Load<TextAsset>("ads"); if (t == null) return null; var m = System.Text.RegularExpressions.Regex.Match(t.text, "\"" + key + "\"\\s*:\\s*\"?([^\",}]+)\"?"); return m.Success ? m.Groups[1].Value.Trim() : null; }

        public void Begin(int band)
        {
            if (_begun) return; _begun = true; _band = (AgeBand)band; if (_band != AgeBand.Adult) { Init(); return; }
            try { ConsentInformation.Update(new ConsentRequestParameters { TagForUnderAgeOfConsent = false }, e => { if (e != null) { Debug.LogWarning("[Ads] izin bilgisi: " + e.Message); Init(); return; } ConsentForm.LoadAndShowConsentFormIfRequired(e2 => { if (e2 != null) Debug.LogWarning("[Ads] izin penceresi: " + e2.Message); if (ConsentInformation.CanRequestAds()) Init(); Choice(); }); }); }
            catch (Exception e) { Debug.LogWarning("[Ads] izin: " + e.Message); Init(); }
        }
        /// <summary>İzin gereken ülkede ayarlarda "Reklam izni" düğmesi görünür; oyuncu kararını istediği an değiştirir.</summary>
        private static void Choice() { if (ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required) Ads.Choices = () => ConsentForm.ShowPrivacyOptionsForm(e => { if (e != null) Debug.LogWarning("[Ads] izin penceresi: " + e.Message); }); }
        private void Init()
        {
            bool kid = _band == AgeBand.Under13, minor = _band != AgeBand.Adult;
#pragma warning disable 618
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
#pragma warning restore 618
            MobileAds.SetRequestConfiguration(new RequestConfiguration { TagForChildDirectedTreatment = kid ? TagForChildDirectedTreatment.True : TagForChildDirectedTreatment.False, TagForUnderAgeOfConsent = minor ? TagForUnderAgeOfConsent.True : TagForUnderAgeOfConsent.False, MaxAdContentRating = kid ? MaxAdContentRating.G : MaxAdContentRating.PG });
            MobileAds.Initialize(_ => { _inited = true; LoadInter(); LoadReward(); });
        }
        /// <summary>iOS'ta izleme izni sorulmaz ve App Store'da "takip yok" beyan edildi: orada yetişkine de kişiselleştirilmemiş reklam istenir.</summary>
#if UNITY_IOS
        private const bool NoTrack = true;
#else
        private const bool NoTrack = false;
#endif
        private AdRequest Request() { var r = new AdRequest(); if (NoTrack || _band != AgeBand.Adult) r.Extras.Add("npa", "1"); return r; }
        private static void Later(int n, Action a) { if (App.I != null) App.I.StartCoroutine(Wait(Mathf.Min(120f, 5f * (1 << Mathf.Min(n, 5))), a)); }
        private static IEnumerator Wait(float s, Action a) { yield return new WaitForSecondsRealtime(s); a(); }

        private void LoadInter()
        {
            if (!_inited || _loadI || _inter != null) return; _loadI = true;
            InterstitialAd.Load(Live ? Cfg(Plat + "interstitial") ?? TestInter : TestInter, Request(), (ad, err) => { _loadI = false; if (err == null && ad != null) { _inter = ad; _failI = 0; return; } Debug.LogWarning("[Ads] geçiş yüklenemedi: " + err?.GetMessage()); Later(_failI++, LoadInter); });
        }
        private void LoadReward()
        {
            if (!_inited || _loadR || _reward != null) return; _loadR = true;
            RewardedAd.Load(Live ? Cfg(Plat + "rewarded") ?? TestReward : TestReward, Request(), (ad, err) => { _loadR = false; if (err == null && ad != null) { _reward = ad; _failR = 0; return; } Debug.LogWarning("[Ads] ödüllü yüklenemedi: " + err?.GetMessage()); Later(_failR++, LoadReward); });
        }
        public bool InterReady => _inter != null && _inter.CanShowAd(); public bool RewardReady => _reward != null && _reward.CanShowAd();
        private static void Paid(string kind, AdValue v) { if (v != null) Track.Ev("ad_paid", ("kind", kind), ("value", v.Value / 1000000.0), ("currency", v.CurrencyCode ?? "")); }

        public void Inter(Action done)
        {
            var ad = _inter; _inter = null; if (ad == null || !ad.CanShowAd()) { LoadInter(); done(); return; } bool fired = false; void End() { if (fired) return; fired = true; ad.Destroy(); LoadInter(); done(); }
            ad.OnAdFullScreenContentClosed += End; ad.OnAdFullScreenContentFailed += _ => End(); ad.OnAdPaid += v => Paid("inter", v); ad.Show();
        }
        public void Reward(Action<bool> done)
        {
            var ad = _reward; _reward = null; if (ad == null || !ad.CanShowAd()) { LoadReward(); done(false); return; } bool earned = false, fired = false; void End() { if (fired) return; fired = true; ad.Destroy(); LoadReward(); done(earned); }
            ad.OnAdFullScreenContentClosed += End; ad.OnAdFullScreenContentFailed += _ => End(); ad.OnAdPaid += v => Paid("reward", v); ad.Show(_ => earned = true);
        }
    }
}
#endif
