using System;
using DevMutfak.Core;
using UnityEngine;

namespace DevMutfak.Game
{
    // Haftalık lig, kupa finali ve dost büyütmenin oyun akışındaki yeri.
    public sealed partial class App
    {
        private WeekReport _week; private bool _cupMatch; private Action _cupBack; public bool CupMatch => _cupMatch; public bool CupShow => _phase == 5 && _night;
        private void WeekTick() { var w = _p.RollWeek(Today); if (w == null) return; _week = w; Track.Ev("week_end", ("rank", w.Rank), ("points", w.Points), ("tier", w.Tier), ("up", w.Promoted ? 1 : 0), ("cup", w.Won ? 1 : 0)); Track.Prop("league", _p.Tier.ToString()); Save(); }
        /// <summary>Biten haftanın kutlaması; sonra akış kaldığı yerden sürer.</summary>
        private bool ShowWeek(Action then) { WeekTick(); if (_week == null) return false; var w = _week; _week = null; _pushT = 0; Backdrop(); _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); _h.WeekPop(w, then); return true; }
        private void Backdrop() { _ar.Close(); _h.CloseSpecial(); _sp = null; _night = true; _phase = 5; _paused = _offer = _choose = false; _h.HidePanel(); _h.HideBars(); _h.EggTag(null, null); _stage.Look(true); int f = _p.TopFloor; _isl.Open(_p, f, true); _isl.ShowPets(_p); _isl.ShowEgg(-1, false); }

        private void OpenLeague(bool hello = false) { Track.Ev("league_open", ("rank", _p.Rank(Today)), ("tier", _p.Tier)); _p.LeagueSeen = true; _s.Pop(); _h.LeaguePop(_p, Today, hello, () => StartCup(true), _p.CupAgain(Today) && AdOk ? CupAd : (Action)null); }
        private void CupAd() { _p.AdShown[(int)AdPlace.Cup]++; Reward(AdPlace.Cup, L.T("Kupada bir hak daha", "One more cup try"), () => { _p.CupRetry(Today); StartCup(true); }); }
        /// <summary>Akşam sakinleşince: lig ilk kez tanıtılır ya da kupa finali açıldığı an haber verilir.</summary>
        private bool LeagueNews() { string k = "cupin-" + _p.WeekStart; if (_p.CupNow(Today) == CupState.Open && !_p.Taught.Contains(k)) { _p.Taught.RemoveWhere(x => x.StartsWith("cupin-")); _p.Taught.Add(k); Track.Ev("cup_open", ("tier", _p.Tier)); OpenLeague(true); _s.Chord(0, 4, 7); Save(); return true; } if (!_p.LeagueSeen && _res.Won && _res.Day >= 3) { OpenLeague(true); Save(); return true; } return false; }
        /// <summary>Yarım kalan kupa ertesi gün oyuncuyu karşılar; günde bir kez, "sonra" denebilir.</summary>
        private bool CupWaits() { string k = "cupask-" + Today; if (_p.CupNow(Today) != CupState.Open || _p.CupRound + _p.CupFails == 0 || _p.Taught.Contains(k)) return false; _p.Taught.RemoveWhere(x => x.StartsWith("cupask-")); _p.Taught.Add(k); StartCup(false); return true; }

