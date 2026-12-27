// Yerel hatırlatmalar: sunucu, kimlik ve takip yok. Plan Core/Live.cs'te, metinler HudShop.cs'te.
#if DM_NOTIF
using System;
using System.Collections;
using System.Collections.Generic;
using DevMutfak.Game;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#elif UNITY_IOS
using Unity.Notifications.iOS;
#endif

namespace DevMutfak.Sdk
{
    public sealed class NotifyProvider : Push.IProvider
    {
        private const string Channel = "oyun";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] private static void Boot() { if (!Application.isEditor) { Push.P = new NotifyProvider(); Rating.Ask = Review; } }
        public void Set(List<Push.Msg> all, string channel)
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, channel, channel, Importance.Default)); AndroidNotificationCenter.CancelAllScheduledNotifications(); AndroidNotificationCenter.CancelAllDisplayedNotifications();
            foreach (var m in all) AndroidNotificationCenter.SendNotification(new AndroidNotification { Title = m.Title, Text = m.Text, FireTime = m.At, SmallIcon = "dm_small", IntentData = m.Key }, Channel);
#elif UNITY_IOS
            iOSNotificationCenter.RemoveAllScheduledNotifications(); iOSNotificationCenter.RemoveAllDeliveredNotifications(); iOSNotificationCenter.ApplicationBadge = 0; int i = 0;
            foreach (var m in all) iOSNotificationCenter.ScheduleNotification(new iOSNotification { Identifier = "dm_" + i++, Title = m.Title, Body = m.Text, Data = m.Key, ShowInForeground = false, Trigger = new iOSNotificationCalendarTrigger { Year = m.At.Year, Month = m.At.Month, Day = m.At.Day, Hour = m.At.Hour, Minute = m.At.Minute, Repeats = false } });
#endif
        }
        public void Ask(Action<bool> done) => App.I.StartCoroutine(Go(done));
        private static IEnumerator Go(Action<bool> done)
        {
#if UNITY_ANDROID
            var r = new PermissionRequest(); while (r.Status == PermissionStatus.RequestPending) yield return null; done(r.Status == PermissionStatus.Allowed);
#elif UNITY_IOS
            using (var r = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Sound, false)) { while (!r.IsFinished) yield return null; done(r.Granted); }
#else
            yield return null; done(true);
#endif
        }
        public string Opened
        {
            get
            {
                try
                {
#if UNITY_ANDROID
                    var d = AndroidNotificationCenter.GetLastNotificationIntent(); return d == null ? "" : d.Notification.IntentData;
#elif UNITY_IOS
                    var n = iOSNotificationCenter.GetLastRespondedNotification(); return n == null ? "" : n.Data;
#endif
                }
                catch (Exception e) { Debug.LogWarning("[Push] " + e.Message); } return "";
            }
        }
        /// <summary>Sistemin kendi puan penceresi; çıkıp çıkmayacağına mağaza karar verir, oyun akışı beklemez.</summary>
        private static void Review()
        {
            try
            {
#if UNITY_IOS
                UnityEngine.iOS.Device.RequestStoreReview();
#elif UNITY_ANDROID
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) { var act = up.GetStatic<AndroidJavaObject>("currentActivity"); var mgr = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory").CallStatic<AndroidJavaObject>("create", act); mgr.Call<AndroidJavaObject>("requestReviewFlow").Call<AndroidJavaObject>("addOnCompleteListener", new Done(t => { if (t.Call<bool>("isSuccessful")) mgr.Call<AndroidJavaObject>("launchReviewFlow", act, t.Call<AndroidJavaObject>("getResult")); })); }
#endif
            }
            catch (Exception e) { Debug.LogWarning("[Review] " + e.Message); }
        }
#if UNITY_ANDROID
        private sealed class Done : AndroidJavaProxy { private readonly Action<AndroidJavaObject> _a; public Done(Action<AndroidJavaObject> a) : base("com.google.android.gms.tasks.OnCompleteListener") { _a = a; } public void onComplete(AndroidJavaObject t) { try { _a(t); } catch (Exception e) { Debug.LogWarning("[Review] " + e.Message); } } }
#endif
    }
}
#endif
