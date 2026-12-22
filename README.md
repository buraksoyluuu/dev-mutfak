# Dev Mutfak

Dev meyveyi kes, kazanda pişir, hayvanlara servis et. Unity 6, iOS + Android, dikey. Mağaza adı: "Giant Juice: Cooking Games" / "Dev Mutfak: Yemek Oyunu". Paket kimliği (değişmez): `com.kilimgames.devmutfak`.

| Klasör | İçerik |
|---|---|
| `Core/` | Unity'den bağımsız C# (netstandard2.1): sayılar (`Config`), gerçek kesim (`Slicer`), bir günün kuralları (`DaySim`), ilerleme ve kayıt (`Progress`) |
| `Core.Tests/` | Testler. `Data/tests/vectors.json` prototipten üretilen altın değerlerdir |
| `Tools/Balance/` | Oyunu baştan sona oynayan botlar; denge ölçümü |
| `Unity/DevMutfak/` | Unity 6000.0.58f2 projesi. Sahne ve prefab yok; `App` her şeyi koddan kurar |
| `Tools/UnityShim/` | Unity katmanını Unity olmadan derler, gerçek dokunuşlarla oynatır ve sahneyi resme döker (`render.py`) |
| `Prototype/v7.html` | Onaylanan web prototipi (davranış kaynağı) |

```
dotnet run --project Core.Tests -c Release
dotnet run --project Tools/Balance -c Release -- 10
dotnet run --project Tools/UnityShim -c Release -- shots 6 && python3 Tools/UnityShim/render.py shots three.min.js
```

## Kurallar
- Denge değişikliği yalnızca `Config.cs`'te yapılır; ardından `balance` çalıştırılır. Hiçbir oyuncu tipi takılmamalı.
- Unity katmanı kural yazmaz: `DaySim`'i sürer, durumu okur, `Events` listesine göre çizer ve ses çalar.
- Yaş sorusunda yalnız yaş grubu saklanır. 13 altı: oyun içinde reklam yok, jeton satışı yok.

## Telefona sürüm
Actions › Beta build › Run workflow. Secret'lar: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` (APK için yeter); iOS için `APPSTORE_P8`, `APPLE_DIST_CERT` ve `APPSTORE_KEY_ID` değişkeni.

## Sıradaki
1. ~~Unity projesi: sahne, kesilen meyve, kazan, müşteriler, dokunma~~ (gerçek Unity derlemesi secret'ları bekliyor)
2. Akşam ekranı, harita, öğretim, ses
3. Reklam, satın alma, analitik (Minik Fabrika altyapısı)
4. TestFlight ve Play iç test
