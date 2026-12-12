# PilMonitor — kararlar

Mimari ve ürün kararları, en yeni karar en üstte. Eski karar silinmez: karar değişince yeni satır eklenir, eskisinin sonuna "(yerine geçti: YYYY-MM-DD)" yazılır.

| Tarih | Karar | Neden | Ayrıntı |
|---|---|---|---|
| 2026-12-12 | Güncelleme: GitHub `main`'deki `surum.txt`, 6 saatte bir denetim, **Güncelle** tıklanınca kaynak indirilip yerelde derlenir | Kullanıcı "GitHub'a atınca güncelle tuşuyla güncellensin, arada otomatik kontrol etsin" dedi; hazır exe dağıtmak antivirüs/SmartScreen uyarısı getirir ve projenin "yerelde derle" ilkesine aykırı | Yalnız belge değişen push'larda güncelleme çıkmasın diye her push değil `surum.txt` artışı sayılır; kod değişikliği commit edilirken artırılır (AGENTS.md "Git"). Git klonunda `git pull --ff-only`, değilse `codeload` zip. Derleme başarısızsa eski sürüm kalır. `Updater.cs` |
| 2026-12-12 | İkinci ekran simgesi: seçilen ekranın görev çubuğuna (Shell_SecondaryTrayWnd) gömülü küçük pencere; uygulama Per-Monitor V2 DPI uyumlu | Windows 11 tepsi simgelerini yalnız ana ekranda gösterir; kullanıcı ikinci ekranda "aynı işlevle, sağ altta küçük simge" istedi | Katmanlı alt pencere Windows 8+ bildirimli manifest ister (`PilMonitor.manifest`). Explorer yeniden başlarsa 2 sn içinde yeniden kurulur. Başka sürecin penceresine alt pencere olduğu için Explorer donarsa simge de donar (TrafficMonitor ile aynı yöntem). `TaskbarBadge.cs` |
| 2026-12-05 | Lisans: MIT | Kullanıcı paylaşmak istedi; en serbest, kısa lisans | `LICENSE`, README "Lisans" bölümü |
| 2026-12-05 | Depo public yapıldı | Kullanıcı başkalarıyla paylaşmak istedi; "kişisel veri olmasın" | Önce bütün geçmiş tarandı: e-posta, MAC, seri no, token yok; commit kimliği GitHub noreply. Yerel klasör yolları güncel belgelerden çıkarıldı (eski commit'lerde yalnız `C:\Users\pc\…` yolları duruyor, kişisel veri değil) |
| 2026-12-04 | Simgeler Codex `gpt-6.2-sol` modeline yeniden çizdirilir | Kullanıcı önceki seti "çocuksu, Apple tasarım dili değil" diye reddetti ve bu modeli istedi | Hedef: Apple SF Symbols ürün simgesi dili |
| 2026-12-04 | Git ve GitHub: ilk commit + private depo `alisencerefeturk/pil-monitor` + push | Kullanıcı "github'a at private şekilde" dedi | — |
| 2026-12-04 | Yayın: yok | Yerel masaüstü uygulaması | — |
| 2026-12-04 | Commit imzası: AI eki yok, kancayla zorlanır | Kullanıcının projelerindeki varsayılan kural | `.githooks/commit-msg` |
| 2026-12-04 | Orkestrasyon: yok | Bu makinede orkestrasyon skill'i kurulu değil | — |
| 2026-12-04 | Profil: hafif | Tek kişilik araç | — |
| 2026-12-04 | Proje eski çalışma klasöründen ayrı proje klasörüne taşındı | Kullanıcı projeler klasöründe ayrı proje istedi | Otomatik başlatma (HKCU Run) yolu güncellendi |
| 2026-12 | Simgeleri Claude çizmez, Codex çizer | Kullanıcı: "sen çizme … codex'e yaptırt" | — |
| 2026-12 | .NET Framework 4 `csc` + WinForms, NuGet yok | İndirme/kurulum gerektirmesin | `build.ps1` |
| 2026-12 | Windows ile otomatik başlar (HKCU Run) | Kullanıcı onayı | Tepsi menüsünden kapatılabilir |

## Açık sorular

Bu soruların cevabı varsayılmaz; kullanıcıya sorulur. Cevaplanan soru buradan silinir ve yukarıdaki tabloya karar olarak yazılır. "Neyi etkiler" sütununa sorunun beklettiği iş ya da karar yazılır. "Kime" sütununun varsayılanı kullanıcıdır; soru başkasına (ekip, müşteri) sorulacaksa o yazılır.

| Açıldığı tarih | Soru | Neyi etkiler | Kime |
|---|---|---|---|
| 2026-12-12 | DualSense/DualShock 4 Bluetooth'ta pil için okunan özellik raporu `0x05` kolu genişletilmiş rapor moduna geçiriyor (DirectInput oyunları etkilenebilir). Bu okuma sürsün mü, yoksa yalnız kol zaten o moddaysa mı okunsun? | Kol okuyucuları; AGENTS.md "mod değiştiren komut yok" kuralı. Bkz. `docs/arastirma/kollar.md` | kullanıcı |
| 2026-12-12 | Bluetooth kulaklıklara (Galaxy Buds, Sony, Bose, Huawei, Nothing, Soundcore) RFCOMM ile salt okuma sorgusu gönderilsin mi? | Bluetooth ses kapsamı. Bkz. `docs/arastirma/bluetooth-ses.md` | kullanıcı |
| 2026-12-12 | Switch Pro / Joy-Con'a pil için `0x00`/`0x50` alt komutu (yalnız veri ister) gönderilsin mi? | Switch kol desteği | kullanıcı |
