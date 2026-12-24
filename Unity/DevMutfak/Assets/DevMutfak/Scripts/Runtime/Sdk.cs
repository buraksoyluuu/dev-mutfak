using System;
using System.Collections.Generic;

namespace DevMutfak.Game
{
    // Oyunun dış dünyayla konuştuğu kapılar. SDK'lar Assets/DevMutfak/Sdk altında, ayrı derlemede durur ve açılışta buraya takılır:
    // SDK olmadan da (bilgisayardaki taklit motor, editör) oyun temsili reklam ve test mağazasıyla eksiksiz çalışır.
    public static class Ads
    {
        public interface IProvider { bool RewardReady { get; } bool InterReady { get; } /* yaş grubu bilinince bir kez */ void Begin(int band); void Reward(Action<bool> done); void Inter(Action done); }
        public static IProvider P; /* Avrupa: verilen reklam iznini değiştirme penceresi; gerekmiyorsa null */ public static Action Choices;
    }
    public enum BuyResult { Ok, Cancel, Pending, Fail }
    public static class Shopping
    {
        public interface IProvider { /* yerel fiyat; ürün mağazada yoksa boş */ string Price(string key); void Buy(string key, Action<BuyResult> done); void Restore(Action<bool> done); }
        public static IProvider P;
    }
    public static class Track
    {
        public static Action<string, (string k, object v)[]> Sink; public static Action<string, string> PropSink; public static readonly List<string> Seen = new List<string>();
        public static void Ev(string name, params (string k, object v)[] ps) { if (Seen.Count < 4000) Seen.Add(name); try { Sink?.Invoke(name, ps); } catch (Exception) { } }
        public static void Prop(string k, string v) { try { PropSink?.Invoke(k, v); } catch (Exception) { } }
    }
    public static class Push
    {
        public struct Msg { public DateTime At; public string Title, Text, Key; }
        public interface IProvider { void Set(List<Msg> all, string channel); void Ask(Action<bool> done); /* bildirimden açıldıysa anahtarı */ string Opened { get; } }
        public static IProvider P;
    }
    public static class Rating { public static Action Ask; }
}
