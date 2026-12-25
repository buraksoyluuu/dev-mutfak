// Firebase: Analytics (olaylar), Crashlytics (çökme/hata) ve Remote Config (zorunlu / isteğe bağlı güncelleme).
// AdMobProvider gibi Assembly-CSharp'ta durur; oyun derlemesi SDK'ya bağımlı olmaz, yalnız Track.Sink ve
// App.RemoteConfig kancalarını kullanır. Çocuk ayarları sabittir: reklam depolama/kişiselleştirme rızası "reddedildi",
// 13 altında Analytics tamamen kapalıdır (çökme kaydı kalır); reklam kimliği toplanmaz (Info.plist / AndroidManifest bayrakları), olaylara kişisel veri ya da installId eklenmez.
#if DM_FIREBASE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using DevMutfak.Game;
using UnityEngine;

namespace DevMutfak.Sdk
{
    public static class FirebaseBoot
    {
        private static bool _ready;
        /// <summary>null: yaş daha bilinmiyor (olaylar bekler). false: 13 altı, hiçbir istatistik gönderilmez. true: 13 ve üstü.</summary>
        private static bool? _measure;
        private static void Gate()
        {
            if (!_ready || _measure == null) return;
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(_measure.Value);
            if (_measure == false) { Pending.Clear(); PendingProps.Clear(); return; }
            foreach (var kv in PendingProps) SetProp(kv.Key, kv.Value);
            PendingProps.Clear();
            while (Pending.Count > 0) { var (ev, ps) = Pending.Dequeue(); Log(ev, ps); }
        }
        private static readonly Queue<(string ev, (string k, object v)[] ps)> Pending = new Queue<(string, (string, object)[])>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor) return;
            Track.Sink = Send;
            Track.PropSink = SendProp;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted || t.Result != DependencyStatus.Available) { Debug.LogWarning("[FB] bağımlılık: " + (t.IsFaulted ? t.Exception?.Message : t.Result.ToString())); return; }
                try
                {
                    FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
                    {
                        { ConsentType.AnalyticsStorage, ConsentStatus.Granted },
                        { ConsentType.AdStorage, ConsentStatus.Denied },
                        { ConsentType.AdUserData, ConsentStatus.Denied },
                        { ConsentType.AdPersonalization, ConsentStatus.Denied },
                    });
                    FirebaseAnalytics.SetUserProperty("allow_personalized_ads", "false");
                    if (_measure != true) FirebaseAnalytics.SetAnalyticsCollectionEnabled(false);
                    Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                    Crashlytics.SetCustomKey("lang", Application.systemLanguage.ToString());
                    _ready = true;
                    Gate();
                    FetchRemote();
                }
                catch (Exception e) { Debug.LogWarning("[FB] başlatma: " + e.Message); }
            });
        }

        private static readonly Dictionary<string, string> PendingProps = new Dictionary<string, string>();
        private static void SendProp(string name, string value)
        {
            if (name == "age_band") { _measure = value != "u13"; PendingProps[name] = value; Gate(); return; }
            if (_measure == false) return;
            if (!_ready || _measure == null) { PendingProps[name] = value; return; }
            SetProp(name, value);
        }
        private static void SetProp(string name, string value)
        {
            try { FirebaseAnalytics.SetUserProperty(Clean(name, 24), value != null && value.Length > 36 ? value.Substring(0, 36) : value); }
            catch (Exception e) { Debug.LogWarning("[FB] özellik: " + e.Message); }
        }

        private static void Send(string ev, (string k, object v)[] ps)
        {
            if (_measure == false) return;
            if (!_ready || _measure == null) { if (Pending.Count < 200) Pending.Enqueue((ev, ps)); return; }
            Log(ev, ps);
        }

        private static void Log(string ev, (string k, object v)[] ps)
        {
            try
            {
                var list = new List<Parameter>(ps.Length);
                foreach (var (k, v) in ps)
                {
                    var key = Clean(k, 40);
                    switch (v)
                    {
                        case int i: list.Add(new Parameter(key, i)); break;
                        case long l: list.Add(new Parameter(key, l)); break;
                        case float f: list.Add(new Parameter(key, (double)f)); break;
                        case double d: list.Add(new Parameter(key, d)); break;
                        case bool b: list.Add(new Parameter(key, b ? 1L : 0L)); break;
                        default:
                            var s = Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
                            list.Add(new Parameter(key, s.Length > 100 ? s.Substring(0, 100) : s)); break;
                    }
                    if (list.Count >= 25) break;
                }
                FirebaseAnalytics.LogEvent(Clean(ev, 40), list.ToArray());
                Crashlytics.Log(ev);
            }
            catch (Exception e) { Debug.LogWarning("[FB] olay: " + e.Message); }
        }

        /// <summary>Firebase adları: harf/rakam/alt çizgi, harfle başlar, en fazla 40 karakter.</summary>
        private static string Clean(string s, int max)
        {
            var sb = new StringBuilder();
            foreach (var c in s ?? "") sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '_');
            if (sb.Length == 0 || !char.IsLetter(sb[0])) sb.Insert(0, 'e');
            return sb.Length > max ? sb.ToString(0, max) : sb.ToString();
        }

        /// <summary>
        /// Remote Config anahtarları Core/Live.cs ile aynıdır (min_supported_version, recommended_version, inter_every ...).
        /// Platforma özel değer için anahtarın sonuna _ios ya da _android eklenir; özel olan genel olanı ezer.
        /// </summary>
        private static void FetchRemote()
        {
            var rc = FirebaseRemoteConfig.DefaultInstance;
            var settings = new ConfigSettings { MinimumFetchIntervalInMilliseconds = Debug.isDebugBuild ? 0UL : 3600UL * 1000UL, FetchTimeoutInMilliseconds = 15000UL };
            rc.SetConfigSettingsAsync(settings).ContinueWithOnMainThread(_ => rc.FetchAndActivateAsync().ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted) { Debug.LogWarning("[FB] remote config: " + t.Exception?.GetBaseException().Message); return; }
                try
                {
                    string me = Application.platform == RuntimePlatform.Android ? "_android" : "_ios";
                    string other = me == "_ios" ? "_android" : "_ios";
                    var vals = new Dictionary<string, string>();
                    foreach (var key in rc.Keys) if (!key.EndsWith(other) && !key.EndsWith(me)) vals[key] = rc.GetValue(key).StringValue;
                    foreach (var key in rc.Keys) if (key.EndsWith(me)) vals[key.Substring(0, key.Length - me.Length)] = rc.GetValue(key).StringValue;
                    if (vals.Count == 0 || App.I == null) return;
                    App.I.RemoteConfig(vals);
                }
                catch (Exception e) { Debug.LogWarning("[FB] remote config uygula: " + e.Message); }
            }));
        }
    }
}
#endif
