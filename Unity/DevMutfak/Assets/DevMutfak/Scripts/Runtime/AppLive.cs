using System;
using System.Collections.Generic;
using System.IO;
using DevMutfak.Core;
using UnityEngine;

namespace DevMutfak.Game
{
    // Reklam, mağaza, hatırlatma, güncelleme ve ölçüm: oyunun akışına buradan bağlanır.
    public sealed partial class App
    {
        /// <summary>1.0 öncesi sürümler test sürümüdür: ürün mağazada henüz yoksa ücretsiz verilir, reklamlar test birimidir.</summary>
        public static bool TestBuild => Application.version.StartsWith("0."); private bool _busy;
        private bool AdOk => _p.Owns("noads") || _p.CanAd(Today) && (Ads.P == null || Ads.P.RewardReady);

        // ---------- açılış ----------
        private void LiveStart()
        {
            var old = new Dictionary<string, string>(); try { if (File.Exists(RemoteFile)) foreach (var l in File.ReadAllLines(RemoteFile)) { int i = l.IndexOf('='); if (i > 0) old[l.Substring(0, i)] = l.Substring(i + 1); } } catch (Exception e) { Debug.LogWarning("[DM] uzak ayar okunamadı: " + e.Message); }
            Core.Remote.Apply(old); if (_p.Age != null) AgeKnown(); PushBack();
        }
        /// <summary>Reklam SDK'sı ancak yaş grubu bilinince başlar: çocuğa çocuk ayarı, izin penceresi yalnız büyüklere.</summary>
        private void AgeKnown() { Ads.P?.Begin((int)_p.Band); Track.Prop("age_band", _p.Band == AgeBand.Under13 ? "u13" : _p.Band == AgeBand.Teen ? "teen" : "adult"); DayTick(); }
        private void DayTick() { WeekTick(); int n = _p.NewDay(Today); if (n < 0) return; Track.Prop("day_n", n.ToString()); Track.Prop("top_level", _p.TopDay.ToString()); Track.Prop("payer", Payer ? "1" : "0"); Track.Ev("day_open", ("n", n), ("played", _p.DaysPlayed), ("level", _p.TopDay), ("egg", _p.EggReady(Today) ? 1 : 0)); Save(); }
        private bool Payer { get { foreach (int b in _p.Bought) if (b > 0) return true; return false; } }

        // ---------- uzaktan ayar ve güncelleme ----------
        private static string RemoteFile => Path.Combine(Application.persistentDataPath, "remote.txt"); private bool _updAsked;
        public void RemoteConfig(Dictionary<string, string> v) { Core.Remote.Apply(v); try { var l = new List<string>(); foreach (var k in v) if (!k.Value.Contains("\n")) l.Add(k.Key + "=" + k.Value); File.WriteAllLines(RemoteFile, l.ToArray()); } catch (Exception e) { Debug.LogWarning("[DM] uzak ayar yazılamadı: " + e.Message); } if (_night && !Playing && !_h.PopOpen && !_h.AdOpen && !_busy) NeedUpdate(null); }
        /// <summary>Ayarlardaki "Bizi puanla": mağazadaki yorum sayfası. Sistem penceresinin yıllık sınırı var, düğme boşa basmasın diye onu açmaz.</summary>
        private void RatePage() { void Go() { Track.Ev("rate_page"); Application.OpenURL(Application.platform == RuntimePlatform.Android ? "market://details?id=com.kilimgames.devmutfak" : "https://apps.apple.com/app/id6850741822?action=write-review"); } if (_p.Band == AgeBand.Under13) _h.AskParent(Go); else Go(); }

        private void PrivacyPage() { void Go() => Application.OpenURL("https://buraksoyluuu.github.io/dev-mutfak/" + (L.Turkish ? "gizlilik/" : "privacy/")); if (_p.Band == AgeBand.Under13) _h.AskParent(Go); else Go(); }

