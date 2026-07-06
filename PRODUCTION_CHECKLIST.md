# Surf & Submerge — Üretim Hazırlık Kontrol Listesi

Kod tarafı tamam; aşağıdakiler insan eli gerektiren adımlar. Sıralama önerilen çalışma sırasıdır.

## 1. Unity içinde tek seferlik kurulum (menüler hazır)

- [ ] **Surf & Submerge → Setup → Playable Game Scene (FULL setup)** — TEK TIK: veri varlıkları, sahne (oyuncu/kamera/su/pist/UI/servisler) ve aşağıdaki tüm setup'ları zincirleme çalıştırır. Bunu çalıştırdıysan alttaki dört maddeyi atlayabilirsin.
- [ ] **Surf & Submerge → Setup → Placeholder Audio (synthesized)** — tüm SFX/ambiyans/müzik placeholder'larını üretir, SfxLibrary'yi doldurur, Ambience + Music setup'larını otomatik çalıştırır.
- [ ] **Surf & Submerge → Setup → Vfx (prefabs + scene wiring)** — placeholder partikül prefab'ları + sahne kablolaması.
- [ ] **Surf & Submerge → Setup → UI scaling (canvas scalers)** — CanvasScaler 1080×1920 / match 0.5.
- [ ] **Surf & Submerge → Optimize → Run All** — GPU instancing, LOD cull, mobil import ayarları, MemoryOptimizer, static flags + occlusion bake.
- [ ] Her Canvas altına tam ekran bir panel ekleyip **SafeAreaFitter** bileşenini tak; ekran içeriğini bu panelin altına taşı (çentik/home-indicator güvenliği).
- [ ] **Audio Mixer** oluştur: `Music`, `Sfx`, `Ambience` grupları; `MusicVolume`/`SfxVolume` exposed parametreleri; `Surface`/`Underwater` snapshot çifti. Grupları AudioManager, MusicDirector ve AmbienceController'ın Output alanlarına ata. (Mixer'ın scripting API'si yok — bu adım hep manuel.)
- [ ] `MapDefinition` varlıklarına `MusicOverride` (haritaya özel müzik) ve `EnvironmentAddress` (Addressable sahne dekoru) ata; prefab'ları Inspector'da **Addressable** işaretle.
- [ ] **Addressables build**: Window → Asset Management → Addressables → Groups → Build → New Build → Default Build Script. (Player build'den önce her içerik değişiminde tekrarla ya da build script'ine bağla.)
- [ ] Occlusion bake'i sahne dekoru finalize olduğunda **Optimize → Static flags + occlusion bake** ile yenile.

## 2. Reklamlar (Google AdMob)

- [ ] Google Mobile Ads Unity SDK'nın sürümünü doğrula (Managers asmdef `GOOGLE_MOBILE_ADS` define'ı ile koşullu derleniyor).
- [ ] AdMob hesabında uygulama oluştur; **gerçek App ID**'leri gir: Android (`AndroidManifest` / Google Mobile Ads ayar penceresi) + iOS (`Info.plist`).
- [ ] Banner / Interstitial / Rewarded **ad unit ID**'lerini `AdsManager`'a gir (şu an test ID'leri/boş).
- [ ] UMP/GDPR consent akışını yapılandır (AB için zorunlu); COPPA/aile politikası beyanları.
- [ ] Test cihazlarını kaydet; canlı ID'lerle asla geliştirme sırasında tıklama yapma.

## 3. Uygulama içi satın alma (IAP)

- [ ] `IapCatalog` ürün ID'lerini son haline getir (Unity Purchasing `UNITY_PURCHASING` define'ı ile koşullu).
- [ ] Aynı ürün ID'lerini Google Play Console ve App Store Connect'te tanımla (fiyatlandırma dahil).
- [ ] Sandbox/test hesaplarıyla satın alma + restore akışını iki platformda da test et.

## 4. Android (Google Play)

- [ ] Package name (`com.sirket.surfandsubmerge`) — bir kez yayınlanınca değişmez.
- [ ] **Keystore + key alias oluştur ve YEDEKLE** (kaybı geri alınamaz); Player Settings → Publishing Settings.
- [ ] Scripting Backend **IL2CPP** + **ARM64** hedefi; Incremental GC açık; Minify (R8) release'te.
- [ ] Target API level'ı Play'in güncel şartına çek; **App Bundle (AAB)** olarak build al.
- [ ] Play Console: uygulama kaydı, mağaza metinleri (TR/EN), kategori, içerik derecelendirme anketi, **Data Safety** formu (reklam SDK'sı veri topluyor → beyan zorunlu).
- [ ] Kapalı test kanalıyla dağıtım + ön inceleme.

## 5. iOS (App Store)

- [ ] Bundle ID, Apple Developer hesabı, sertifika + provisioning profilleri.
- [ ] **ATT (App Tracking Transparency)** izni: reklam kişiselleştirme için `NSUserTrackingUsageDescription` + izin akışı.
- [ ] **Privacy Manifest** (PrivacyInfo.xcprivacy) — Unity ve AdMob'un gerektirdiği API beyanları.
- [ ] App Store Connect: uygulama kaydı, ekran görüntüleri (6.7" + 5.5" vb.), açıklamalar, yaş derecelendirmesi, App Privacy formu.
- [ ] TestFlight ile dağıtım + inceleme.

## 6. Görsel/işitsel varlıklar (placeholder → gerçek)

- [ ] **App icon** (adaptive icon: foreground/background) + iOS icon seti.
- [ ] **Splash screen** (Unity splash ayarları; Pro lisansta Unity logosu kapatılabilir).
- [ ] Mağaza görselleri: ekran görüntüleri, Play feature graphic (1024×500), tanıtım videosu (ops.).
- [ ] `Assets/_Project/Audio/Placeholders/` içindeki sentetik WAV'ları **aynı adla** gerçek kayıtlarla değiştir (kod/asset değişikliği gerekmez). "Beach Children" için placeholder üretilmedi — gerçek bir kalabalık kaydı ata.
- [ ] `Assets/_Project/Prefabs/Vfx/` placeholder partiküllerini gerçek efektlerle değiştir (aynı prefab'ın içini düzenlemek yeterli).
- [ ] Karakter/tahta/engel/dekor modelleri + animasyonlar; LODGroup'lara gerçek low-poly seviyeleri ekle (şu an yalnızca uzakta cull var).

## 7. Yasal

- [ ] **Privacy Policy URL** (reklam + IAP kullanan oyunda iki mağaza için de zorunlu) — her iki mağaza kaydına ve oyunun ayarlar ekranına ekle.
- [ ] Kullanım şartları (önerilir), destek e-postası.

## 8. Yayın öncesi doğrulama

- [ ] Gerçek orta segment cihazda profiling: 60 FPS hedefi, ısınma/throttling gözlemi (Adaptive Performance paketi projede hazır).
- [ ] Bellek: Memory Profiler ile uzun oturum testi; `MemoryOptimizer` loglarını izle.
- [ ] Build boyutu kontrolü (ASTC + Vorbis ayarları Optimize menüsünden uygulanmış olmalı).
- [ ] Kayıt sistemi: uygulamayı öldürüp açarak ilerlemenin korunduğunu doğrula (SaveManager pause/focus'ta flush ediyor).
- [ ] Kesintili senaryolar: gelen arama sırasında ses/pause davranışı, arka plana atma, düşük pil modu.
