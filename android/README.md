# AL-RIWAF Flutter App

Portal masjid + Bazar Online (COD, OSM, chat).

## Jalankan

1. Pastikan PostgreSQL + API aktif (`http://localhost:5046`).
2. Emulator Android:

> Jika build Kotlin gagal (`different roots` C: vs D:), sudah diatasi lewat `kotlin.incremental=false` di `android/gradle.properties`. Lalu `flutter clean` → `flutter run`.

```bash
cd android
flutter pub get
flutter run
```

API lokal (HTTP only): `http://localhost:5046`  
- Emulator Android otomatis pakai `http://10.0.2.2:5046` (alias localhost PC)  
- Device fisik: `flutter run --dart-define=API_BASE=http://IP_LAN_PC:5046`

## Akun seed Bazar

| Username | Password | Peran |
|----------|----------|--------|
| `penjual1` | `Seller@123` | Seller + toko Approved |
| `pembeli1` | `Buyer@123` | Buyer |

## Firebase / FCM (belum aktif)

Kirim ke developer:

1. `google-services.json` (package: `com.alriwaf.al_riwaf`)
2. Service account JSON (Admin SDK) + Project ID

Sementara chat tersimpan di DB; push FCM masih stub di API.