        /// <summary>Zorunlu güncellemede true döner ve oyun durur. İsteğe bağlı olan oturumda bir kez sorulur, sonra akış sürer.</summary>
        private bool NeedUpdate(Action then)
        {
            void Open() { Track.Ev("update_go"); Application.OpenURL(Application.platform == RuntimePlatform.Android ? "market://details?id=com.kilimgames.devmutfak" : "https://apps.apple.com/app/id6850741822"); }
            if (Core.Remote.MustUpdate(Application.version)) { Track.Ev("update_show", ("force", 1)); _h.Update(true, Open, null); return true; }
            if (_updAsked || !Core.Remote.ShouldUpdate(Application.version)) return false; _updAsked = true; Track.Ev("update_show", ("force", 0)); _h.Update(false, Open, then); return then != null;
        }

        // ---------- reklam ----------
        /// <summary>Ödüllü reklam: 13 altına önce sorulur; Reklamsız alana ödül hemen verilir. Yarıda kapatana ödül yok, ceza da yok.</summary>
        private void Reward(AdPlace at, string what, Action ok)
        {
            string pl = at.ToString().ToLowerInvariant(); if (_p.Owns("noads")) { Track.Ev("ad_skip", ("place", pl)); ok(); return; } if (Ads.P != null && !Ads.P.RewardReady) { _h.Toast(L.T("Reklam şu an hazır değil", "No ad is ready right now")); return; }
            void Got(bool full) { _busy = false; Toggles(); Track.Ev("ad_reward", ("place", pl), ("full", full ? 1 : 0)); if (!full) return; _p.SawAd(at, Today); _sawTonight = true; ok(); Save(); }
            void Go() { _s.Mute = _s.MuteMusic = true; Track.Ev("ad_start", ("place", pl), ("level", _p.TopDay)); if (Ads.P == null) { _h.PlayAd(what, 5, () => Got(true)); return; } _busy = true; Ads.P.Reward(Got); } if (_p.Band == AgeBand.Under13) _h.AskAd(what, Go); else Go();
        }
        private void Between(Action then)
        {
            _p.AdShown[(int)AdPlace.Between]++; if (Ads.P != null && !Ads.P.InterReady) { _p.SinceBetween = 99; Track.Ev("ad_nofill", ("place", "between")); then(); return; } void Done() { _busy = false; Toggles(); _p.AdSeen[(int)AdPlace.Between]++; Save(); then(); }
            _s.Mute = _s.MuteMusic = true; Track.Ev("ad_inter", ("level", _p.TopDay)); if (Ads.P == null) _h.PlayAd(L.T("Sıradaki bölüm hazırlanıyor", "Next level is loading"), 5, Done); else { _busy = true; Ads.P.Inter(Done); }
        }

