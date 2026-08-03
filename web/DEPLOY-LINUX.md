# Deploy Web ke Linux + Zoraxy

## Struktur publish (wajib utuh)

```
/opt/alriwaf/web/          ← WorkingDirectory service
  AlRiwaf.Web              ← binary
  appsettings.json
  wwwroot/                 ← WAJIB ada
    css/admin.css
    js/
    lib/
    uploads/
```

Cek di server:

```bash
ls -la /opt/alriwaf/web/wwwroot/css/admin.css
curl -I http://127.0.0.1:5xxx/css/admin.css
```

Kalau file lokal OK tapi browser 404, masalahnya di **proxy**, bukan ASP.NET.

## systemd (penting: WorkingDirectory)

```ini
[Service]
WorkingDirectory=/opt/alriwaf/web
ExecStart=/opt/alriwaf/web/AlRiwaf.Web
Environment=ASPNETCORE_URLS=http://127.0.0.1:5080
Environment=ASPNETCORE_ENVIRONMENT=Production
```

## Zoraxy / reverse proxy

Proxy **seluruh domain** (atau path root `/`) ke backend `http://127.0.0.1:5080`, bukan hanya `/Admin`.

Harus ikut diteruskan ke ASP.NET:

| Path | Isi |
|------|-----|
| `/css/*` | stylesheet |
| `/js/*` | script |
| `/lib/*` | bootstrap/jquery |
| `/uploads/*` | gambar upload |
| `/sounds/*` | adzan |
| `/Admin/*` | panel admin |
| `/Account/*` | login |
| `/display` | Mode TV |

Tes di browser (Incognito):

`https://jamiroyyuf.or.id/css/admin.css`

- **200** + isi CSS → OK  
- **404** dari Zoraxy → tambah rule proxy untuk `/css`  
- **404** dari Kestrel → `wwwroot` belum ter-upload / WorkingDirectory salah  

## PathBase (hanya jika app di subfolder)

Misal situs di `https://domain.com/portal` — set:

```bash
Environment=ASPNETCORE_PATHBASE=/portal
```

Kalau domain root (`jamiroyyuf.or.id`) → **jangan** set PathBase.
