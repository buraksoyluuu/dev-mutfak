using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Kısa titreşimler. iPhone'da Taptic Engine, Android'de genlikli titreşim; başka yerde sessizdir.</summary>
    public static class Haptics
    {
        public static bool Off; private static float _last = -1;
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void dm_haptic(int kind);
        private static void Fire(int k) => dm_haptic(k);
#elif UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _v; private static AndroidJavaClass _fx; private static int _sdk; private static bool _bad;
        private static readonly long[] Ms = { 10, 18, 32, 45 }; private static readonly int[] Amp = { 60, 120, 220, 180 };
        private static void Fire(int k)
        {
            if (_bad) return;
            try
            {
                if (_v == null)
                {
                    using (var b = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = b.GetStatic<int>("SDK_INT");
                    using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = p.GetStatic<AndroidJavaObject>("currentActivity")) _v = a.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (_v == null || !_v.Call<bool>("hasVibrator")) { _bad = true; return; } if (_sdk >= 26) _fx = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (_fx != null) using (var e = _fx.CallStatic<AndroidJavaObject>("createOneShot", Ms[k], Amp[k])) _v.Call("vibrate", e); else _v.Call("vibrate", Ms[k]);
            }
            catch (System.Exception e) { _bad = true; Debug.LogWarning("[DM] titreşim yok: " + e.Message); }
        }
        /// <summary>Unity, VIBRATE iznini yalnız bu çağrı kodda geçerse ekler.</summary>
        public static void KeepPermission() => Handheld.Vibrate();
#else
        private static void Fire(int k) { }
#endif
        /// <summary>0 hafif, 1 orta, 2 güçlü, 3 başarı. Üst üste gelen hafifler seyreltilir.</summary>
        public static void Tap(int kind) { if (Off) return; float t = Time.unscaledTime; if (kind < 2 && t - _last < .05f) return; _last = t; Fire(kind); }
    }
}