        // ---------- mağaza ----------
        private void OpenShop() { Track.Ev("shop_open", ("level", _p.TopDay)); _h.Shop(_p, Today, i => BuyItem(i, OpenShop, "shop"), Restore); }
        private void Restore() { if (Shopping.P == null) { _h.Toast(L.T("Satın almaların güncel", "Your purchases are up to date")); return; } _h.Wait(); _busy = true; Shopping.P.Restore(ok => { _busy = false; _h.ClosePop(); _h.Toast(ok ? L.T("Satın almaların güncel", "Your purchases are up to date") : L.T("Mağazaya ulaşılamadı", "Couldn't reach the store")); }); }
        /// <summary>13 altında önce ebeveyn kapısı. Ürünü mağaza onayı verir (OnBought); burada yalnız pencere ve sevinç var.</summary>
        private void BuyItem(Item i, Action after, string from)
        {
            string key = Progress.Key(i); int c0 = 0, r0 = 0, b0 = 0; void Mark() { c0 = _p.Coins; r0 = _p.Tools[0]; b0 = _p.Tools[1]; } void Won() => _h.Gift(i, _p.Tools[0] - r0, _p.Tools[1] - b0, _p.Coins - c0, Joy); void Joy() { if (_res != null && _night && _phase == 2) ShowEvening(); after?.Invoke(); }
            void Go()
            {
                Track.Ev("iap_start", ("item", key), ("from", from), ("level", _p.TopDay)); if (Shopping.P == null || string.IsNullOrEmpty(Shopping.P.Price(key))) { if (!TestBuild) { _h.Toast(L.T("Mağazaya ulaşılamadı", "Couldn't reach the store")); return; } Mark(); OnBought(key, null); Won(); return; }
                Mark(); _h.Wait(); _busy = _paying = true; Shopping.P.Buy(key, r => { _busy = _paying = false; _h.ClosePop(); if (r == BuyResult.Ok) { Won(); return; } Track.Ev("iap_fail", ("item", key), ("why", r.ToString())); if (r == BuyResult.Cancel) { if (from == "shop") after?.Invoke(); } else _h.Toast(r == BuyResult.Pending ? L.T("Onay bekleniyor", "Waiting for approval") : L.T("Satın alma tamamlanmadı", "Purchase not completed")); });
            }
            if (_p.Band == AgeBand.Under13) _h.AskParent(Go); else Go();
        }
        /// <summary>Mağazanın onayladığı her işlem (yeni, geri yüklenen ya da yarım kalmış) buradan geçer ve hemen kaydedilir. Aynı işlem iki kez verilmez.</summary>
        public void OnBought(string key, string tx)
        {
            if (!(Progress.ItemOf(key) is Item i)) return; if (Progress.Forever(i)) { if (_p.Has(i)) return; } else if (!_p.FirstTime(tx)) return;
            _p.Grant(i); if (i == Item.Deal) _p.DealDay = Today; if (i == Item.Card) CardGift(true); if (i == Item.Costume) Wear(_res != null && Config.FoeOf(_res.Day) != Foe.Chef ? (int)Config.FoeOf(_res.Day) : 2); KnifeLook(); Save(); _s.Chord(0, 2, 4, 7); Haptics.Tap(3); _h.ClosePop(); Track.Ev("iap_grant", ("item", key), ("level", _p.TopDay)); Track.Prop("payer", "1");
        }
        /// <summary>7 günlük kart: günün ilk akşamında ya da alınır alınmaz günlük pay.</summary>
        private void CardGift(bool quiet = false) { int c = _p.ClaimCard(Today); if (c < 0) return; Save(); if (quiet) return; _h.Toast(L.T("Kart hediyen: 1 çılgın, 1 zil, +", "Card gift: 1 frenzy, 1 bell, +") + Hud.Num(c)); _s.Coin(); }

        private bool _paying, _left;
        /// <summary>Mağaza penceresi oyunun önüne gelip çekilince bekleme yazısı değişir.</summary>
        private void OnApplicationFocus(bool on) { if (!_paying) { _left = false; return; } if (!on) _left = true; else if (_left) { _left = false; _h.Wait(true); } }

