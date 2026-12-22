// Oyunu gerçek dokunuşlarla oynatır, her karede istisna/NaN/tutarsızlık arar, istenen anların sahnesini JSON olarak yazar (render.py çizer).
// dotnet run --project Tools/UnityShim -c Release -- [çıktı klasörü] [oynanacak gün sayısı]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DevMutfak.Core;
using DevMutfak.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Input = UnityEngine.Input;
using Object = UnityEngine.Object;

public static class Program
{
    private static string _out; private static int _shot; private static float _t; private static readonly System.Random R = new System.Random(11);
    private static readonly Dictionary<int, Vector2> Down = new Dictionary<int, Vector2>();

    public static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR"); _out = a.Length > 0 && a[0] != "-" ? a[0] : null; int days = a.Length > 1 ? int.Parse(a[1]) : 6; if (_out != null) Directory.CreateDirectory(_out);
        var dir = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(dir, "Unity"))) dir = Path.GetDirectoryName(dir); Resources.Root = Path.Combine(dir, "Unity/DevMutfak/Assets/DevMutfak/Resources");
        Application.Dir = Path.Combine(Path.GetTempPath(), "dm-shim-" + Guid.NewGuid()); Directory.CreateDirectory(Application.Dir);
        new GameObject("DevMutfak").AddComponent<App>(); var app = App.I; EventSystem.current.Hit = p => Hit(p) != null; var seen = new Dictionary<Ev, int>(); int won = 0;
        for (int d = 0; d < days; d++) { Play(app, d + 1); if (app.Sim.Result.Won) won++; Console.WriteLine($"gün {app.Sim.Day}: {app.Sim.Result.Served}/{app.Sim.Goal} yıldız {app.Sim.Result.Stars} jeton {app.Progress.Coins} nesne {Object.All.Count}"); Evening(app); }
        // kayıt yeniden açılışta aynı mı
        var again = SaveCodec.Choose(Txt("A"), Txt("B")); if (again.Coins != app.Progress.Coins || again.StarSum(0) != app.Progress.StarSum(0)) throw new Exception("kayıt tutmadı");
        if (_out != null) foreach (var (day, name) in new[] { (12, "orman"), (32, "kar") }) { foreach (int f in new[] { 0, 1 }) for (int i = 0; i < Config.Floors[f].Days; i++) app.Progress.Stars[f][i] = 3; app.Progress.Levels[0] = app.Progress.Levels[1] = app.Progress.Levels[2] = new[] { 5, 5, 5 }; app.StartDay(day); for (int i = 0; i < 540; i++) { Bot(app, i); Frame(); } Shot(name); }
        Console.WriteLine($"TAMAM: {days} gün, {won} kazanıldı"); Directory.Delete(Application.Dir, true); return won >= days - 1 ? 0 : 1;
    }
    private static string Txt(string s) { var f = Path.Combine(Application.Dir, "save" + s + ".txt"); return File.Exists(f) ? File.ReadAllText(f) : ""; }

    private static void Frame()
    {
        const float dt = 1 / 60f; _t += dt; typeof(UnityEngine.Time).GetProperty("unscaledTime").SetValue(null, _t); typeof(UnityEngine.Time).GetProperty("unscaledDeltaTime").SetValue(null, dt);
        typeof(App).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(App.I, null); Input.T.Clear();
        var gs = (System.Collections.IDictionary)typeof(Kitchen).GetField("_guests", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(App.I.Kitchen); foreach (int id in gs.Keys) if (!App.I.Sim.Over && !App.I.Sim.Customers.Any(c => c.Id == id)) throw new Exception("hayalet müşteri: " + id);
        if (Object.All.Count > 9000) throw new Exception("nesne sızıntısı: " + Object.All.Count);
    }
    private static void Touch(int id, Vector2 p, TouchPhase ph) { Input.T.Add(new UnityEngine.Touch { fingerId = id, position = p, phase = ph }); if (ph == TouchPhase.Began) Down[id] = p; if (ph == TouchPhase.Ended) { var b = Hit(p); if (b && b.interactable && Down.ContainsKey(id) && Hit(Down[id]) == b) b.onClick.Invoke(); Down.Remove(id); } }

    // ---- oyuncu ----
    private static Vector2 _a, _b; private static int _sw = -1;
    private static void Bot(App app, int i)
    {
        var s = app.Sim; var k = app.Kitchen; if (_sw < 0 && s.FoodOn && s.Landed && i % 14 == 0) { var c = k.FruitOnScreen(); float an = s.GuideAngle != null ? -(float)s.GuideAngle.Value : (float)R.NextDouble() * 3.14f; var u = new Vector2(MathF.Cos(an), MathF.Sin(an)) * (c.z * 1.35f); var o = new Vector2(c.x, c.y); _a = o - u; _b = o + u; if (Free(app, _a)) _sw = 0; }
        if (_sw >= 0) { float t = _sw / 6f; Touch(1, _a + (_b - _a) * t, _sw == 0 ? TouchPhase.Began : _sw == 6 ? TouchPhase.Ended : TouchPhase.Moved); if (++_sw > 6) _sw = -1; }
        if (s.Sharp < .35 && s.Frenzy <= 0 && i % 12 == 5) Click("Bile!", 2);
        if (i % 12 == 0) { Vector2? p = null; foreach (var c in s.Customers) if (s.CanFill(c)) { var w = k.Stage.Cam.WorldToScreenPoint(k.GuestWorld(c) + Vector3.up * 1.1f); p = w; break; } if (p == null && s.CookSlot >= 0 && s.Day >= Config.CookDay) p = k.Stage.Cam.WorldToScreenPoint(k.PotWorld); if (p != null) { Touch(3, p.Value, TouchPhase.Began); _tap = p.Value; } } else if (i % 12 == 3 && Down.ContainsKey(3)) Touch(3, _tap, TouchPhase.Ended);
        if (s.FeastReady && i % 30 == 7) Click("Ziyafet", 4);
    }
    private static Vector2 _tap;
    private static bool Free(App app, Vector2 p) => app.Kitchen.GuestAt(p, app.Hud.Unit) == null && !app.Kitchen.PotAt(p) && Hit(p) == null;
    private static void Click(string label, int id) { var t = Object.All.OfType<Text>().FirstOrDefault(x => x.text == label && x.gameObject.activeInHierarchy); if (t == null) return; var p = Center(t.rectTransform); Touch(id, p, TouchPhase.Began); Touch(id, p, TouchPhase.Ended); }
    private static void Play(App app, int n)
    {
        int day = app.Sim.Day; bool cut = false, serve = false, blunt = false, pot = false; for (int i = 0; i < 60 * 80 && !app.Sim.Over; i++)
        {
            Bot(app, i); Frame(); if (_out == null) continue; if (i == 100) Shot($"g{day}_basla"); if (!cut && app.Sim.Cuts >= 2 && _sw < 0) { cut = true; Shot($"g{day}_kesik"); } if (!serve && app.Sim.Customers.Any(c => c.Fill > 0) && i > 900) { serve = true; Shot($"g{day}_servis"); } if (!blunt && app.Sim.Sharp <= 0) { blunt = true; Shot($"g{day}_kor"); } if (!pot && app.Sim.GiantHere && day >= 3 && i % 60 == 0) { pot = true; Shot($"g{day}_dev"); }
        }
        if (!app.Sim.Over) throw new Exception("gün bitmedi");
    }
    private static void Evening(App app)
    {
        for (int i = 0; i < 120; i++) Frame(); if (!app.Hud.PanelOpen) throw new Exception("akşam ekranı açılmadı"); if (_out != null) Shot($"g{app.Sim.Day}_aksam"); int day = app.Sim.Day;
        for (int g = 0; g < 6; g++) { var rec = app.Progress.Recommended; if (rec == null || !app.Progress.CanAfford(rec.Value)) break; int l = app.Progress.Level(rec.Value); Click(new[] { "Bıçak ", "Kazan ", "Servis " }[(int)rec.Value] + (l + 1), 2); Frame(); if (app.Progress.Level(rec.Value) != l + 1) throw new Exception("satın alma çalışmadı"); }
        Click(app.Sim.Result.Won ? "Sonraki gün" : "Tekrar dene", 2); Frame(); if (app.Hud.PanelOpen) throw new Exception("panel kapanmadı"); if (app.Sim.Result.Won && app.Sim.Day == day && day < 10) throw new Exception("gün ilerlemedi");
    }

    // ---- arayüz yerleşimi (uGUI kuralı) ----
    private struct Rt { public Vector2 Min, Size; public float Sc; }
    private static Rt Solve(RectTransform r)
    {
        var cv = r.GetComponent<Canvas>(); if (cv != null) { float s = cv.scaleFactor; return new Rt { Min = default, Size = new Vector2(Screen.width / s, Screen.height / s), Sc = s }; }
        var p = Solve((RectTransform)r.parent); var size = new Vector2(p.Size.x * (r.anchorMax.x - r.anchorMin.x) + r.sizeDelta.x, p.Size.y * (r.anchorMax.y - r.anchorMin.y) + r.sizeDelta.y);
        float ax = p.Size.x * (r.anchorMin.x + (r.anchorMax.x - r.anchorMin.x) * r.pivot.x), ay = p.Size.y * (r.anchorMin.y + (r.anchorMax.y - r.anchorMin.y) * r.pivot.y); return new Rt { Min = p.Min + new Vector2(ax + r.anchoredPosition.x - size.x * r.pivot.x, ay + r.anchoredPosition.y - size.y * r.pivot.y), Size = size, Sc = p.Sc };
    }
    private static Vector2 Center(RectTransform r) { var q = Solve(r); return (q.Min + q.Size * .5f) * q.Sc; }
    private static Button Hit(Vector2 p) { Button best = null; foreach (var b in Object.All.OfType<Button>().ToArray()) { if (!b.gameObject.activeInHierarchy) continue; var q = Solve((RectTransform)b.transform); if (p.x >= q.Min.x * q.Sc && p.y >= q.Min.y * q.Sc && p.x <= (q.Min.x + q.Size.x) * q.Sc && p.y <= (q.Min.y + q.Size.y) * q.Sc) best = b; } return best; }

    // ---- sahne dökümü ----
    private static string F(float f) => float.IsNaN(f) ? throw new Exception("NaN") : f.ToString("0.####", CultureInfo.InvariantCulture); private static string C(Color c) => $"[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}]";
    private static void Shot(string name)
    {
        var b = new StringBuilder("{"); var cam = Object.FindObjectOfType<Camera>(); var t = cam.transform; Vector3 p = t.position, f = t.rotation * Vector3.forward; b.Append($"\"w\":{Screen.width},\"h\":{Screen.height},\"cam\":[{F(p.x)},{F(p.y)},{F(p.z)},{F(p.x + f.x)},{F(p.y + f.y)},{F(p.z + f.z)},{F(cam.fieldOfView)}],\"bg\":{C(cam.backgroundColor)},");
        var l = Object.FindObjectOfType<Light>(); var ld = l.transform.rotation * Vector3.forward; b.Append($"\"light\":[{F(ld.x)},{F(ld.y)},{F(ld.z)}],\"lc\":{C(l.color)},\"li\":{F(l.intensity)},\"time\":{F(_t)},"); var meshes = new Dictionary<int, Mesh>(); var mats = new Dictionary<int, Material>(); b.Append("\"draw\":[");
        foreach (var r in Object.All.OfType<MeshRenderer>().ToArray()) { if (!r.gameObject.activeInHierarchy) continue; var m = r.GetComponent<MeshFilter>().sharedMesh; meshes[m.Id] = m; mats[r.sharedMaterial.Id] = r.sharedMaterial; var w = r.transform.localToWorldMatrix.M; b.Append($"[{m.Id},{r.sharedMaterial.Id},{(r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On ? 1 : 0)},{F(w.M11)},{F(w.M12)},{F(w.M13)},0,{F(w.M21)},{F(w.M22)},{F(w.M23)},0,{F(w.M31)},{F(w.M32)},{F(w.M33)},0,{F(w.M41)},{F(w.M42)},{F(w.M43)},1],"); }
        b.Length--; b.Append("],\"mesh\":{"); foreach (var m in meshes.Values) { b.Append($"\"{m.Id}\":{{\"p\":["); foreach (var v in m.vertices) b.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(','); b.Length--; if (m.normals != null) { b.Append("],\"n\":["); foreach (var v in m.normals) b.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(','); b.Length--; } if (m.colors != null) { b.Append("],\"c\":["); foreach (var v in m.colors) b.Append(F(v.r)).Append(',').Append(F(v.g)).Append(',').Append(F(v.b)).Append(',').Append(F(v.a)).Append(','); b.Length--; } if (m.uv != null) { b.Append("],\"u\":["); foreach (var v in m.uv) b.Append(F(v.x)).Append(',').Append(F(v.y)).Append(','); b.Length--; } b.Append("],\"t\":[").Append(string.Join(",", m.triangles)).Append("]},"); }
        b.Length--; b.Append("},\"mat\":{"); foreach (var m in mats.Values) { b.Append($"\"{m.Id}\":{{\"s\":\"{m.shader.name}\",\"q\":{m.renderQueue},\"tex\":{(m.mainTexture ? 1 : 0)}"); foreach (var e in m.P) b.Append($",\"{e.Key}\":").Append(e.Value is Color c ? C(c) : e.Value is Vector4 v ? $"[{F(v.x)},{F(v.y)},{F(v.z)},{F(v.w)}]" : F((float)e.Value)); b.Append("},"); }
        b.Length--; b.Append("},\"ui\":["); var root = Object.All.OfType<Canvas>().First().transform; Ui(b, root); if (b[b.Length - 1] == ',') b.Length--; b.Append("]}"); File.WriteAllText(Path.Combine(_out, $"{_shot++:00}_{name}.json"), b.ToString());
    }
    private static void Ui(StringBuilder b, Transform t)
    {
        foreach (var k in Enumerable.Range(0, t.childCount).Select(t.GetChild)) { if (!k.gameObject.activeSelf) continue; var r = (RectTransform)k; var g = k.GetComponent<Graphic>(); var par = Solve((RectTransform)t); var q = Solve(r); var eul = 2 * MathF.Atan2(k.localRotation.z, k.localRotation.w); b.Append($"{{\"x\":{F(q.Min.x - par.Min.x)},\"y\":{F(par.Size.y - (q.Min.y - par.Min.y) - q.Size.y)},\"w\":{F(q.Size.x)},\"h\":{F(q.Size.y)},\"px\":{F(r.pivot.x)},\"py\":{F(1 - r.pivot.y)},\"rot\":{F(-eul)},\"sx\":{F(k.localScale.x)},\"sy\":{F(k.localScale.y)},\"z\":{F(q.Sc)}");
            if (g is Image i) b.Append($",\"c\":{C(i.color)},\"r\":{F(i.sprite ? 32 / i.pixelsPerUnitMultiplier : 0)}"); if (g is RawImage ri) b.Append($",\"img\":\"{ri.texture.name}\",\"c\":{C(ri.color)}"); if (g is Text x) b.Append($",\"t\":{System.Text.Json.JsonSerializer.Serialize(x.text)},\"fs\":{x.fontSize},\"al\":{(int)x.alignment},\"c\":{C(x.color)},\"f\":\"{x.font.name}\",\"wrap\":{(x.horizontalOverflow == HorizontalWrapMode.Wrap ? 1 : 0)}"); b.Append(",\"k\":["); Ui(b, k); if (b[b.Length - 1] == ',') b.Length--; b.Append("]},"); }
    }
}
