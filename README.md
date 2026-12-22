# Dev Mutfak

Dev meyveyi kes, kazanda pişir, hayvanlara servis et. Unity 6, iOS + Android, dikey. (Global ad ve paket kimliği henüz kesinleşmedi.)

| Klasör | İçerik |
|---|---|
| `Core/` | Unity'den bağımsız C# (netstandard2.1): sayılar (`Config`), gerçek kesim (`Slicer`), bir günün kuralları (`DaySim`), ilerleme ve kayıt (`Progress`) |
| `Core.Tests/` | Testler. `Data/tests/vectors.json` prototipten üretilen altın değerlerdir |
| `Tools/Balance/` | Oyunu baştan sona oynayan botlar; denge ölçümü |
| `Prototype/v7.html` | Onaylanan web prototipi (davranış kaynağı) |

```
dotnet run --project Core.Tests -c Release
dotnet run --project Tools/Balance -c Release -- 10
```

## Kurallar
- Denge değişikliği yalnızca `Config.cs`'te yapılır; ardından `balance` çalıştırılır. Hiçbir oyuncu tipi takılmamalı.
- Unity katmanı kural yazmaz: `DaySim`'i sürer, durumu okur, `Events` listesine göre çizer ve ses çalar.
- Yaş sorusunda yalnız yaş grubu saklanır. 13 altı: oyun içinde reklam yok, jeton satışı yok.

## Sıradaki
1. Unity projesi: sahne, kesilen meyve, kazan, müşteriler, dokunma (tek gün oynanır)
2. Akşam ekranı, harita, öğretim, ses
3. Reklam, satın alma, analitik (Minik Fabrika altyapısı)
4. TestFlight ve Play iç test