        // ---------- hatırlatmalar ----------
        /// <summary>İzin, haberin işe yarayacağı anda sorulur: yumurta geldi ve yarın çatlayacak. Önce oyunun kendi sorusu, "evet" derse sistem penceresi.</summary>
        private void MaybeAskPush() { if (_h.PopOpen || !_p.AskPush(Today)) return; Save(); Track.Ev("push_ask", ("n", _p.PushAsked)); _h.AskPush(() => PushOn(), () => Track.Ev("push_later")); }
        private void PushOn() { void Set(bool ok) { _busy = false; _p.PushOn = ok ? 1 : 2; Track.Ev("push_os", ("ok", ok ? 1 : 0)); Toggles(); Save(); Remind(); if (!ok) _h.Toast(L.T("Bildirimi telefon ayarlarından açabilirsin", "You can allow it in your phone settings")); } if (Push.P == null) Set(true); else { _busy = true; Push.P.Ask(Set); } }
        /// <summary>Oyundan her çıkışta baştan kurulur: gelen haber hep oyundaki gerçek durumu anlatır.</summary>
        private void Remind() { if (Push.P == null || _p == null) return; try { var all = Messages(_p, DateTime.Now); Push.P.Set(all, L.T("Oyun haberleri", "Game news")); var at = new List<(DateTime, string)>(); foreach (var m in all) at.Add((m.At, m.Key.Split('|')[0])); _p.Planned(at); Save(); } catch (Exception e) { Debug.LogWarning("[DM] hatırlatma: " + e.Message); } }
        public static List<Push.Msg> Messages(Progress p, DateTime now) { var l = new List<Push.Msg>(); foreach (var (n, at, arg) in Reminders.Plan(p, now)) { var (t, b) = Hud.NoteText(n, arg); l.Add(new Push.Msg { At = at, Title = t, Text = b, Key = n.ToString().ToLowerInvariant() + "|" + at.ToString("yyyyMMddHHmm", System.Globalization.CultureInfo.InvariantCulture) }); } return l; }
        private string _route; private float _pushT; private Action _afterPop;
        /// <summary>Oyuna her dönüşte: çıkmış haberler sayılır, haberden gelindiyse yeri belirlenir, oynarken haber çıkmasın diye plan yarına kurulur.</summary>
        private void PushBack() { if (Push.P == null || _p == null) return; ReadOpened(); int n = _p.PushBack(DateTime.Now); if (_route != null) _p.PushMiss = 0; if (n > 0) Track.Ev("push_fired", ("n", n), ("miss", _p.PushMiss)); _pushT = 2; Remind(); }
        private void ReadOpened() { var k = _p.OpenedBy(Push.P?.Opened); if (k == null) return; _route = k; Track.Ev("push_open", ("note", k)); Save(); }
        /// <summary>Haberin yeri: iPhone dokunuşu oyuna birkaç kare geç bildirir, bu yüzden iki saniye bakılır. Oynanan bölüm asla bölünmez.</summary>
        private void PushTick(float dt)
        {
            if (_afterPop != null && !_h.PopOpen) { var a = _afterPop; _afterPop = null; a(); return; } if (_pushT <= 0 || Push.P == null) return; _pushT -= dt; ReadOpened(); if (_h.AdOpen || _busy || _p.Age == null || Core.Remote.MustUpdate(Application.version)) return;
            if (_p.GiftDays >= Reminders.GiftAfter) { _h.ClosePop(); _afterPop = null; _paused = false; Begin(); return; } if (_route == null) return; if (_h.PopOpen) { if (!_night || _phase != 2 && _phase != 5) return; _h.ClosePop(); _afterPop = null; } /* günlerce arkada bekleyen pencere haberin önünde durmasın */
            if (_phase == 5 && _night) { if (!GoRoute()) Begin(); } else if (_phase == 2 && _night) { string r = _route; _route = null; if (r == "food") OpenPets(); else if (r == "league") OpenLeague(); else if (r == "cup" && _p.CupNow(Today) == CupState.Open) StartCup(true); } else if (!_night && !_cupMatch && _sim != null && _sim.DayTime < 1 || _sp != null && _spIn > 0) GoRoute(); else _route = null;
        }
        /// <summary>Mama dostlara, lig puan tablosuna, kupa kupaya, rövanş ve yeni meyve o bölüme götürür. Öbürleri olağan açılışta zaten sırada.</summary>
        private bool GoRoute()
        {
            string r = _route; _route = null; switch (r)
            {
                case "food": if (_p.PetTotal == 0) return false; Backdrop(); OpenPets(); _afterPop = Begin; return true;
                case "league": Backdrop(); OpenLeague(); _afterPop = Begin; return true;
                case "cup": if (_p.CupNow(Today) != CupState.Open) return false; StartCup(false); return true;
                case "stuck": case "newkind": if (!(_p.NextDay is int d)) return false; StartDay(d); return true;
                default: return false;
            }
        }
        /// <summary>Uzun aradan dönene hediye, haberden gelsin gelmesin verilir.</summary>
        private bool BackGift(Action then) { if (_p.GiftDays < Reminders.GiftAfter) return false; _pushT = 0; if (_route == "gift") _route = null; int days = _p.GiftDays; var g = _p.ClaimGift(); Save(); Track.Ev("back_gift", ("days", days), ("coins", g.coins)); Backdrop(); _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); _h.BackGift(_p.PetTotal > 0, g.coins, g.tools, g.treats, then); return true; }
        private void OnApplicationQuit() => Remind();
    }
}
