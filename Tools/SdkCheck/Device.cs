// Android köprüsü ve iOS çağrıları için imza taslağı
using System;
namespace UnityEngine
{
    public sealed class WaitForSecondsRealtime { public WaitForSecondsRealtime(float s) { } }
    public class AndroidJavaObject : IDisposable { public AndroidJavaObject(string c, params object[] a) { } public T Call<T>(string m, params object[] a) => default; public void Call(string m, params object[] a) { } public T GetStatic<T>(string f) => default; public T CallStatic<T>(string m, params object[] a) => default; public void Dispose() { } }
    public static class Handheld { public static void Vibrate() { } }
    public class AndroidJavaClass : AndroidJavaObject { public AndroidJavaClass(string c) : base(c) { } } public class AndroidJavaProxy { public AndroidJavaProxy(string i) { } }
}
namespace UnityEngine.iOS { public static class Device { public static bool RequestStoreReview() => true; } }