        /// <summary>fromEvening: bitince akşam ekranına dönülür, yoksa sıradaki bölüme.</summary>
        public void StartCup(bool fromEvening)
        {
            if (!_cupMatch) { var r = _res; bool eve = fromEvening && r != null; _cupBack = () => { _cupMatch = false; if (!eve) { StartDay(_p.NextDay ?? _p.TopDay); return; } _res = r; _night = true; _phase = 2; _growT = .8f; _paused = _offer = _choose = false; _stage.Look(true); _isl.Open(_p, _p.Floor, true); ShowEvening(); }; }
            _afterPop = null; _cupMatch = true; int round = _p.CupRound; _h.EggTag(null, null); _isl.Nest(false); _petQ.Clear(); _foundLater = 0; _ar.Close(); _h.CloseSpecial(); _sp = null; _isl.Close(); _stage.Look(false); _phase = 0; _h.HidePanel(); _h.Hand(null); _night = _paused = false; _offer = _choose = true; _flow = 0; _flowAt = -1; _flowSaid = 0; _idle = 0; _h.ShowPause(false); _touch.Clear();
            _sim = new DaySim(_p, _p.CupLevel, (ulong)DateTime.UtcNow.Ticks, round); _k.Begin(_sim, _p); _h.Quiet = true; Cards.Foe = (int)_sim.Foe; _h.Foe("face_" + Cards.Model[(int)_sim.Foe]); _h.PerkIcon(null); _h.BladeTint = Trail; _s.Chord(0, 4, 7);
            _h.CupRoad(_p, _sim.Plan, () => { if (!_choose) return; _choose = _offer = false; _h.HidePanel(); Track.Ev("cup_match", ("round", round + 1), ("tier", _p.Tier)); _s.Chord(2, 4, 7); Haptics.Tap(2); }, () => _cupBack());
        }
        private void EndCup() { _night = true; _p.PlayedAt(DateTime.Now.Hour); _h.Hand(null); _touch.Clear(); var r = _sim.Result; _nightT = 2.4f; _phase = 1; _k.Finish(r.Won); _h.Result(r, false, true); Haptics.Tap(r.Won ? 3 : 2); if (r.Won) { _k.Fx.Confetti(); _s.Chord(0, 2, 3, 5); } else _s.Miss(); }
        private void AfterCup()
        {
            var r = _sim.Result; int round = _p.CupRound, prize = _p.CupPrize; bool cup = _p.FinishCup(r, Today); Track.Ev(r.Won ? "cup_win" : "cup_lose", ("round", round + 1), ("tier", _p.Tier), ("score", r.Score), ("rival", r.Rival)); Save();
            if (!r.Won) { _phase = 5; bool ad = _p.CupAgain(Today) && AdOk; _h.CupLost(_p, r.Rival - r.Score, ad ? CupAd : (Action)null, () => { _h.HidePanel(); _cupBack(); }); return; }
            if (!cup) { StartCup(true); return; }
            Backdrop(); _isl.ShowPets(0); _isl.ShowCups(_p.Cups, _p.Tier); var at = _isl.CupTop; _stage.LookAt(at + new Vector3(-.7f, 1.7f, -8.3f), at + new Vector3(-.7f, -1.1f, 0), Art.Hex("#2a56b8"), Art.Hex("#fff0c8")); _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); Track.Ev("cup_trophy", ("tier", _p.Tier)); _h.CupWon(_p, prize, () => { _h.HidePanel(); _cupBack(); });
        }

        // ---------- dostlar ----------
        private void OpenPets() { _s.Pop(); _h.Pets(_p, FeedPet, WearPet); }
        private void FeedPet(int i) { if (_p.Treats <= 0) return; bool grew = _p.Feed(i); Track.Ev("pet_feed", ("pet", i), ("stage", _p.PetStage(i))); Save(); _s.Coin(); if (grew) { _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); _isl.ShowPets(_p); _isl.Grew(i); _h.Pets(_p, FeedPet, WearPet); _h.PetGrew(); } else { Haptics.Tap(1); _h.Pets(_p, FeedPet, WearPet); } }
        /// <summary>Kostüm sayfasında satış yok: şapka ilk kupayla gelir, ötekiler yalnız mağazada.</summary>
        private void WearPet(int i) { int m = _p.WearMax; if (m < 2) { _h.Toast(L.T("İlk kupayla parti şapkası gelir!", "Win a cup to get the party hat!")); _s.Dull(); return; } _p.Wears[i] = (_p.Wears[i] + 1) % m; _s.Note(3 + _p.Wears[i]); Haptics.Tap(1); _isl.ShowPets(_p); Save(); _h.Pets(_p, FeedPet, WearPet); }
        /// <summary>Kesik izinin rengi: kupa kazanan, en büyük kupasının rengiyle keser.</summary>
        private Color Trail => _p.KnifeSkin == 0 && _p.BestCup >= 0 ? Art.Hex(Island.CupA[_p.BestCup]) : Cards.BladeColor(_p.Level(Station.Knife));
        private void KnifeLook() { Cards.Skin = _p.KnifeSkin == 1; Cards.CupKnife = _p.KnifeSkin == 2; }
    }
}
